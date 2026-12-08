using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace CoLoa.Online
{
    // ---------------------------------------------------------------- DTO (khớp JSON của máy chủ)
    [Serializable] public class AuthRequest { public string username; public string password; public string displayName; }
    [Serializable] public class AuthResponse { public string token; public long userId; public string username; public string displayName; }
    [Serializable] public class ProgressDto { public string levelId; public int stars; public int bestScore; }
    [Serializable] public class ProgressResponse { public ProgressDto[] levels; }
    [Serializable]
    public class MatchDto
    {
        public string clientId; public string levelId; public string result;
        public int score; public int stars; public int wavesCleared; public int totalWaves;
        public int kills; public int livesLeft; public int goldEarned; public float durationSec; public string playedAt;
    }
    [Serializable] public class MatchBatch { public MatchDto[] matches; }
    [Serializable] public class SyncResponse { public int accepted; public string[] acceptedIds; public ProgressDto[] levels; }
    [Serializable] public class LeaderboardEntryDto { public int rank; public string displayName; public int score; public int stars; public string playedAt; }
    [Serializable] public class LeaderboardResponse { public string levelId; public LeaderboardEntryDto[] entries; }
    [Serializable] public class HealthResponse { public string status; public string serverTime; public string database; }
    [Serializable] class ErrorResponse { public string error; }

    /// <summary>Kết quả một lời gọi API.</summary>
    public class ApiResult<T>
    {
        public bool Ok;
        public long Status;      // mã HTTP, 0 = không kết nối được
        public string Error;
        public T Data;
        public bool NetworkError => Status == 0;
        public bool Unauthorized => Status == 401;
    }

    /// <summary>Gọi REST API của máy chủ game bằng UnityWebRequest, dùng async/await.</summary>
    public class ApiClient
    {
        public string BaseUrl;
        public string Token;
        public int TimeoutSeconds = 6;

        public ApiClient(string baseUrl) { BaseUrl = baseUrl; }

        public Task<ApiResult<HealthResponse>> Health() => Send<HealthResponse>("GET", "/api/health", null, timeout: 3);
        public Task<ApiResult<AuthResponse>> Login(string user, string pass) => Send<AuthResponse>("POST", "/api/auth/login", new AuthRequest { username = user, password = pass });
        public Task<ApiResult<AuthResponse>> Register(string user, string pass, string display) => Send<AuthResponse>("POST", "/api/auth/register", new AuthRequest { username = user, password = pass, displayName = display });
        public Task<ApiResult<HealthResponse>> Logout() => Send<HealthResponse>("POST", "/api/auth/logout", null);
        public Task<ApiResult<ProgressResponse>> GetProgress() => Send<ProgressResponse>("GET", "/api/progress", null);
        public Task<ApiResult<SyncResponse>> UploadMatches(MatchBatch batch) => Send<SyncResponse>("POST", "/api/matches", batch);
        public Task<ApiResult<LeaderboardResponse>> Leaderboard(string levelId, int top = 10) =>
            Send<LeaderboardResponse>("GET", $"/api/leaderboard?levelId={UnityWebRequest.EscapeURL(levelId)}&top={top}", null);

        async Task<ApiResult<T>> Send<T>(string method, string path, object body, int timeout = -1)
        {
            var url = BaseUrl.TrimEnd('/') + path;
            using var req = new UnityWebRequest(url, method) { downloadHandler = new DownloadHandlerBuffer() };
            req.timeout = timeout > 0 ? timeout : TimeoutSeconds;
            if (body != null)
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            if (!string.IsNullOrEmpty(Token)) req.SetRequestHeader("Authorization", "Bearer " + Token);

            var tcs = new TaskCompletionSource<bool>();
            req.SendWebRequest().completed += _ => tcs.TrySetResult(true);
            await tcs.Task;

            var result = new ApiResult<T> { Status = req.responseCode };
            string text = req.downloadHandler?.text;
            if (req.result == UnityWebRequest.Result.Success)
            {
                result.Ok = true;
                try { if (!string.IsNullOrEmpty(text)) result.Data = JsonUtility.FromJson<T>(text); }
                catch (Exception e) { result.Ok = false; result.Error = "Dữ liệu trả về không hợp lệ: " + e.Message; }
            }
            else if (req.result is UnityWebRequest.Result.ConnectionError)
            {
                result.Status = 0;
                result.Error = "Không kết nối được máy chủ";
            }
            else
            {
                string msg = null;
                try { msg = string.IsNullOrEmpty(text) ? null : JsonUtility.FromJson<ErrorResponse>(text)?.error; } catch { }
                result.Error = msg ?? $"Lỗi máy chủ ({req.responseCode})";
            }
            return result;
        }
    }
}
