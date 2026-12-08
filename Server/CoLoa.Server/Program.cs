using System.Net;
using System.Security.Cryptography;
using System.Text;
using Regex = System.Text.RegularExpressions.Regex;
using CoLoa.Server.Data;
using Microsoft.EntityFrameworkCore;

// =====================================================================
//  Máy chủ game "Thủ Thành Cổ Loa" - ASP.NET Core Minimal API + EF Core
//  CSDL: SQLite (mặc định) hoặc SQL Server (đổi "Database:Provider" trong appsettings.json)
// =====================================================================
var builder = WebApplication.CreateBuilder(args);

var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
builder.Services.AddDbContext<GameDbContext>(opt =>
{
    if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
        opt.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
    else
        opt.UseSqlite(builder.Configuration.GetConnectionString("Sqlite"));
});

var app = builder.Build();

// Tạo CSDL và bảng nếu chưa có
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();
    db.Database.EnsureCreated();
    app.Logger.LogInformation("CSDL: {Provider} - {Conn}", provider, db.Database.GetConnectionString());
}

var usernameRule = new Regex("^[a-zA-Z0-9_]{3,20}$");
var validResults = new HashSet<string> { "win", "lose", "quit" };
const int SessionDays = 30;

// ---------------------------------------------------------------- Tiện ích
static IResult Error(int status, string message) => Results.Json(new { error = message }, statusCode: status);

static async Task<User?> Authenticate(HttpContext ctx, GameDbContext db)
{
    var header = ctx.Request.Headers.Authorization.ToString();
    if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;
    var token = header["Bearer ".Length..].Trim();
    var session = await db.Sessions.Include(s => s.User).FirstOrDefaultAsync(s => s.Token == token);
    if (session == null || session.ExpiresAt < DateTime.UtcNow) return null;
    return session.User;
}

static async Task<object> IssueToken(GameDbContext db, User user)
{
    var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    db.Sessions.Add(new Session { UserId = user.Id, Token = token, CreatedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddDays(SessionDays) });
    user.LastLoginAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return new { token, userId = user.Id, username = user.Username, displayName = user.DisplayName };
}

static async Task<object[]> ProgressOf(GameDbContext db, long userId) =>
    (await db.LevelProgress.Where(p => p.UserId == userId).OrderBy(p => p.LevelId).ToListAsync())
        .Select(p => (object)new { levelId = p.LevelId, stars = p.Stars, bestScore = p.BestScore }).ToArray();

// ---------------------------------------------------------------- API
app.MapGet("/api/health", () => Results.Json(new { status = "ok", serverTime = DateTime.UtcNow.ToString("o"), database = provider }));

app.MapPost("/api/auth/register", async (AuthRequest req, GameDbContext db) =>
{
    var username = (req.Username ?? "").Trim();
    if (!usernameRule.IsMatch(username)) return Error(400, "Tên đăng nhập 3-20 ký tự, chỉ gồm chữ không dấu, số và dấu gạch dưới.");
    if ((req.Password ?? "").Length < 6) return Error(400, "Mật khẩu phải có ít nhất 6 ký tự.");
    var display = string.IsNullOrWhiteSpace(req.DisplayName) ? username : req.DisplayName.Trim();
    if (display.Length > 32) display = display[..32];
    if (await db.Users.AnyAsync(u => u.Username == username)) return Error(409, "Tên đăng nhập đã tồn tại.");

    var user = new User { Username = username, DisplayName = display, PasswordHash = PasswordHasher.Hash(req.Password!), CreatedAt = DateTime.UtcNow };
    db.Users.Add(user);
    await db.SaveChangesAsync();
    return Results.Json(await IssueToken(db, user));
});

app.MapPost("/api/auth/login", async (AuthRequest req, GameDbContext db) =>
{
    var username = (req.Username ?? "").Trim();
    var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
    if (user == null || !PasswordHasher.Verify(req.Password ?? "", user.PasswordHash))
        return Error(401, "Sai tên đăng nhập hoặc mật khẩu.");
    return Results.Json(await IssueToken(db, user));
});

app.MapPost("/api/auth/logout", async (HttpContext ctx, GameDbContext db) =>
{
    var token = ctx.Request.Headers.Authorization.ToString().Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase).Trim();
    await db.Sessions.Where(s => s.Token == token).ExecuteDeleteAsync();
    return Results.Json(new { status = "ok" });
});

