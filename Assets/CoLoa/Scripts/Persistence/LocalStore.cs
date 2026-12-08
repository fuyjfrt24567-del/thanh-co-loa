using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CoLoa.Persistence
{
    /// <summary>Người chơi lưu trong CSDL cục bộ.</summary>
    public class PlayerRecord
    {
        public long Id;
        public string Username;
        public string DisplayName;
        public bool IsGuest;
        public long? ServerUserId;
        public string AuthToken;
        public bool HasToken => !string.IsNullOrEmpty(AuthToken);
    }

    public class LevelProgress
    {
        public string LevelId;
        public int Stars;
        public int BestScore;
        public int TimesPlayed;
    }

    /// <summary>Kết quả một trận đấu.</summary>
    public class MatchRecord
    {
        public long Id;
        public string ClientId;
        public long PlayerId;
        public string LevelId;
        public string Result; // win | lose | quit
        public int Score, Stars, WavesCleared, TotalWaves, Kills, LivesLeft, GoldEarned;
        public float DurationSec;
        public string PlayedAt; // ISO-8601 UTC
        public bool Synced;
    }

    public class ScoreEntry
    {
        public int Rank;
        public string DisplayName;
        public int Score;
        public int Stars;
        public string PlayedAt;
    }

    /// <summary>
    /// Kho dữ liệu cục bộ (chế độ OFFLINE) dùng SQLite. File: persistentDataPath/coloa.db
    /// Bảng: players, level_progress, matches, settings, schema_version.
    /// </summary>
    public class LocalStore : IDisposable
    {
        public const int SchemaVersion = 1;
        public const string GuestUsername = "__guest__";

        readonly SqliteDb db;
        public string FilePath => db.Path;

        public LocalStore(string path)
        {
            db = new SqliteDb(path);
            Migrate();
        }

        public static string DefaultPath => System.IO.Path.Combine(Application.persistentDataPath, "coloa.db");

        static string Now() => DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        // ------------------------------------------------------------ Lược đồ
        void Migrate()
        {
            db.Execute(@"CREATE TABLE IF NOT EXISTS schema_version (version INTEGER NOT NULL);");
            var v = db.Scalar("SELECT MAX(version) FROM schema_version;");
            int current = v == null ? 0 : Convert.ToInt32(v);
            if (current >= SchemaVersion) return;

            db.Transaction(() =>
            {
                db.Execute(@"
CREATE TABLE IF NOT EXISTS players (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    username        TEXT    NOT NULL UNIQUE,
    display_name    TEXT    NOT NULL,
    is_guest        INTEGER NOT NULL DEFAULT 0,
    server_user_id  INTEGER,
    auth_token      TEXT,
    created_at      TEXT    NOT NULL,
    last_login_at   TEXT
);");
                db.Execute(@"
CREATE TABLE IF NOT EXISTS level_progress (
    player_id    INTEGER NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    level_id     TEXT    NOT NULL,
    stars        INTEGER NOT NULL DEFAULT 0 CHECK (stars BETWEEN 0 AND 3),
    best_score   INTEGER NOT NULL DEFAULT 0,
    times_played INTEGER NOT NULL DEFAULT 0,
    updated_at   TEXT    NOT NULL,
    PRIMARY KEY (player_id, level_id)
);");
                db.Execute(@"
CREATE TABLE IF NOT EXISTS matches (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    client_id     TEXT    NOT NULL UNIQUE,
    player_id     INTEGER NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    level_id      TEXT    NOT NULL,
    result        TEXT    NOT NULL CHECK (result IN ('win','lose','quit')),
    score         INTEGER NOT NULL DEFAULT 0,
    stars         INTEGER NOT NULL DEFAULT 0,
    waves_cleared INTEGER NOT NULL DEFAULT 0,
    total_waves   INTEGER NOT NULL DEFAULT 0,
    kills         INTEGER NOT NULL DEFAULT 0,
    lives_left    INTEGER NOT NULL DEFAULT 0,
    gold_earned   INTEGER NOT NULL DEFAULT 0,
    duration_sec  REAL    NOT NULL DEFAULT 0,
    played_at     TEXT    NOT NULL,
    synced        INTEGER NOT NULL DEFAULT 0
);");
                db.Execute("CREATE INDEX IF NOT EXISTS ix_matches_level_score ON matches(level_id, score DESC);");
                db.Execute("CREATE INDEX IF NOT EXISTS ix_matches_unsynced ON matches(player_id, synced);");
                db.Execute(@"CREATE TABLE IF NOT EXISTS settings (key TEXT PRIMARY KEY, value TEXT NOT NULL);");
                db.Execute("INSERT INTO schema_version(version) VALUES (?);", SchemaVersion);
            });
        }

        // ------------------------------------------------------------ Cài đặt
        public string GetSetting(string key, string fallback = null)
        {
            var v = db.Scalar("SELECT value FROM settings WHERE key = ?;", key);
            return v as string ?? fallback;
        }

        public void SetSetting(string key, string value) =>
            db.Execute("INSERT INTO settings(key, value) VALUES (?, ?) ON CONFLICT(key) DO UPDATE SET value = excluded.value;", key, value);

        public float GetFloat(string key, float fallback) =>
            float.TryParse(GetSetting(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : fallback;

        public void SetFloat(string key, float value) => SetSetting(key, value.ToString(CultureInfo.InvariantCulture));

        public bool GetBool(string key, bool fallback) => GetSetting(key) is { } s ? s == "1" : fallback;
        public void SetBool(string key, bool value) => SetSetting(key, value ? "1" : "0");

        // ------------------------------------------------------------ Người chơi
        public PlayerRecord EnsureGuest()
        {
            var p = FindPlayer(GuestUsername);
            if (p != null) return p;
            db.Execute("INSERT INTO players(username, display_name, is_guest, created_at) VALUES (?, ?, 1, ?);", GuestUsername, "Khách", Now());
            return FindPlayer(GuestUsername);
        }

        public PlayerRecord FindPlayer(string username)
        {
            var rows = db.Query("SELECT * FROM players WHERE username = ?;", username);
            return rows.Count == 0 ? null : ToPlayer(rows[0]);
        }

        public PlayerRecord GetPlayer(long id)
        {
            var rows = db.Query("SELECT * FROM players WHERE id = ?;", id);
            return rows.Count == 0 ? null : ToPlayer(rows[0]);
        }

        /// <summary>Thêm hoặc cập nhật hồ sơ của tài khoản online (sau khi đăng nhập/đăng ký thành công).</summary>
        public PlayerRecord UpsertOnlinePlayer(string username, string displayName, long serverUserId, string token)
        {
            db.Execute(@"INSERT INTO players(username, display_name, is_guest, server_user_id, auth_token, created_at, last_login_at)
                         VALUES (?, ?, 0, ?, ?, ?, ?)
                         ON CONFLICT(username) DO UPDATE SET display_name = excluded.display_name,
                             server_user_id = excluded.server_user_id, auth_token = excluded.auth_token,
                             last_login_at = excluded.last_login_at;",
                username, displayName, serverUserId, token, Now(), Now());
            return FindPlayer(username);
        }

        public void ClearToken(long playerId) => db.Execute("UPDATE players SET auth_token = NULL WHERE id = ?;", playerId);

        public List<PlayerRecord> AllPlayers()
        {
            var list = new List<PlayerRecord>();
            foreach (var r in db.Query("SELECT * FROM players ORDER BY is_guest DESC, display_name;")) list.Add(ToPlayer(r));
            return list;
        }

        static PlayerRecord ToPlayer(Dictionary<string, object> r) => new()
        {
            Id = r.L("id"),
            Username = r.S("username"),
            DisplayName = r.S("display_name"),
            IsGuest = r.L("is_guest") == 1,
            ServerUserId = r["server_user_id"] == null ? null : r.L("server_user_id"),
            AuthToken = r.S("auth_token"),
        };

        // ------------------------------------------------------------ Tiến trình
        public Dictionary<string, LevelProgress> GetProgress(long playerId)
        {
            var dict = new Dictionary<string, LevelProgress>();
            foreach (var r in db.Query("SELECT * FROM level_progress WHERE player_id = ?;", playerId))
                dict[r.S("level_id")] = new LevelProgress
                {
                    LevelId = r.S("level_id"), Stars = r.I("stars"), BestScore = r.I("best_score"), TimesPlayed = r.I("times_played")
                };
            return dict;
        }

        /// <summary>Gộp tiến trình: luôn giữ số sao và điểm cao nhất (dùng khi đồng bộ từ máy chủ).</summary>
        public void MergeProgress(long playerId, string levelId, int stars, int bestScore, bool countPlay = false)
        {
            db.Execute(@"INSERT INTO level_progress(player_id, level_id, stars, best_score, times_played, updated_at)
                         VALUES (?, ?, ?, ?, ?, ?)
                         ON CONFLICT(player_id, level_id) DO UPDATE SET
                             stars = MAX(stars, excluded.stars),
                             best_score = MAX(best_score, excluded.best_score),
                             times_played = times_played + excluded.times_played,
                             updated_at = excluded.updated_at;",
                playerId, levelId, stars, bestScore, countPlay ? 1 : 0, Now());
        }

        // ------------------------------------------------------------ Trận đấu
        /// <summary>Lưu kết quả trận và cập nhật tiến trình trong cùng một giao dịch.</summary>
        public MatchRecord SaveMatch(MatchRecord m)
        {
            m.ClientId ??= Guid.NewGuid().ToString("N");
            m.PlayedAt ??= Now();
            db.Transaction(() =>
            {
                db.Execute(@"INSERT INTO matches(client_id, player_id, level_id, result, score, stars, waves_cleared, total_waves,
                                                 kills, lives_left, gold_earned, duration_sec, played_at, synced)
                             VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, 0);",
                    m.ClientId, m.PlayerId, m.LevelId, m.Result, m.Score, m.Stars, m.WavesCleared, m.TotalWaves,
                    m.Kills, m.LivesLeft, m.GoldEarned, m.DurationSec, m.PlayedAt);
                m.Id = db.LastInsertId;
                MergeProgress(m.PlayerId, m.LevelId, m.Result == "win" ? m.Stars : 0, m.Result == "win" ? m.Score : 0, countPlay: true);
            });
            return m;
        }

        public List<MatchRecord> GetUnsyncedMatches(long playerId)
        {
            var list = new List<MatchRecord>();
            foreach (var r in db.Query("SELECT * FROM matches WHERE player_id = ? AND synced = 0 ORDER BY id;", playerId)) list.Add(ToMatch(r));
            return list;
        }

        public void MarkSynced(IEnumerable<string> clientIds)
        {
            db.Transaction(() =>
            {
                foreach (var id in clientIds) db.Execute("UPDATE matches SET synced = 1 WHERE client_id = ?;", id);
            });
        }

        public List<MatchRecord> RecentMatches(long playerId, int limit = 20)
        {
            var list = new List<MatchRecord>();
            foreach (var r in db.Query("SELECT * FROM matches WHERE player_id = ? ORDER BY id DESC LIMIT ?;", playerId, limit)) list.Add(ToMatch(r));
            return list;
        }

        public int CountUnsynced(long playerId) => Convert.ToInt32(db.Scalar("SELECT COUNT(*) FROM matches WHERE player_id = ? AND synced = 0;", playerId) ?? 0L);

        /// <summary>Bảng xếp hạng trên máy này: điểm cao nhất của mỗi người chơi ở một màn (chỉ tính trận thắng).</summary>
        public List<ScoreEntry> LocalLeaderboard(string levelId, int top = 10)
        {
            var list = new List<ScoreEntry>();
            var rows = db.Query(@"
SELECT p.display_name AS name, MAX(m.score) AS score, MAX(m.stars) AS stars, MAX(m.played_at) AS played_at
FROM matches m JOIN players p ON p.id = m.player_id
WHERE m.level_id = ? AND m.result = 'win'
GROUP BY m.player_id
ORDER BY score DESC
LIMIT ?;", levelId, top);
            int rank = 1;
            foreach (var r in rows)
                list.Add(new ScoreEntry { Rank = rank++, DisplayName = r.S("name"), Score = r.I("score"), Stars = r.I("stars"), PlayedAt = r.S("played_at") });
            return list;
        }

        static MatchRecord ToMatch(Dictionary<string, object> r) => new()
        {
            Id = r.L("id"), ClientId = r.S("client_id"), PlayerId = r.L("player_id"), LevelId = r.S("level_id"),
            Result = r.S("result"), Score = r.I("score"), Stars = r.I("stars"), WavesCleared = r.I("waves_cleared"),
            TotalWaves = r.I("total_waves"), Kills = r.I("kills"), LivesLeft = r.I("lives_left"), GoldEarned = r.I("gold_earned"),
            DurationSec = (float)r.D("duration_sec"), PlayedAt = r.S("played_at"), Synced = r.L("synced") == 1,
        };

        public void Dispose() => db.Dispose();
    }
}
