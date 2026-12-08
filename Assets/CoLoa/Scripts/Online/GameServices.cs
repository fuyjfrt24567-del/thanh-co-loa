using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoLoa.Persistence;
using UnityEngine;

namespace CoLoa.Online
{
    public enum ConnectionState { Checking, Online, Offline, ForcedOffline }

    /// <summary>
    /// Dịch vụ dùng chung, tồn tại xuyên suốt các lần nạp scene (DontDestroyOnLoad):
    ///  - CSDL cục bộ SQLite (chế độ OFFLINE luôn hoạt động)
    ///  - Kết nối máy chủ (chế độ ONLINE): đăng nhập, đồng bộ, bảng xếp hạng toàn cầu
    /// Chiến lược "offline-first": mọi kết quả trận đều ghi vào SQLite trước (synced = 0),
    /// khi có mạng và đã đăng nhập thì đẩy lên máy chủ rồi đánh dấu synced = 1.
    /// </summary>
    public class GameServices : MonoBehaviour
    {
        public static GameServices Instance { get; private set; }

        public const string DefaultServerUrl = "http://localhost:5080";
        const float HealthInterval = 10f;

        public LocalStore Store { get; private set; }
        public ApiClient Api { get; private set; }
        public PlayerRecord Player { get; private set; }
        public ConnectionState Connection { get; private set; } = ConnectionState.Checking;
        public string LastSyncMessage { get; private set; } = "";
        public bool StoreAvailable => Store != null;
        public string StoreError { get; private set; }

        public bool IsOnline => Connection == ConnectionState.Online;
        public bool IsLoggedIn => Player != null && !Player.IsGuest && Player.HasToken;

        /// <summary>Báo khi trạng thái kết nối / tài khoản / đồng bộ thay đổi (UI lắng nghe để cập nhật).</summary>
        public event Action Changed;

        float healthTimer;
        bool checking, syncing;
        readonly Dictionary<string, LevelProgress> memoryProgress = new(); // dự phòng nếu SQLite lỗi

        public static GameServices Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[GameServices]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameServices>();
            Instance.Init();
            return Instance;
        }

        void Init()
        {
            try
            {
                Store = new LocalStore(LocalStore.DefaultPath);
                var activeId = Store.GetSetting("active_player_id");
                Player = activeId != null && long.TryParse(activeId, out var id) ? Store.GetPlayer(id) : null;
                Player ??= Store.EnsureGuest();
                Debug.Log($"[CoLoa] CSDL cục bộ: {Store.FilePath}");
            }
            catch (Exception e)
            {
                StoreError = e.Message;
                Debug.LogError("[CoLoa] Không mở được CSDL SQLite: " + e.Message);
                Player = new PlayerRecord { Id = 0, Username = LocalStore.GuestUsername, DisplayName = "Khách", IsGuest = true };
            }

            Api = new ApiClient(ServerUrl) { Token = Player.AuthToken };
            if (ForceOffline) Connection = ConnectionState.ForcedOffline;
            _ = CheckConnection();
        }

        void OnDestroy()
        {
            if (Instance == this) { Store?.Dispose(); Instance = null; }
        }

        void Update()
        {
            healthTimer += Time.unscaledDeltaTime;
            if (healthTimer >= HealthInterval)
            {
                healthTimer = 0;
                _ = CheckConnection();
            }
        }

        // ------------------------------------------------------------ Cài đặt
        public string ServerUrl
        {
            get => Store?.GetSetting("server_url", DefaultServerUrl) ?? DefaultServerUrl;
            set { Store?.SetSetting("server_url", value); Api.BaseUrl = value; _ = CheckConnection(); }
        }

        public bool ForceOffline
        {
            get => Store?.GetBool("force_offline", false) ?? false;
            set
            {
                Store?.SetBool("force_offline", value);
                Connection = value ? ConnectionState.ForcedOffline : ConnectionState.Checking;
                Changed?.Invoke();
                if (!value) _ = CheckConnection();
            }
        }