app.MapGet("/api/progress", async (HttpContext ctx, GameDbContext db) =>
{
    var user = await Authenticate(ctx, db);
    if (user == null) return Error(401, "Phiên đăng nhập không hợp lệ hoặc đã hết hạn.");
    return Results.Json(new { levels = await ProgressOf(db, user.Id) });
});

// Đồng bộ kết quả các trận (idempotent: gửi lại cùng clientId sẽ không bị ghi trùng)
app.MapPost("/api/matches", async (MatchBatch batch, HttpContext ctx, GameDbContext db) =>
{
    var user = await Authenticate(ctx, db);
    if (user == null) return Error(401, "Phiên đăng nhập không hợp lệ hoặc đã hết hạn.");
    var incoming = batch.Matches ?? new List<MatchDto>();
    if (incoming.Count > 200) return Error(400, "Tối đa 200 trận mỗi lần đồng bộ.");

    var ids = incoming.Select(m => m.ClientId).Where(id => !string.IsNullOrEmpty(id)).ToList();
    var existing = (await db.Matches.Where(m => m.UserId == user.Id && ids.Contains(m.ClientId)).Select(m => m.ClientId).ToListAsync()).ToHashSet();
    var accepted = new List<string>();

    foreach (var m in incoming)
    {
        if (string.IsNullOrEmpty(m.ClientId) || m.ClientId.Length > 64) continue;
        if (existing.Contains(m.ClientId)) { accepted.Add(m.ClientId); continue; } // đã có -> coi như đã đồng bộ
        // Kiểm tra dữ liệu hợp lệ (chống gian lận cơ bản)
        if (string.IsNullOrEmpty(m.LevelId) || m.LevelId.Length > 32 || !validResults.Contains(m.Result ?? "")) continue;
        if (m.Score < 0 || m.Score > 5_000_000 || m.Stars < 0 || m.Stars > 3) continue;
        if (m.Result != "win" && m.Stars != 0) continue;

        var playedAt = DateTime.TryParse(m.PlayedAt, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var t) ? t : DateTime.UtcNow;
        db.Matches.Add(new Match
        {
            UserId = user.Id, ClientId = m.ClientId, LevelId = m.LevelId, Result = m.Result!, Score = m.Score, Stars = m.Stars,
            WavesCleared = m.WavesCleared, TotalWaves = m.TotalWaves, Kills = m.Kills, LivesLeft = m.LivesLeft,
            GoldEarned = m.GoldEarned, DurationSec = m.DurationSec, PlayedAt = playedAt, UploadedAt = DateTime.UtcNow
        });

        var p = await db.LevelProgress.FindAsync(user.Id, m.LevelId);
        if (p == null)
        {
            p = new LevelProgress { UserId = user.Id, LevelId = m.LevelId };
            db.LevelProgress.Add(p);
        }
        p.TimesPlayed++;
        if (m.Result == "win")
        {
            p.Stars = Math.Max(p.Stars, m.Stars);
            p.BestScore = Math.Max(p.BestScore, m.Score);
        }
        p.UpdatedAt = DateTime.UtcNow;
        existing.Add(m.ClientId);
        accepted.Add(m.ClientId);
    }
    await db.SaveChangesAsync();
    return Results.Json(new { accepted = accepted.Count, acceptedIds = accepted, levels = await ProgressOf(db, user.Id) });
});

// Bảng xếp hạng: điểm cao nhất (trận thắng) của mỗi người chơi trong một màn
app.MapGet("/api/leaderboard", async (string? levelId, int? top, GameDbContext db) =>
{
    var level = levelId ?? "level1";
    int n = Math.Clamp(top ?? 10, 1, 100);
    var rows = await db.Matches
        .Where(m => m.LevelId == level && m.Result == "win")
        .GroupBy(m => m.UserId)
        .Select(g => new { UserId = g.Key, Score = g.Max(m => m.Score), Stars = g.Max(m => m.Stars), PlayedAt = g.Max(m => m.PlayedAt) })
        .OrderByDescending(x => x.Score)
        .Take(n)
        .ToListAsync();
    var userIds = rows.Select(r => r.UserId).ToList();
    var names = await db.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.DisplayName);
    var entries = rows.Select((r, i) => new
    {
        rank = i + 1,
        displayName = names.GetValueOrDefault(r.UserId, "?"),
        score = r.Score,
        stars = r.Stars,
        playedAt = DateTime.SpecifyKind(r.PlayedAt, DateTimeKind.Utc).ToString("o")
    });
    return Results.Json(new { levelId = level, entries });
});

