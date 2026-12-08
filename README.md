# Thủ Thành Cổ Loa — Tower Defense 3D (Unity)

Game thủ thành 3D lấy bối cảnh thành Cổ Loa thời An Dương Vương. Người chơi xây chòi cung thủ, Nỏ Thần, máy bắn đá và trống đồng để chặn các đợt quân giặc tiến vào thành.

Game có **cơ sở dữ liệu** và chơi được ở cả hai chế độ **ONLINE / OFFLINE**:

| Chế độ | Lưu ở đâu | Chức năng |
|---|---|---|
| OFFLINE | SQLite trên máy (`coloa.db`) | Chơi với tư cách khách, lưu tiến trình, lịch sử trận, bảng xếp hạng trên máy, cài đặt |
| ONLINE | Máy chủ ASP.NET Core + SQLite hoặc SQL Server | Đăng ký/đăng nhập, đồng bộ tiến trình, bảng xếp hạng toàn cầu, trang thống kê web |

Game lưu dữ liệu theo kiểu **offline-first**: mọi trận đấu đều được ghi vào SQLite trước (cột `synced = 0`). Khi có mạng và đã đăng nhập, game tự đẩy các trận đó lên máy chủ rồi đánh dấu `synced = 1`. Nếu mất mạng giữa chừng, người chơi vẫn chơi tiếp bình thường, và dữ liệu sẽ được đồng bộ khi có mạng lại.

---

## 1. Yêu cầu

- Unity **6000.6.6f1** (Unity 6), URP. Các gói đã cài: Input System, uGUI/TextMeshPro, Cinemachine.
- .NET SDK **10** (để chạy máy chủ online).
- Windows 64-bit (thư viện SQLite đi kèm là bản Windows x64).

## 2. Chạy game trong Unity

1. Mở project bằng Unity Hub, chọn thư mục `Tran Manh Hung`.
2. Mở scene `Assets/CoLoa/Scenes/CoLoa.unity` rồi bấm **Play**.
3. Nếu scene hoặc asset bị mất, chạy menu **Co Loa → 1. Import TMP Essentials**, sau đó chạy **Co Loa → 2. Build Project** để dựng lại.

Nếu chưa bật máy chủ, game chạy ở chế độ OFFLINE (góc trên phải hiện chấm đỏ "OFFLINE").

## 3. Chạy máy chủ online

```bash
cd Server/CoLoa.Server
dotnet run
```

- Máy chủ chạy tại `http://localhost:5080`. Mở địa chỉ này bằng trình duyệt để xem trang thống kê và bảng xếp hạng (dùng khi demo).
- Khi máy chủ đã chạy, game tự chuyển sang ONLINE (chấm xanh) trong vòng khoảng 10 giây.
- Vào **Tài khoản** để đăng ký hoặc đăng nhập. Vào **Cài đặt** để đổi địa chỉ máy chủ hoặc bật chế độ OFFLINE thủ công.

### Dùng SQL Server thay cho SQLite

Mở `Server/CoLoa.Server/appsettings.json` và sửa:

```json
"Database": { "Provider": "SqlServer" },
"ConnectionStrings": { "SqlServer": "Server=.\\SQLEXPRESS;Database=CoLoaGame;Trusted_Connection=True;TrustServerCertificate=True" }
```

Khi khởi động, máy chủ tự tạo database `CoLoaGame` cùng các bảng. Script SQL tương đương nằm ở `Database/02_server_sqlserver.sql`.

### Chơi qua mạng LAN

Đổi `"Urls"` thành `"http://0.0.0.0:5080"` và mở cổng 5080 trên tường lửa Windows. Ở máy khác, vào **Cài đặt** trong game và nhập `http://<IP-máy-chủ>:5080`.

## 4. Build file .exe

**File → Build Profiles → Windows → Build**, hoặc dùng dòng lệnh:

```bash
# đóng Unity Editor trước khi chạy lệnh này
unity build --target StandaloneWindows64 --output-path Build/ThuThanhCoLoa.exe
```

## 5. Cách chơi

| Thao tác | Phím |
|---|---|
| Chọn trụ để xây | `1` `2` `3` `4` hoặc bấm thẻ ở dưới màn hình |
| Xây trụ | Chuột trái vào ô cỏ (giữ `Shift` để xây liên tiếp) |
| Chọn trụ đã xây | Chuột trái vào trụ |
| Nâng cấp / Bán | `U` / `X` |
| Gọi đợt quân (gọi sớm được thưởng vàng) | `Space` |
| Tốc độ x2 | `F` |
| Tạm dừng | `Esc` hoặc `P` |
| Di chuyển camera | `W` `A` `S` `D` hoặc phím mũi tên |
| Xoay camera | `Q` / `E` hoặc giữ chuột phải |
| Phóng to / thu nhỏ | Con lăn chuột |

**Trụ phòng thủ** (mỗi trụ có 3 cấp):

| Trụ | Giá | Đặc điểm |
|---|---|---|
| Chòi Cung Thủ | 70 | Bắn nhanh, rẻ |
| Nỏ Thần | 130 | Tầm rất xa, tên xuyên nhiều địch và xuyên giáp |
| Máy Bắn Đá | 110 | Sát thương lan, đá bay theo đường parabol và ngắm đón đầu |
| Trống Đồng | 90 | Làm chậm và gây sát thương cho mọi địch xung quanh |

**Quân địch:** Bộ binh, Kỵ binh (chạy nhanh), Khiên binh (có giáp), Voi chiến (trâu, làm thành mất 3 máu), Tướng giặc (boss: 5000 máu, cứ 7 giây gọi thêm quân).

