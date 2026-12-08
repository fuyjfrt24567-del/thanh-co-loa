-- =====================================================================
--  CSDL MÁY CHỦ (ONLINE) - SQL Server
--  Máy chủ ASP.NET Core dùng Entity Framework Core để tự tạo các bảng này
--  (Server/CoLoa.Server/Data/GameDbContext.cs). Mặc định máy chủ chạy SQLite;
--  đổi "Database:Provider" = "SqlServer" trong appsettings.json để dùng SQL Server.
--  Script này tương đương mô hình EF, dùng để tạo tay hoặc đưa vào báo cáo.
-- =====================================================================

IF DB_ID(N'CoLoaGame') IS NULL CREATE DATABASE CoLoaGame;
GO
USE CoLoaGame;
GO

CREATE TABLE Users (
    Id            BIGINT IDENTITY(1,1) PRIMARY KEY,
    Username      NVARCHAR(20)  NOT NULL,
    DisplayName   NVARCHAR(32)  NOT NULL,
    PasswordHash  NVARCHAR(200) NOT NULL,          -- PBKDF2-SHA256: "lặp.muối.băm" (base64)
    CreatedAt     DATETIME2     NOT NULL,
    LastLoginAt   DATETIME2     NULL
);
CREATE UNIQUE INDEX IX_Users_Username ON Users(Username);

CREATE TABLE Sessions (
    Id         BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId     BIGINT       NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    Token      NVARCHAR(64) NOT NULL,              -- token ngẫu nhiên 256-bit
    CreatedAt  DATETIME2    NOT NULL,
    ExpiresAt  DATETIME2    NOT NULL               -- hết hạn sau 30 ngày
);
CREATE UNIQUE INDEX IX_Sessions_Token ON Sessions(Token);

CREATE TABLE LevelProgress (
    UserId       BIGINT       NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    LevelId      NVARCHAR(32) NOT NULL,
    Stars        INT          NOT NULL,
    BestScore    INT          NOT NULL,
    TimesPlayed  INT          NOT NULL,
    UpdatedAt    DATETIME2    NOT NULL,
    CONSTRAINT PK_LevelProgress PRIMARY KEY (UserId, LevelId)
);

CREATE TABLE Matches (
    Id            BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId        BIGINT       NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    ClientId      NVARCHAR(64) NOT NULL,           -- GUID từ máy khách (chống trùng)
    LevelId       NVARCHAR(32) NOT NULL,
    Result        NVARCHAR(8)  NOT NULL,
    Score         INT          NOT NULL,
    Stars         INT          NOT NULL,
    WavesCleared  INT          NOT NULL,
    TotalWaves    INT          NOT NULL,
    Kills         INT          NOT NULL,
    LivesLeft     INT          NOT NULL,
    GoldEarned    INT          NOT NULL,
    DurationSec   FLOAT        NOT NULL,
    PlayedAt      DATETIME2    NOT NULL,
    UploadedAt    DATETIME2    NOT NULL,
    CONSTRAINT CK_Matches_Result CHECK (Result IN ('win','lose','quit')),
    CONSTRAINT CK_Matches_Stars  CHECK (Stars BETWEEN 0 AND 3)
);
CREATE UNIQUE INDEX IX_Matches_UserId_ClientId ON Matches(UserId, ClientId);
CREATE INDEX IX_Matches_LevelId_Result_Score ON Matches(LevelId, Result, Score);
GO

-- ---------------------------------------------------------------------
--  Truy vấn mẫu
-- ---------------------------------------------------------------------

-- Bảng xếp hạng toàn cầu màn 1 (API GET /api/leaderboard?levelId=level1)
SELECT TOP 10 u.DisplayName, MAX(m.Score) AS BestScore, MAX(m.Stars) AS Stars, MAX(m.PlayedAt) AS LastWin
FROM Matches m JOIN Users u ON u.Id = m.UserId
WHERE m.LevelId = 'level1' AND m.Result = 'win'
GROUP BY u.Id, u.DisplayName
ORDER BY BestScore DESC;

-- Thống kê tổng quan
SELECT (SELECT COUNT(*) FROM Users) AS Players,
       (SELECT COUNT(*) FROM Matches) AS Matches,
       (SELECT COUNT(*) FROM Matches WHERE Result = 'win') AS Wins,
       (SELECT SUM(CAST(Kills AS BIGINT)) FROM Matches) AS TotalKills;

-- Tỉ lệ thắng theo màn
SELECT LevelId,
       COUNT(*) AS Played,
       SUM(CASE WHEN Result = 'win' THEN 1 ELSE 0 END) AS Wins,
       CAST(100.0 * SUM(CASE WHEN Result = 'win' THEN 1 ELSE 0 END) / COUNT(*) AS DECIMAL(5,1)) AS WinRatePct
FROM Matches
GROUP BY LevelId
ORDER BY LevelId;