        public float MusicVolume { get => Store?.GetFloat("music_vol", 0.6f) ?? 0.6f; set => Store?.SetFloat("music_vol", value); }
        public float SfxVolume { get => Store?.GetFloat("sfx_vol", 0.8f) ?? 0.8f; set => Store?.SetFloat("sfx_vol", value); }

        // ------------------------------------------------------------ Kết nối
        public async Task CheckConnection()
        {
            if (ForceOffline) { SetConnection(ConnectionState.ForcedOffline); return; }
            if (checking) return;
            checking = true;
            try
            {
                var r = await Api.Health();
                bool wasOnline = IsOnline;
                SetConnection(r.Ok ? ConnectionState.Online : ConnectionState.Offline);
                // Vừa có mạng trở lại -> tự đồng bộ các trận chơi offline
                if (IsOnline && !wasOnline && IsLoggedIn) await Sync();
            }
            finally { checking = false; }
        }

        void SetConnection(ConnectionState s)
        {
            if (Connection == s) return;
            Connection = s;
            Changed?.Invoke();
        }

        // ------------------------------------------------------------ Tài khoản
        public async Task<string> Login(string username, string password)
        {
            if (!IsOnline) return "Đang ở chế độ offline - không thể đăng nhập.";
            var r = await Api.Login(username.Trim(), password);
            if (!r.Ok) { if (r.NetworkError) SetConnection(ConnectionState.Offline); return r.Error; }
            await OnAuthenticated(r.Data);
            return null;
        }

        public async Task<string> Register(string username, string password, string displayName)
        {
            if (!IsOnline) return "Đang ở chế độ offline - không thể đăng ký.";
            var r = await Api.Register(username.Trim(), password, string.IsNullOrWhiteSpace(displayName) ? username.Trim() : displayName.Trim());
            if (!r.Ok) { if (r.NetworkError) SetConnection(ConnectionState.Offline); return r.Error; }
            await OnAuthenticated(r.Data);
            return null;
        }

        async Task OnAuthenticated(AuthResponse a)
        {
            if (Store != null)
            {
                Player = Store.UpsertOnlinePlayer(a.username, a.displayName, a.userId, a.token);
                Store.SetSetting("active_player_id", Player.Id.ToString());
            }
            else Player = new PlayerRecord { Username = a.username, DisplayName = a.displayName, ServerUserId = a.userId, AuthToken = a.token };
            Api.Token = a.token;
            Changed?.Invoke();
            await PullProgress();
            await Sync();
        }

        public async void Logout()
        {
            if (IsLoggedIn && IsOnline) await Api.Logout();
            if (Store != null && Player != null && !Player.IsGuest) Store.ClearToken(Player.Id);
            SwitchToGuest();
        }

        public void SwitchToGuest()
        {
            if (Store != null)
            {
                Player = Store.EnsureGuest();
                Store.SetSetting("active_player_id", Player.Id.ToString());
            }
            Api.Token = null;
            Changed?.Invoke();
        }

        /// <summary>Chọn lại một hồ sơ đã từng đăng nhập trên máy (chơi offline bằng tài khoản đó).</summary>
        public void SwitchToPlayer(PlayerRecord p)
        {
            Player = p;
            Store?.SetSetting("active_player_id", p.Id.ToString());
            Api.Token = p.AuthToken;
            Changed?.Invoke();
            if (IsOnline && IsLoggedIn) _ = Sync();
        }

        // ------------------------------------------------------------ Tiến trình & trận đấu
        public Dictionary<string, LevelProgress> Progress() => Store != null ? Store.GetProgress(Player.Id) : memoryProgress;

        public bool IsLevelUnlocked(LevelData level)
        {
            if (level.number <= 1) return true;
            var prev = GameContent.LevelByNumber(level.number - 1);
            return prev != null && Progress().TryGetValue(prev.id, out var p) && p.Stars > 0;
        }

