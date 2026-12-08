using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using CoLoa.Online;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CoLoa
{
    /// <summary>
    /// Quản lý toàn bộ giao diện. Mỗi màn hình là một nhánh con của Canvas; chỉ một màn hình hiển thị tại một thời điểm
    /// (trừ HUD có thể nằm dưới lớp Tạm dừng / Kết thúc). Chuyển màn có hiệu ứng mờ dần.
    /// </summary>
    public partial class UIManager : MonoBehaviour
    {
        GameManager gm;
        GameServices svc;
        Canvas canvas;
        RectTransform root;
        CanvasGroup fader;
        RectTransform current;
        readonly List<RectTransform> screens = new();

        RectTransform titleScreen, levelScreen, accountScreen, boardScreen, settingsScreen, pauseScreen, endScreen, hudScreen;
        TextMeshProUGUI statusText, statusSub;
        Image statusDot;
        RectTransform settingsReturn;
        TextMeshProUGUI lastHeading;

        static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
        public static string N(int v) => v.ToString("N0", Vi);

        public void Init(GameManager manager)
        {
            gm = manager;
            svc = GameServices.Instance;
            EnsureEventSystem();
            canvas = UIFactory.CreateCanvas("Canvas", 10);
            canvas.transform.SetParent(transform, false);
            root = (RectTransform)canvas.transform;

            hudScreen = BuildHud();
            titleScreen = BuildTitle();
            levelScreen = NewScreen("LevelSelect");
            accountScreen = NewScreen("Account");
            boardScreen = NewScreen("Leaderboard");
            settingsScreen = NewScreen("Settings");
            pauseScreen = BuildPause();
            endScreen = NewScreen("End");
            BuildStatusPill();

            // lớp phủ chuyển cảnh
            var f = UIFactory.Panel(root, "Fader", Palette.Ink, null);
            f.sprite = null;
            f.rectTransform.Stretch();
            fader = f.gameObject.AddComponent<CanvasGroup>();
            fader.alpha = 1f;
            fader.blocksRaycasts = false;
            StartCoroutine(FadeIn());

            foreach (var sc in screens) sc.gameObject.SetActive(false);
            svc.Changed += RefreshStatus;
            RefreshStatus();
        }

        void OnDestroy()
        {
            if (svc != null) svc.Changed -= RefreshStatus;
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(go);
        }

        RectTransform NewScreen(string name)
        {
            var rt = UIFactory.Node(root, name).Stretch();
            rt.gameObject.AddComponent<CanvasGroup>();
            screens.Add(rt); // dựng khi đang hiện (TextMeshPro cần được khởi tạo), ẩn đi ở cuối Init
            return rt;
        }

        void Show(RectTransform screen, bool keepHud = false)
        {
            foreach (var s in screens) s.gameObject.SetActive(s == screen || (keepHud && s == hudScreen));
            current = screen;
            if (screen != hudScreen) StartCoroutine(PopIn(screen));
            statusPill.gameObject.SetActive(screen == titleScreen || screen == accountScreen || screen == settingsScreen || screen == boardScreen || screen == levelScreen);
        }

        IEnumerator PopIn(RectTransform screen)
        {
            var cg = screen.GetComponent<CanvasGroup>();
            var content = screen.childCount > 0 ? screen.GetChild(screen.childCount - 1) : null;
            yield return Ease.Tween(0.25f, k =>
            {
                cg.alpha = k;
                if (content) content.localScale = Vector3.one * Mathf.LerpUnclamped(0.94f, 1f, k);
            }, Ease.OutBack);
        }

        public IEnumerator FadeOut()
        {
            fader.blocksRaycasts = true;
            yield return Ease.Tween(0.3f, k => fader.alpha = k, Ease.OutCubic);
        }

        IEnumerator FadeIn()
        {
            yield return null;
            yield return Ease.Tween(0.45f, k => fader.alpha = 1f - k, Ease.OutCubic);
            fader.blocksRaycasts = false;
        }

        // ================================================================ Màn hình chính
        RectTransform BuildTitle()
        {
            var s = NewScreen("Title");
            var scrim = UIFactory.Panel(s, "Scrim", Palette.WithAlpha(Palette.Shadow, 0.28f));
            scrim.sprite = null;
            scrim.rectTransform.Stretch();
            scrim.raycastTarget = false;

            var content = UIFactory.Node(s, "Content").Stretch();
            var title = UIFactory.Title(content, "THỦ THÀNH CỔ LOA", 118, Palette.Gold);
            title.rectTransform.Place(new Vector2(0.5f, 0.66f), new Vector2(1600, 160), Vector2.zero);
            var sub = UIFactory.Text(content, "TOWER DEFENSE 3D  ·  GIỮ VỮNG THÀNH ỐC TRƯỚC QUÂN XÂM LƯỢC", 28, Palette.WithAlpha(Palette.Cream, 0.8f), TextAlignmentOptions.Center, true);
            sub.characterSpacing = 6f;
            sub.rectTransform.Place(new Vector2(0.5f, 0.66f), new Vector2(1600, 50), new Vector2(0, -110));

            var menu = UIFactory.Node(content, "Menu").Place(new Vector2(0.5f, 0.1f), new Vector2(440, 440), new Vector2(0, 30));
            UIFactory.VLayout(menu.gameObject, 14);
            UIFactory.Btn(menu, "Chơi", () => { ShowLevels(); }).Size(h: 80);
            UIFactory.Btn(menu, "Bảng xếp hạng", () => ShowLeaderboard(null), ButtonStyle.Secondary).Size(h: 66);
            UIFactory.Btn(menu, "Tài khoản", ShowAccount, ButtonStyle.Secondary).Size(h: 66);
            UIFactory.Btn(menu, "Cài đặt", () => ShowSettings(titleScreen), ButtonStyle.Secondary).Size(h: 66);
            UIFactory.Btn(menu, "Thoát", gm.QuitApp, ButtonStyle.Ghost).Size(h: 60);

            var footer = UIFactory.Text(content, "Điều khiển: Chuột trái xây/chọn · 1-4 chọn trụ · Space gọi đợt · WASD/QE/cuộn chuột điều khiển camera · Esc tạm dừng",
                20, Palette.WithAlpha(Palette.Cream, 0.55f), TextAlignmentOptions.Center);
            footer.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(1800, 40), new Vector2(0, 18));
            return s;
        }

        public void ShowTitle() => Show(titleScreen);

        public void Back()
        {
            if (current == titleScreen) return;
            if (current == settingsScreen && settingsReturn == pauseScreen) { Show(pauseScreen, true); return; }
            Show(titleScreen);
        }

        // ================================================================ Trạng thái kết nối
        RectTransform statusPill;

        void BuildStatusPill()
        {
            var pill = UIFactory.Panel(root, "StatusPill", Palette.WithAlpha(Palette.Ink, 0.88f));
            statusPill = pill.rectTransform.Place(new Vector2(1, 1), new Vector2(540, 92), new Vector2(-24, -24));
            statusDot = UIFactory.Img(pill.transform, "Dot", UIFactory.Circle, Palette.Good);
            statusDot.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(22, 22), new Vector2(24, 12));
            statusText = UIFactory.Text(pill.transform, "", 26, Palette.Cream, TextAlignmentOptions.MidlineLeft, true);
            statusText.rectTransform.Stretch(60, 10, 16, 40);
            statusSub = UIFactory.Text(pill.transform, "", 19, Palette.WithAlpha(Palette.Cream, 0.65f), TextAlignmentOptions.MidlineLeft);
            statusSub.rectTransform.Stretch(60, 50, 16, 8);
            statusPill.gameObject.SetActive(false);
        }

        void RefreshStatus()
        {
            if (statusText == null) return;
            string conn = svc.Connection switch
            {
                ConnectionState.Online => "ONLINE",
                ConnectionState.ForcedOffline => "OFFLINE (thủ công)",
                ConnectionState.Checking => "Đang kết nối...",
                _ => "OFFLINE"
            };
            statusDot.color = svc.IsOnline ? Palette.Good : svc.Connection == ConnectionState.Checking ? Palette.Gold : Palette.Danger;
            statusText.text = $"{conn}  ·  {svc.Player.DisplayName}";
            int pending = svc.PendingSyncCount;
            string acc = svc.Player.IsGuest ? "Chơi với tư cách khách" : svc.IsLoggedIn ? "Đã đăng nhập" : "Hồ sơ offline (cần đăng nhập lại)";
            statusSub.text = pending > 0 && !svc.Player.IsGuest ? $"{acc} · {pending} trận chờ đồng bộ" : acc;
            if (current == accountScreen) BuildAccountContent();
            RefreshHudStatus();
        }

        // ================================================================ Khung hộp thoại chung
        RectTransform Dialog(RectTransform screen, string heading, float width, float height, bool scrim = true)
        {
            screen.gameObject.SetActive(true);
            for (int i = screen.childCount - 1; i >= 0; i--) Destroy(screen.GetChild(i).gameObject);
            if (scrim)
            {
                var sc = UIFactory.Panel(screen, "Scrim", Palette.WithAlpha(Palette.Shadow, 0.55f));
                sc.sprite = null;
                sc.rectTransform.Stretch();
            }
            var panel = UIFactory.Panel(screen, "Dialog", Palette.WithAlpha(Palette.Ink, 0.96f));
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(width, height), Vector2.zero);
            var border = UIFactory.Panel(panel.transform, "Accent", Palette.Gold);
            border.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(width - 80, 6), new Vector2(0, -2));
            var h = UIFactory.Title(panel.transform, heading, 52, Palette.Gold);
            h.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(width - 80, 100), new Vector2(0, -22));
            lastHeading = h;
            var body = UIFactory.Node(panel.transform, "Body").Stretch(48, 120, 48, 40);
            return body;
        }

        // ================================================================ Chọn màn
        void ShowLevels()
        {
            var body = Dialog(levelScreen, "CHỌN MÀN CHƠI", 1560, 820);
            var row = UIFactory.Node(body, "Cards").Stretch(0, 0, 0, 90);
            UIFactory.HLayout(row.gameObject, 28, null, TextAnchor.MiddleCenter);
            var progress = svc.Progress();
            foreach (var lv in GameContent.Levels)
            {
                progress.TryGetValue(lv.id, out var p);
                bool unlocked = svc.IsLevelUnlocked(lv);
                var card = UIFactory.Panel(row, "Card_" + lv.id, unlocked ? Palette.InkLight : Palette.WithAlpha(Palette.InkLight, 0.5f));
                card.Size(460, 560);
                var badge = UIFactory.Panel(card.transform, "Badge", unlocked ? Palette.Gold : Palette.Stone, UIFactory.Circle);
                badge.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(84, 84), new Vector2(0, -22));
                var num = UIFactory.Text(badge.transform, lv.number.ToString(), 44, Palette.Ink, TextAlignmentOptions.Center, true);
                num.rectTransform.Stretch();
                var t = UIFactory.Text(card.transform, lv.title.ToUpper(), 38, unlocked ? Palette.Cream : Palette.WithAlpha(Palette.Cream, 0.5f), TextAlignmentOptions.Center, true);
                t.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(420, 56), new Vector2(0, -118));
                var story = UIFactory.Text(card.transform, lv.story, 22, Palette.WithAlpha(Palette.Cream, unlocked ? 0.75f : 0.4f), TextAlignmentOptions.Top);
                story.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(400, 120), new Vector2(0, -182));
                var info = UIFactory.Text(card.transform, $"{lv.waves.Length} đợt quân  ·  {lv.startGold} vàng  ·  {lv.lives} máu thành", 21, Palette.WithAlpha(Palette.Gold, unlocked ? 0.9f : 0.4f), TextAlignmentOptions.Center);
                info.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(420, 34), new Vector2(0, -310));

                var stars = UIFactory.Node(card.transform, "Stars").Place(new Vector2(0.5f, 0f), new Vector2(240, 64), new Vector2(0, 150));
                UIFactory.HLayout(stars.gameObject, 12);
                int got = p?.Stars ?? 0;
                for (int i = 0; i < 3; i++)
                    UIFactory.Img(stars, "Star", UIFactory.Icon("star"), i < got ? Palette.Gold : Palette.WithAlpha(Palette.Cream, 0.15f)).Size(60, 60);
                var best = UIFactory.Text(card.transform, p != null && p.BestScore > 0 ? $"Kỷ lục: {N(p.BestScore)} điểm" : "Chưa có kỷ lục", 22, Palette.WithAlpha(Palette.Cream, 0.7f), TextAlignmentOptions.Center);
                best.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(420, 34), new Vector2(0, 108));

                if (unlocked)
                {
                    var id = lv.id;
                    var b = UIFactory.Btn(card.transform, "Chơi", () => gm.PlayLevel(id));
                    ((RectTransform)b.transform).Place(new Vector2(0.5f, 0f), new Vector2(300, 70), new Vector2(0, 24));
                }
                else
                {
                    var lockIcon = UIFactory.Img(card.transform, "Lock", UIFactory.Icon("lock"), Palette.WithAlpha(Palette.Cream, 0.5f));
                    lockIcon.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(44, 44), new Vector2(0, 48));
                    var lt = UIFactory.Text(card.transform, "Hoàn thành màn trước để mở khoá", 19, Palette.WithAlpha(Palette.Cream, 0.5f), TextAlignmentOptions.Center);
                    lt.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(420, 30), new Vector2(0, 12));
                }
            }
            var back = UIFactory.Btn(body, "Quay lại", ShowTitle, ButtonStyle.Secondary);
            ((RectTransform)back.transform).Place(new Vector2(0.5f, 0f), new Vector2(280, 64), Vector2.zero);
            Show(levelScreen);
        }

        // ================================================================ Tài khoản
        TMP_InputField inUser, inPass, inDisplay;
        TextMeshProUGUI accountMsg;
        bool registerMode, busy;

        void ShowAccount()
        {
            Show(accountScreen);
            BuildAccountContent();
        }

        void BuildAccountContent()
        {
            var body = Dialog(accountScreen, "TÀI KHOẢN", 860, 820);
            var col = UIFactory.Node(body, "Col").Stretch();
            UIFactory.VLayout(col.gameObject, 14);

            var conn = UIFactory.Text(col, svc.IsOnline
                    ? $"<color=#6BBF59><size=150%>•</size></color> Đã kết nối máy chủ  <size=20><color=#F4E9D099>{svc.ServerUrl}</color></size>"
                    : $"<color=#D9503F><size=150%>•</size></color> Không kết nối máy chủ - đang chơi OFFLINE (dữ liệu lưu trong SQLite trên máy)",
                24, Palette.Cream, TextAlignmentOptions.Center);
            conn.Size(h: 40);

            if (svc.IsLoggedIn)
            {
                UIFactory.Text(col, $"Xin chào, <b>{svc.Player.DisplayName}</b>", 40, Palette.Cream, TextAlignmentOptions.Center).Size(h: 64);
                UIFactory.Text(col, $"Tên đăng nhập: {svc.Player.Username}  ·  Mã người chơi máy chủ: #{svc.Player.ServerUserId}", 22, Palette.WithAlpha(Palette.Cream, 0.7f), TextAlignmentOptions.Center).Size(h: 36);
                int pending = svc.PendingSyncCount;
                UIFactory.Text(col, pending > 0 ? $"{pending} trận chơi offline đang chờ đồng bộ" : (string.IsNullOrEmpty(svc.LastSyncMessage) ? "Dữ liệu đã đồng bộ" : svc.LastSyncMessage),
                    22, Palette.Gold, TextAlignmentOptions.Center).Size(h: 36);
                var sync = UIFactory.Btn(col, "Đồng bộ ngay", async () => { await svc.Sync(); BuildAccountContent(); });
                sync.interactable = svc.IsOnline;
                sync.Size(h: 68);
                UIFactory.Btn(col, "Đăng xuất", () => { svc.Logout(); }, ButtonStyle.Danger).Size(h: 64);
            }
            else
            {
                if (!svc.Player.IsGuest)
                    UIFactory.Text(col, $"Hồ sơ đang dùng: <b>{svc.Player.DisplayName}</b> (offline) - đăng nhập lại để đồng bộ", 22, Palette.Gold, TextAlignmentOptions.Center).Size(h: 36);

                var tabs = UIFactory.Node(col, "Tabs");
                tabs.Size(h: 60);
                UIFactory.HLayout(tabs.gameObject, 12);
                UIFactory.Btn(tabs, "Đăng nhập", () => { registerMode = false; BuildAccountContent(); }, registerMode ? ButtonStyle.Ghost : ButtonStyle.Primary, 26).Size(250, 56);
                UIFactory.Btn(tabs, "Đăng ký", () => { registerMode = true; BuildAccountContent(); }, registerMode ? ButtonStyle.Primary : ButtonStyle.Ghost, 26).Size(250, 56);

                inUser = UIFactory.MakeInput(col, "Tên đăng nhập (3-20 ký tự)");
                inUser.Size(h: 64);
                inPass = UIFactory.MakeInput(col, "Mật khẩu (tối thiểu 6 ký tự)", password: true);
                inPass.Size(h: 64);
                if (registerMode)
                {
                    inDisplay = UIFactory.MakeInput(col, "Tên hiển thị (tuỳ chọn)");
                    inDisplay.Size(h: 64);
                }
                var submit = UIFactory.Btn(col, registerMode ? "Tạo tài khoản" : "Đăng nhập", SubmitAuth);
                submit.interactable = svc.IsOnline;
                submit.Size(h: 70);
                accountMsg = UIFactory.Text(col, svc.IsOnline ? "" : "Cần kết nối máy chủ để đăng nhập. Bạn vẫn có thể chơi offline.", 22, Palette.Danger, TextAlignmentOptions.Center);
                accountMsg.Size(h: 34);

                // Các hồ sơ đã từng đăng nhập trên máy: cho phép chơi offline bằng hồ sơ đó
                var others = new List<Persistence.PlayerRecord>();
                if (svc.Store != null)
                    foreach (var p in svc.Store.AllPlayers())
                        if (!p.IsGuest && p.Id != svc.Player.Id) others.Add(p);
                if (!svc.Player.IsGuest || others.Count > 0)
                {
                    var row = UIFactory.Node(col, "Profiles");
                    row.Size(h: 56);
                    UIFactory.HLayout(row.gameObject, 10);
                    if (!svc.Player.IsGuest) UIFactory.Btn(row, "Chơi với tư cách khách", svc.SwitchToGuest, ButtonStyle.Secondary, 22).Size(300, 52);
                    foreach (var p in others.GetRange(0, Mathf.Min(3, others.Count)))
                    {
                        var rec = p;
                        UIFactory.Btn(row, "Hồ sơ: " + p.DisplayName, () => svc.SwitchToPlayer(rec), ButtonStyle.Secondary, 22).Size(250, 52);
                    }
                }
            }
            var back = UIFactory.Btn(col, "Quay lại", ShowTitle, ButtonStyle.Ghost);
            back.Size(h: 60);
        }

        async void SubmitAuth()
        {
            if (busy) return;
            string u = inUser.text, p = inPass.text;
            if (u.Trim().Length < 3 || p.Length < 6)
            {
                accountMsg.text = "Tên đăng nhập ≥ 3 ký tự, mật khẩu ≥ 6 ký tự.";
                AudioManager.PlayStatic(Sfx.Error);
                return;
            }
            busy = true;
            accountMsg.color = Palette.Gold;
            accountMsg.text = "Đang xử lý...";
            string err = registerMode ? await svc.Register(u, p, inDisplay ? inDisplay.text : "") : await svc.Login(u, p);
            busy = false;
            if (err != null)
            {
                if (accountMsg) { accountMsg.color = Palette.Danger; accountMsg.text = err; }
                AudioManager.PlayStatic(Sfx.Error);
                return;
            }
            AudioManager.PlayStatic(Sfx.Coin);
            BuildAccountContent();
        }

        // ================================================================ Bảng xếp hạng
        string boardLevel;

        public async void ShowLeaderboard(string levelId)
        {
            boardLevel = levelId ?? boardLevel ?? GameContent.Levels[0].id;
            var body = Dialog(boardScreen, "BẢNG XẾP HẠNG", 980, 860);
            Show(boardScreen);
            var col = UIFactory.Node(body, "Col").Stretch();
            UIFactory.VLayout(col.gameObject, 10);
            var tabs = UIFactory.Node(col, "Tabs");
            tabs.Size(h: 60);
            UIFactory.HLayout(tabs.gameObject, 12);
            foreach (var lv in GameContent.Levels)
            {
                var id = lv.id;
                UIFactory.Btn(tabs, $"Màn {lv.number}", () => ShowLeaderboard(id), id == boardLevel ? ButtonStyle.Primary : ButtonStyle.Ghost, 24).Size(220, 54);
            }
            var source = UIFactory.Text(col, "Đang tải...", 22, Palette.WithAlpha(Palette.Cream, 0.7f), TextAlignmentOptions.Center);
            source.overflowMode = TextOverflowModes.Overflow;
            source.Size(h: 40);
            var list = UIFactory.Node(col, "List");
            list.Size(h: 520);
            UIFactory.VLayout(list.gameObject, 6);
            UIFactory.Btn(col, "Quay lại", ShowTitle, ButtonStyle.Ghost).Size(h: 60);

            string requested = boardLevel;
            var (entries, global) = await svc.Leaderboard(requested);
            if (list == null || requested != boardLevel) return; // người dùng đã chuyển tab
            source.text = global ? "<color=#6BBF59><size=150%>•</size></color> TOÀN CẦU - dữ liệu từ máy chủ" : "<color=#D9503F><size=150%>•</size></color> TRÊN MÁY NÀY - dữ liệu từ SQLite (offline)";
            Header(list);
            if (entries.Count == 0)
                UIFactory.Text(list, "Chưa có ai chiến thắng màn này. Hãy là người đầu tiên!", 24, Palette.WithAlpha(Palette.Cream, 0.6f), TextAlignmentOptions.Center).Size(h: 80);
            foreach (var e in entries)
            {
                bool me = e.DisplayName == svc.Player.DisplayName;
                var row = UIFactory.Panel(list, "Row", me ? Palette.WithAlpha(Palette.Gold, 0.2f) : Palette.WithAlpha(Palette.InkLight, 0.8f), UIFactory.RoundedSmall);
                row.Size(h: 44);
                UIFactory.HLayout(row.gameObject, 8, new RectOffset(20, 20, 0, 0));
                Cell(row.transform, "#" + e.Rank, 80, e.Rank <= 3 ? Palette.Gold : Palette.Cream, true);
                Cell(row.transform, e.DisplayName, 350, Palette.Cream, me);
                Cell(row.transform, N(e.Score), 180, Palette.Cream, true);
                StarCell(row.transform, e.Stars, 120);
                Cell(row.transform, FormatDate(e.PlayedAt), 170, Palette.WithAlpha(Palette.Cream, 0.6f), false);
            }
        }

        void Header(RectTransform list)
        {
            var row = UIFactory.Node(list, "Header");
            row.Size(h: 36);
            UIFactory.HLayout(row.gameObject, 8, new RectOffset(20, 20, 0, 0));
            var c = Palette.WithAlpha(Palette.Cream, 0.5f);
            Cell(row, "HẠNG", 80, c, true, 18);
            Cell(row, "NGƯỜI CHƠI", 350, c, true, 18);
            Cell(row, "ĐIỂM", 180, c, true, 18);
            Cell(row, "SAO", 120, c, true, 18);
            Cell(row, "NGÀY", 170, c, true, 18);
        }

        static void StarCell(Transform row, int stars, float width)
        {
            var cell = UIFactory.Node(row, "Stars");
            cell.Size(width, 40);
            UIFactory.HLayout(cell.gameObject, 2, null, TextAnchor.MiddleLeft);
            for (int i = 0; i < 3; i++)
                UIFactory.Img(cell, "Star", UIFactory.Icon("star"), i < stars ? Palette.Gold : Palette.WithAlpha(Palette.Cream, 0.15f)).Size(26, 26);
        }

        static void Cell(Transform row, string text, float width, Color color, bool bold, float size = 23)
        {
            var t = UIFactory.Text(row, text, size, color, TextAlignmentOptions.MidlineLeft, bold);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.Size(width, 40);
        }

        static string FormatDate(string iso)
        {
            if (string.IsNullOrEmpty(iso)) return "";
            return System.DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var d)
                ? d.ToLocalTime().ToString("dd/MM/yyyy") : iso;
        }

        // ================================================================ Cài đặt
        void ShowSettings(RectTransform returnTo)
        {
            settingsReturn = returnTo;
            var body = Dialog(settingsScreen, "CÀI ĐẶT", 860, 800);
            var col = UIFactory.Node(body, "Col").Stretch();
            UIFactory.VLayout(col.gameObject, 12);
            var audio = AudioManager.Instance;

            UIFactory.Text(col, "Âm lượng nhạc nền", 24, Palette.Cream).Size(h: 34);
            UIFactory.MakeSlider(col, audio.MusicVolume, v => audio.MusicVolume = v).Size(h: 44);
            UIFactory.Text(col, "Âm lượng hiệu ứng", 24, Palette.Cream).Size(h: 34);
            UIFactory.MakeSlider(col, audio.SfxVolume, v => audio.SfxVolume = v).Size(h: 44);

            UIFactory.MakeToggle(col, "Chế độ OFFLINE (không kết nối máy chủ)", svc.ForceOffline, v => svc.ForceOffline = v).Size(h: 50);

            UIFactory.Text(col, "Địa chỉ máy chủ (ONLINE)", 24, Palette.Cream).Size(h: 34);
            var row = UIFactory.Node(col, "ServerRow");
            row.Size(h: 64);
            UIFactory.HLayout(row.gameObject, 12);
            var url = UIFactory.MakeInput(row, GameServices.DefaultServerUrl);
            url.text = svc.ServerUrl;
            url.Size(500, 60, 1);
            var check = UIFactory.Btn(row, "Lưu & kiểm tra", null, ButtonStyle.Secondary, 24);
            check.Size(250, 60);
            var status = UIFactory.Text(col, "", 22, Palette.Gold, TextAlignmentOptions.Center);
            status.Size(h: 34);
            check.onClick.AddListener(async () =>
            {
                status.text = "Đang kiểm tra...";
                svc.ServerUrl = url.text.Trim();
                await svc.CheckConnection();
                if (status) status.text = svc.IsOnline ? "Kết nối thành công!" : svc.ForceOffline ? "Đang bật chế độ offline" : "Không kết nối được máy chủ";
            });

            var dbInfo = svc.StoreAvailable ? $"CSDL cục bộ (SQLite): {svc.Store.FilePath}" : $"Lỗi CSDL cục bộ: {svc.StoreError}";
            var info = UIFactory.Text(col, dbInfo, 18, Palette.WithAlpha(Palette.Cream, 0.5f), TextAlignmentOptions.Center);
            info.Size(h: 52);
            UIFactory.Btn(col, "Quay lại", Back, ButtonStyle.Ghost).Size(h: 60);
            Show(settingsScreen, returnTo == pauseScreen);
        }
    }
}
