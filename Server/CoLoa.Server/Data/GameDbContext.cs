using Microsoft.EntityFrameworkCore;

namespace CoLoa.Server.Data;

/// <summary>Tài khoản người chơi.</summary>
public class User
{
    public long Id { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string PasswordHash { get; set; } = "";   // PBKDF2-SHA256, dạng "iterations.salt.hash" (base64)
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public List<Session> Sessions { get; set; } = new();
    public List<Match> Matches { get; set; } = new();
    public List<LevelProgress> Progress { get; set; } = new();
}

/// <summary>Phiên đăng nhập: token ngẫu nhiên gửi kèm header "Authorization: Bearer ...".</summary>
public class Session
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public string Token { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}

/// <summary>Tiến trình tốt nhất của người chơi ở từng màn.</summary>
public class LevelProgress
{
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public string LevelId { get; set; } = "";
    public int Stars { get; set; }
    public int BestScore { get; set; }
    public int TimesPlayed { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Lịch sử trận đấu (đồng bộ từ máy khách, kể cả trận chơi offline).</summary>
public class Match
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public string ClientId { get; set; } = "";      // GUID do máy khách sinh -> chống ghi trùng khi đồng bộ lại
    public string LevelId { get; set; } = "";
    public string Result { get; set; } = "";        // win | lose | quit
    public int Score { get; set; }
    public int Stars { get; set; }
    public int WavesCleared { get; set; }
    public int TotalWaves { get; set; }
    public int Kills { get; set; }
    public int LivesLeft { get; set; }
    public int GoldEarned { get; set; }
    public double DurationSec { get; set; }
    public DateTime PlayedAt { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class GameDbContext(DbContextOptions<GameDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<LevelProgress> LevelProgress => Set<LevelProgress>();
    public DbSet<Match> Matches => Set<Match>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.Property(x => x.Username).HasMaxLength(20).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(32).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Username).IsUnique();
        });

        b.Entity<Session>(e =>
        {
            e.ToTable("Sessions");
            e.Property(x => x.Token).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.Token).IsUnique();
            e.HasOne(x => x.User).WithMany(u => u.Sessions).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<LevelProgress>(e =>
        {
            e.ToTable("LevelProgress");
            e.HasKey(x => new { x.UserId, x.LevelId });
            e.Property(x => x.LevelId).HasMaxLength(32);
            e.HasOne(x => x.User).WithMany(u => u.Progress).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Match>(e =>
        {
            e.ToTable("Matches", t =>
            {
                t.HasCheckConstraint("CK_Matches_Result", "Result IN ('win','lose','quit')");
                t.HasCheckConstraint("CK_Matches_Stars", "Stars BETWEEN 0 AND 3");
            });
            e.Property(x => x.ClientId).HasMaxLength(64).IsRequired();
            e.Property(x => x.LevelId).HasMaxLength(32).IsRequired();
            e.Property(x => x.Result).HasMaxLength(8).IsRequired();
            e.HasIndex(x => new { x.UserId, x.ClientId }).IsUnique();
            e.HasIndex(x => new { x.LevelId, x.Result, x.Score });
            e.HasOne(x => x.User).WithMany(u => u.Matches).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
