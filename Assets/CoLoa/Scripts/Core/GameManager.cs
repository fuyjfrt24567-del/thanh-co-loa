using System.Collections;
using CoLoa.Online;
using CoLoa.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CoLoa
{
    public enum GameState { Title, Playing, Paused, Won, Lost }

    /// <summary>Yêu cầu khởi động: màn chơi cần vào ngay sau khi nạp lại scene (null = về màn hình chính).</summary>
    public static class LaunchRequest
    {
        public static string LevelId;

        /// <summary>
        /// Project tắt "Domain Reload" khi vào Play Mode (vào game nhanh hơn) nên biến static không tự xoá:
        /// reset thủ công mỗi lần bắt đầu chạy.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            LevelId = null;
            Enemy.Active.Clear();
        }
    }

    /// <summary>
    /// Bộ điều phối trung tâm (máy trạng thái): Title → Playing ⇄ Paused → Won/Lost.
    /// Là "chủ sở hữu duy nhất" của trạng thái game; UI, âm thanh, lưu trữ đều lắng nghe sự kiện từ đây.
    /// Chơi lại / đổi màn = nạp lại scene để mọi thứ sạch sẽ (dịch vụ dùng chung vẫn giữ nhờ DontDestroyOnLoad).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Title;
        public LevelSession Session { get; private set; }
        public BuildController Build { get; private set; }
        public CameraRig Rig { get; private set; }
        public UIManager UI { get; private set; }
        public float GameSpeed { get; private set; } = 1f;
        public MatchRecord LastMatch { get; private set; }

        public event System.Action<GameState> StateChanged;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            GameServices.Ensure();
            AudioManager.Ensure();

            var cam = Camera.main;
            Rig = new GameObject("CameraRig").AddComponent<CameraRig>();
            Rig.Setup(cam);
            Vfx.Create(transform);

            // Màn chơi: theo yêu cầu khởi động, nếu không thì lấy màn mới nhất đã mở khoá làm phông nền
            LevelData level = LaunchRequest.LevelId != null ? GameContent.Level(LaunchRequest.LevelId) : null;
            bool autoStart = level != null;
            if (level == null)
            {
                level = GameContent.Levels[0];
                foreach (var l in GameContent.Levels)
                    if (GameServices.Instance.IsLevelUnlocked(l)) level = l;
            }

            Session = new GameObject("LevelSession").AddComponent<LevelSession>();
            Session.Setup(level);
            Session.Ended += OnLevelEnded;
            Rig.Frame(Session.Map.Center, Session.Map.SizeWorld, autoStart ? 0f : 30f);

            Build = new GameObject("BuildController").AddComponent<BuildController>();
            Build.Init(Session);

            UI = new GameObject("UI").AddComponent<UIManager>();
            UI.Init(this);

            if (autoStart) StartPlaying();
            else EnterTitle();
        }

        void SetState(GameState s)
        {
            State = s;
            Time.timeScale = s == GameState.Playing ? GameSpeed : (s == GameState.Paused ? 0f : 1f);
            AudioManager.Instance?.SetDuck(s == GameState.Paused);
            StateChanged?.Invoke(s);
        }

        // ------------------------------------------------------------ Chuyển trạng thái
        void EnterTitle()
        {
            Rig.AutoOrbit = true;
            SetState(GameState.Title);
            UI.ShowTitle();
        }

        void StartPlaying()
        {
            Rig.AutoOrbit = false;
            Rig.Frame(Session.Map.Center, Session.Map.SizeWorld, 0f);
            SetState(GameState.Playing);
            UI.ShowHud();
        }

        /// <summary>Vào một màn chơi (nạp lại scene với yêu cầu khởi động).</summary>
        public void PlayLevel(string levelId)
        {
            LaunchRequest.LevelId = levelId;
            StartCoroutine(Reload());
        }

        public void Restart() => PlayLevel(Session.Level.id);

        public void NextLevel()
        {
            var next = GameContent.LevelByNumber(Session.Level.number + 1);
            if (next != null) PlayLevel(next.id);
            else QuitToTitle();
        }

        public void QuitToTitle()
        {
            if (State is GameState.Playing or GameState.Paused && Session.WavesStarted > 0 && !Session.Finished)
            {
                Session.Abandon();
                RecordMatch("quit");
            }
            LaunchRequest.LevelId = null;
            StartCoroutine(Reload());
        }

        IEnumerator Reload()
        {
            Time.timeScale = 1f;
            yield return UI.FadeOut();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Build.Cancel();
            SetState(GameState.Paused);
            UI.ShowPause();
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            SetState(GameState.Playing);
            UI.ShowHud();
        }

        public void ToggleSpeed()
        {
            GameSpeed = GameSpeed > 1.5f ? 1f : 2f;
            if (State == GameState.Playing) Time.timeScale = GameSpeed;
            UI.RefreshHud();
        }

        public void QuitApp()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnLevelEnded(bool won)
        {
            SetState(won ? GameState.Won : GameState.Lost);
            Build.Cancel();
            AudioManager.PlayStatic(won ? Sfx.Win : Sfx.Lose, 0.9f, 0f);
            if (won)
            {
                Vfx.Confetti(Session.Map.ToWorld(Session.Map.Castle) + Vector3.up * 2f);
                Rig.Shake(0.4f);
            }
            RecordMatch(won ? "win" : "lose");
            UI.ShowEnd(won);
        }

        void RecordMatch(string result)
        {
            LastMatch = new MatchRecord
            {
                LevelId = Session.Level.id,
                Result = result,
                Score = Session.Score,
                Stars = Session.Stars,
                WavesCleared = Session.WavesCleared,
                TotalWaves = Session.TotalWaves,
                Kills = Session.Kills,
                LivesLeft = Session.Lives,
                GoldEarned = Session.GoldEarned,
                DurationSec = Session.Elapsed,
            };
            GameServices.Instance.RecordMatch(LastMatch);
        }

        // ------------------------------------------------------------ Phím tắt
        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (State == GameState.Playing)
                {
                    if (Build.Placing != null || Build.Selected != null) Build.Cancel();
                    else Pause();
                }
                else if (State == GameState.Paused) Resume();
                else if (State == GameState.Title) UI.Back();
            }
            if (State == GameState.Playing)
            {
                if (kb.spaceKey.wasPressedThisFrame) Session.StartNextWave();
                if (kb.fKey.wasPressedThisFrame) ToggleSpeed();
                if (kb.pKey.wasPressedThisFrame) Pause();
            }
        }
    }
}