        /// <summary>Lưu kết quả trận: ghi SQLite trước, sau đó thử đồng bộ lên máy chủ.</summary>
        public void RecordMatch(MatchRecord m)
        {
            m.PlayerId = Player.Id;
            if (Store != null)
            {
                Store.SaveMatch(m);
                Changed?.Invoke();
                if (IsOnline && IsLoggedIn) _ = Sync();
            }
            else if (m.Result == "win")
            {
                memoryProgress.TryGetValue(m.LevelId, out var p);
                p ??= new LevelProgress { LevelId = m.LevelId };
                p.Stars = Mathf.Max(p.Stars, m.Stars);
                p.BestScore = Mathf.Max(p.BestScore, m.Score);
                memoryProgress[m.LevelId] = p;
            }
        }

        public int PendingSyncCount => Store != null && Player != null ? Store.CountUnsynced(Player.Id) : 0;

        async Task PullProgress()
        {
            if (Store == null || !IsLoggedIn) return;
            var r = await Api.GetProgress();
            if (!r.Ok) { HandleFailure(r.Status, r.Error); return; }
            foreach (var lv in r.Data.levels ?? Array.Empty<ProgressDto>())
                Store.MergeProgress(Player.Id, lv.levelId, lv.stars, lv.bestScore);
            Changed?.Invoke();
        }

        /// <summary>Đẩy các trận chưa đồng bộ lên máy chủ và gộp tiến trình máy chủ trả về.</summary>
        public async Task Sync()
        {
            if (Store == null || !IsOnline || !IsLoggedIn || syncing) return;
            syncing = true;
            try
            {
                var pending = Store.GetUnsyncedMatches(Player.Id);
                if (pending.Count == 0) { LastSyncMessage = "Đã đồng bộ"; Changed?.Invoke(); return; }
                var batch = new MatchBatch
                {
                    matches = pending.Select(m => new MatchDto
                    {
                        clientId = m.ClientId, levelId = m.LevelId, result = m.Result, score = m.Score, stars = m.Stars,
                        wavesCleared = m.WavesCleared, totalWaves = m.TotalWaves, kills = m.Kills, livesLeft = m.LivesLeft,
                        goldEarned = m.GoldEarned, durationSec = m.DurationSec, playedAt = m.PlayedAt
                    }).ToArray()
                };
                var r = await Api.UploadMatches(batch);
                if (!r.Ok) { HandleFailure(r.Status, r.Error); return; }
                Store.MarkSynced(r.Data.acceptedIds ?? pending.Select(m => m.ClientId).ToArray());
                foreach (var lv in r.Data.levels ?? Array.Empty<ProgressDto>())
                    Store.MergeProgress(Player.Id, lv.levelId, lv.stars, lv.bestScore);
                LastSyncMessage = $"Đã đồng bộ {pending.Count} trận";
                Changed?.Invoke();
            }
            finally { syncing = false; }
        }

        void HandleFailure(long status, string error)
        {
            if (status == 0) SetConnection(ConnectionState.Offline);
            else if (status == 401 && Store != null)
            {
                // Phiên đăng nhập hết hạn -> giữ hồ sơ để chơi offline, yêu cầu đăng nhập lại
                Store.ClearToken(Player.Id);
                Player.AuthToken = null;
                Api.Token = null;
            }
            LastSyncMessage = error;
            Changed?.Invoke();
        }

        // ------------------------------------------------------------ Bảng xếp hạng
        /// <summary>Online: bảng xếp hạng toàn cầu từ máy chủ. Offline: bảng xếp hạng trên máy từ SQLite.</summary>
        public async Task<(List<ScoreEntry> entries, bool global)> Leaderboard(string levelId)
        {
            if (IsOnline)
            {
                var r = await Api.Leaderboard(levelId, 10);
                if (r.Ok)
                    return ((r.Data.entries ?? Array.Empty<LeaderboardEntryDto>()).Select(e => new ScoreEntry
                    { Rank = e.rank, DisplayName = e.displayName, Score = e.score, Stars = e.stars, PlayedAt = e.playedAt }).ToList(), true);
                if (r.NetworkError) SetConnection(ConnectionState.Offline);
            }
            return (Store != null ? Store.LocalLeaderboard(levelId) : new List<ScoreEntry>(), false);
        }
    }
}
