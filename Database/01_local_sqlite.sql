-- =====================================================================
--  CSDL CỤC BỘ (OFFLINE) - SQLite
--  File: %USERPROFILE%\AppData\LocalLow\CoLoa Studio\Thủ Thành Cổ Loa\coloa.db
--  Game tự tạo các bảng này khi chạy lần đầu (Assets/CoLoa/Scripts/Persistence/LocalStore.cs).
--  File này chỉ để tham khảo / đưa vào báo cáo.
-- =====================================================================

PRAGMA foreign_keys = ON;

-- Phiên bản lược đồ (phục vụ nâng cấp CSDL về sau)
CREATE TABLE IF NOT EXISTS schema_version (
    version INTEGER NOT NULL
);

-- Người chơi trên máy: 1 hồ sơ "Khách" + các tài khoản online đã từng đăng nhập
CREATE TABLE IF NOT EXISTS players (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    username        TEXT    NOT NULL UNIQUE,          -- '__guest__' cho khách
    display_name    TEXT    NOT NULL,
    is_guest        INTEGER NOT NULL DEFAULT 0,       -- 1 = khách
    server_user_id  INTEGER,                          -- Id tương ứng trên máy chủ (NULL nếu là khách)
    auth_token      TEXT,                             -- token phiên đăng nhập (NULL = cần đăng nhập lại)
    created_at      TEXT    NOT NULL,                 -- ISO-8601 UTC
    last_login_at   TEXT
);

-- Tiến trình tốt nhất của từng người chơi ở từng màn
CREATE TABLE IF NOT EXISTS level_progress (
    player_id    INTEGER NOT NULL REFERENCES players(id) ON DELETE CASCADE,
    level_id     TEXT    NOT NULL,                    -- 'level1', 'level2', 'level3'
    stars        INTEGER NOT NULL DEFAULT 0 CHECK (stars BETWEEN 0 AND 3),
    best_score   INTEGER NOT NULL DEFAULT 0,
    times_played INTEGER NOT NULL DEFAULT 0,
    updated_at   TEXT    NOT NULL,
    PRIMARY KEY (player_id, level_id)
);

-- Lịch sử trận đấu. synced = 0: chưa đẩy lên máy chủ (chơi offline)
CREATE TABLE IF NOT EXISTS matches (
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    client_id     TEXT    NOT NULL UNIQUE,            -- GUID sinh trên máy -> chống ghi trùng khi đồng bộ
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
);
CREATE INDEX IF NOT EXISTS ix_matches_level_score ON matches(level_id, score DESC);
CREATE INDEX IF NOT EXISTS ix_matches_unsynced    ON matches(player_id, synced);

-- Cài đặt dạng khoá - giá trị (âm lượng, địa chỉ máy chủ, chế độ offline, người chơi đang dùng)
CREATE TABLE IF NOT EXISTS settings (
    key   TEXT PRIMARY KEY,
    value TEXT NOT NULL
);

-- ---------------------------------------------------------------------
--  Một số truy vấn mẫu dùng trong game
-- ---------------------------------------------------------------------

-- Bảng xếp hạng trên máy (chế độ offline): điểm cao nhất của mỗi người chơi ở màn 1
SELECT p.display_name AS name, MAX(m.score) AS score, MAX(m.stars) AS stars
FROM matches m JOIN players p ON p.id = m.player_id
WHERE m.level_id = 'level1' AND m.result = 'win'
GROUP BY m.player_id
ORDER BY score DESC
LIMIT 10;

-- Các trận chơi offline chưa đồng bộ của người chơi có id = 2
SELECT * FROM matches WHERE player_id = 2 AND synced = 0 ORDER BY id;

-- Gộp tiến trình (UPSERT): luôn giữ số sao và điểm cao nhất
INSERT INTO level_progress(player_id, level_id, stars, best_score, times_played, updated_at)
VALUES (2, 'level1', 3, 15000, 1, '2026-12-08T05:00:00Z')
ON CONFLICT(player_id, level_id) DO UPDATE SET
    stars        = MAX(stars, excluded.stars),
    best_score   = MAX(best_score, excluded.best_score),
    times_played = times_played + excluded.times_played,
    updated_at   = excluded.updated_at;