// Thống kê tổng quan
app.MapGet("/api/stats", async (GameDbContext db) => Results.Json(new
{
    users = await db.Users.CountAsync(),
    matches = await db.Matches.CountAsync(),
    wins = await db.Matches.CountAsync(m => m.Result == "win"),
    totalKills = await db.Matches.SumAsync(m => (long)m.Kills),
}));

// Trang tổng quan (mở http://localhost:5080 bằng trình duyệt để xem khi demo)
app.MapGet("/", async (GameDbContext db) =>
{
    var sb = new StringBuilder();
    sb.Append("<!DOCTYPE html><html lang='vi'><head><meta charset='utf-8'><title>Máy chủ Thủ Thành Cổ Loa</title><style>")
      .Append("body{font-family:Segoe UI,sans-serif;background:#1F2230;color:#F4E9D0;margin:40px}h1{color:#F2C14E}h2{color:#F2C14E;margin-top:32px}")
      .Append("table{border-collapse:collapse;min-width:520px}td,th{padding:8px 14px;border-bottom:1px solid #2E3346;text-align:left}th{color:#C9A26B}")
      .Append(".card{display:inline-block;background:#2E3346;padding:16px 24px;margin:0 12px 12px 0;border-radius:10px}.card b{font-size:28px;color:#F2C14E;display:block}</style></head><body>")
      .Append("<h1>Máy chủ game Thủ Thành Cổ Loa</h1>")
      .Append($"<p>CSDL: <b>{provider}</b> · Thời gian máy chủ: {DateTime.Now:dd/MM/yyyy HH:mm:ss}</p>");
    sb.Append($"<div class='card'><b>{await db.Users.CountAsync()}</b>người chơi</div>")
      .Append($"<div class='card'><b>{await db.Matches.CountAsync()}</b>trận đã đồng bộ</div>")
      .Append($"<div class='card'><b>{await db.Matches.CountAsync(m => m.Result == "win")}</b>trận thắng</div>");
    foreach (var level in new[] { "level1", "level2", "level3" })
    {
        var rows = await db.Matches.Where(m => m.LevelId == level && m.Result == "win")
            .GroupBy(m => m.User.DisplayName)
            .Select(g => new { Name = g.Key, Score = g.Max(m => m.Score), Stars = g.Max(m => m.Stars) })
            .OrderByDescending(x => x.Score).Take(10).ToListAsync();
        sb.Append($"<h2>Bảng xếp hạng {level}</h2><table><tr><th>#</th><th>Người chơi</th><th>Điểm</th><th>Sao</th></tr>");
        int i = 1;
        foreach (var r in rows)
            sb.Append($"<tr><td>{i++}</td><td>{WebUtility.HtmlEncode(r.Name)}</td><td>{r.Score:N0}</td><td>{new string('★', r.Stars)}</td></tr>");
        if (rows.Count == 0) sb.Append("<tr><td colspan='4'>Chưa có dữ liệu</td></tr>");
        sb.Append("</table>");
    }
    sb.Append("</body></html>");
    return Results.Content(sb.ToString(), "text/html; charset=utf-8");
});

app.Run();

// ---------------------------------------------------------------- DTO
record AuthRequest(string? Username, string? Password, string? DisplayName);
record MatchDto(string ClientId, string LevelId, string? Result, int Score, int Stars, int WavesCleared, int TotalWaves,
    int Kills, int LivesLeft, int GoldEarned, double DurationSec, string? PlayedAt);
record MatchBatch(List<MatchDto>? Matches);

/// <summary>Băm mật khẩu bằng PBKDF2-SHA256 có muối ngẫu nhiên (không lưu mật khẩu gốc).</summary>
static class PasswordHasher
{
    const int Iterations = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iter)) return false;
        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iter, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
