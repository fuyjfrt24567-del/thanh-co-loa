# Sơ đồ cơ sở dữ liệu và luồng đồng bộ

Các sơ đồ dưới đây viết bằng Mermaid. Bạn có thể dán vào https://mermaid.live để xuất ảnh PNG đưa vào báo cáo.

## 1. CSDL cục bộ (SQLite, chế độ OFFLINE)

```mermaid
erDiagram
    players ||--o{ level_progress : "có"
    players ||--o{ matches : "chơi"
    players {
        INTEGER id PK
        TEXT username UK
        TEXT display_name
        INTEGER is_guest
        INTEGER server_user_id
        TEXT auth_token
        TEXT created_at
        TEXT last_login_at
    }
    level_progress {
        INTEGER player_id PK,FK
        TEXT level_id PK
        INTEGER stars
        INTEGER best_score
        INTEGER times_played
        TEXT updated_at
    }
    matches {
        INTEGER id PK
        TEXT client_id UK
        INTEGER player_id FK
        TEXT level_id
        TEXT result
        INTEGER score
        INTEGER stars
        INTEGER waves_cleared
        INTEGER kills
        INTEGER lives_left
        REAL duration_sec
        TEXT played_at
        INTEGER synced
    }
    settings {
        TEXT key PK
        TEXT value
    }
```

## 2. CSDL máy chủ (SQLite / SQL Server, chế độ ONLINE)

```mermaid
erDiagram
    Users ||--o{ Sessions : "đăng nhập"
    Users ||--o{ LevelProgress : "có"
    Users ||--o{ Matches : "chơi"
    Users {
        BIGINT Id PK
        NVARCHAR Username UK
        NVARCHAR DisplayName
        NVARCHAR PasswordHash
        DATETIME2 CreatedAt
        DATETIME2 LastLoginAt
    }
    Sessions {
        BIGINT Id PK
        BIGINT UserId FK
        NVARCHAR Token UK
        DATETIME2 ExpiresAt
    }
    LevelProgress {
        BIGINT UserId PK,FK
        NVARCHAR LevelId PK
        INT Stars
        INT BestScore
        INT TimesPlayed
    }
    Matches {
        BIGINT Id PK
        BIGINT UserId FK
        NVARCHAR ClientId
        NVARCHAR LevelId
        NVARCHAR Result
        INT Score
        INT Stars
        INT Kills
        DATETIME2 PlayedAt
    }
```

## 3. Luồng lưu trữ offline-first và đồng bộ

```mermaid
sequenceDiagram
    participant G as Game (Unity)
    participant L as SQLite (máy người chơi)
    participant S as Máy chủ ASP.NET Core
    participant D as CSDL máy chủ

    G->>L: Kết thúc trận: INSERT matches (synced = 0), cập nhật level_progress
    alt Có mạng và đã đăng nhập
        G->>S: POST /api/matches (các trận có synced = 0)
        S->>D: Bỏ qua clientId đã có, INSERT Matches, cập nhật LevelProgress
        S-->>G: acceptedIds + tiến trình tốt nhất
        G->>L: UPDATE matches SET synced = 1, gộp tiến trình (lấy MAX)
    else Mất mạng / chế độ OFFLINE
        G-->>G: Giữ synced = 0, kiểm tra lại kết nối mỗi 10 giây
        Note over G,S: Khi có mạng trở lại, game tự đồng bộ các trận còn chờ
    end
```

## 4. Máy trạng thái của game

```mermaid
stateDiagram-v2
    [*] --> Title
    Title --> Playing : Chọn màn
    Playing --> Paused : Esc
    Paused --> Playing : Tiếp tục
    Playing --> Won : Hết đợt quân, thành còn máu
    Playing --> Lost : Máu thành = 0
    Won --> Playing : Chơi lại / Màn tiếp
    Lost --> Playing : Chơi lại
    Won --> Title : Về menu
    Lost --> Title : Về menu
    Paused --> Title : Về menu
```