**Màn chơi:** 3 màn (8, 10 và 12 đợt quân), có 1 hoặc 2 cổng xuất quân. Thắng màn trước thì mở khóa màn sau. Số sao tính theo máu thành còn lại: từ 90% trở lên được 3 sao, từ 50% được 2 sao, còn lại 1 sao.

## 6. Cấu trúc thư mục

```
Assets/CoLoa/
├── Scripts/
│   ├── Core/          GameManager (máy trạng thái), Palette (bảng màu), Ease (tween)
│   ├── Data/          TowerData, EnemyData, LevelData (ScriptableObject), GameContent (dữ liệu mặc định)
│   ├── World/         GridMap (lưới), Pathfinder (A*), MapBuilder (khu vực chơi), EnvironmentBuilder (bối cảnh xung quanh),
│   │                  ModelFactory (+ .Env: cây, nhà sàn, ruộng, thuyền, chòi canh...), MeshFactory (mesh low-poly), Mats
│   ├── Gameplay/      LevelSession, Enemy, Tower, Projectiles, BuildController, CameraRig (Cinemachine)
│   ├── FX/            Vfx (particle, chữ bay, sóng âm), Ambience (gió lay cây, cờ bay, đuốc lập loè, mây, chim, thuyền)
│   ├── Audio/         SoundSynth (tổng hợp âm thanh bằng code), AudioManager
│   ├── Persistence/   SqliteDb (bọc sqlite3.dll bằng P/Invoke), LocalStore (CSDL offline)
│   ├── Online/        ApiClient (REST), GameServices (đăng nhập, đồng bộ, bảng xếp hạng)
│   └── UI/            UIFactory, UIManager (màn hình chính, chọn màn, tài khoản, xếp hạng, cài đặt, HUD, tạm dừng, kết thúc)
├── Editor/CoLoaBuilder.cs     Công cụ dựng scene, material, font, dữ liệu, cấu hình build
├── Resources/CoLoa/Data       Dữ liệu trụ, địch, màn (sửa được trong Inspector)
├── Scenes/CoLoa.unity
└── Fonts/                     Be Vietnam Pro (giấy phép SIL OFL)
Assets/Plugins/x86_64/sqlite3.dll   SQLite 3.55 chính thức (sqlite.org, public domain)
Server/CoLoa.Server/                Máy chủ ASP.NET Core 10 + EF Core 10
Database/                           Script SQL (SQLite cục bộ + SQL Server) cho báo cáo
```

## 7. API máy chủ

| Phương thức | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/health` | Kiểm tra kết nối (game gọi 10 giây/lần) |
| POST | `/api/auth/register` | Đăng ký `{username, password, displayName}` |
| POST | `/api/auth/login` | Đăng nhập, trả về token |
| POST | `/api/auth/logout` | Hủy phiên đăng nhập |
| GET | `/api/progress` | Tiến trình của người chơi (cần token) |
| POST | `/api/matches` | Đồng bộ các trận (không ghi trùng nhờ `clientId`) |
| GET | `/api/leaderboard?levelId=level1&top=10` | Bảng xếp hạng toàn cầu |
| GET | `/api/stats` | Thống kê tổng quan |
| GET | `/` | Trang web thống kê |

**Bảo mật:** mật khẩu được băm bằng PBKDF2-SHA256 (100.000 vòng, có muối). Token phiên dài 256 bit, hết hạn sau 30 ngày. Mọi truy vấn đều dùng tham số, nên không bị SQL injection. Máy chủ kiểm tra dữ liệu trận đấu (điểm, số sao, kết quả) để hạn chế gian lận cơ bản.

## 8. Kỹ thuật nổi bật (để trình bày trong báo cáo)

- **Thuật toán A\*** tìm đường trên lưới, dùng hàng đợi ưu tiên kiểu binary heap và heuristic Manhattan.
- **Thiết kế hướng dữ liệu** bằng ScriptableObject. Đợt quân được mô tả bằng một chuỗi ngắn, ví dụ `"footman*10/0.8@1+3"`.
- **Các mẫu thiết kế:** State Machine (GameManager), Singleton, Observer (dùng `event`), Object Pool (`UnityEngine.Pool`), Factory (ModelFactory, UIFactory).
- **Mô hình 3D sinh bằng code** từ các khối cơ bản, không cần file model ngoài. Âm thanh cũng được tổng hợp bằng code, nhạc nền dùng thang ngũ cung.
- **Bối cảnh thủ tục:** địa hình đồi núi sinh bằng nhiễu Perlin (mesh low-poly), hào nước, thành ốc có hàng rào cọc và chòi canh, cầu gỗ cùng trại giặc ở mỗi cổng, ruộng lúa nước, làng nhà sàn, lũy tre, hồ có thuyền, rừng, dãy núi mờ trong sương, mây trôi đổ bóng, chim bay.
- **Tối ưu vẽ:** các vật thể tĩnh được gộp thành mesh lớn theo material và theo từng ô lưới 40×40 (`Mesh.CombineMeshes`). Số renderer giảm từ khoảng 9.000 xuống khoảng 1.000. Chỉ cây ở gần khu chơi mới có hiệu ứng gió lay.
- **Đồ họa URP:** hậu kỳ gồm ACES tonemapping, bloom, vignette; ánh sáng môi trường dạng gradient; camera Cinemachine có hiệu ứng rung (Impulse).
- **Offline-first + đồng bộ không trùng lặp (idempotent):** mỗi trận có `client_id` dạng GUID, nên gửi lại nhiều lần cũng không bị ghi trùng.
