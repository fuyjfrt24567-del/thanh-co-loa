using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CoLoa
{
    /// <summary>Phần giao diện trong trận: HUD, bảng thông tin trụ, thông báo đợt quân, tạm dừng, kết thúc.</summary>
    public partial class UIManager
    {
        TextMeshProUGUI goldText, livesText, waveText, waveInfo, hintText, speedLabel, bannerText, bannerSub, connMini;
        Button waveButton, speedButton;
        Image connDot;
        RectTransform banner, towerPanel;
        readonly List<(TowerData data, Button btn, Image bg)> towerCards = new();
        TextMeshProUGUI tpName, tpLevel, tpStats, tpKills;
        Button tpUpgrade, tpSell;
        LevelSession session;
        int shownGold = -1;
        Coroutine goldTween;

        // ================================================================ HUD
        RectTransform BuildHud()
        {
            var s = NewScreen("HUD");
            session = gm.Session;

            // Thanh tài nguyên trên cùng bên trái
            var bar = UIFactory.Panel(s, "TopBar", Palette.WithAlpha(Palette.Ink, 0.88f));
            bar.rectTransform.Place(new Vector2(0, 1), new Vector2(640, 84), new Vector2(24, -24));
            UIFactory.HLayout(bar.gameObject, 14, new RectOffset(24, 24, 10, 10), TextAnchor.MiddleLeft);
            goldText = Stat(bar.transform, "coin", Palette.Gold, 150);
            livesText = Stat(bar.transform, "heart", Palette.Danger, 170);
            waveText = Stat(bar.transform, "flag", Palette.Cream, 210);

            // Thông tin đợt quân + nút gọi đợt (giữa trên)
            var waveBox = UIFactory.Node(s, "WaveBox").Place(new Vector2(0.5f, 1), new Vector2(900, 140), new Vector2(0, -24));
            waveButton = UIFactory.Btn(waveBox, "Bắt đầu đợt 1  [Space]", () => session.StartNextWave(), ButtonStyle.Primary, 28);
            ((RectTransform)waveButton.transform).Place(new Vector2(0.5f, 1), new Vector2(560, 72), Vector2.zero);
            waveInfo = UIFactory.Text(waveBox, "", 22, Palette.Cream, TextAlignmentOptions.Center, true);
            waveInfo.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(900, 40), new Vector2(0, -82));
            waveInfo.outlineWidth = 0.2f;
            waveInfo.outlineColor = Palette.Shadow;

            // Nút tốc độ + tạm dừng (phải trên)
            var right = UIFactory.Node(s, "TopRight").Place(new Vector2(1, 1), new Vector2(420, 84), new Vector2(-24, -24));
            UIFactory.HLayout(right.gameObject, 12, null, TextAnchor.MiddleRight);
            var conn = UIFactory.Panel(right, "Conn", Palette.WithAlpha(Palette.Ink, 0.88f));
            conn.Size(190, 64);
            connDot = UIFactory.Img(conn.transform, "Dot", UIFactory.Circle, Palette.Good);
            connDot.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(18, 18), new Vector2(20, 0));
            connMini = UIFactory.Text(conn.transform, "ONLINE", 20, Palette.Cream, TextAlignmentOptions.MidlineLeft, true);
            connMini.rectTransform.Stretch(48, 0, 10, 0);
            speedButton = UIFactory.Btn(right, "x1", gm.ToggleSpeed, ButtonStyle.Secondary, 30);
            speedButton.Size(84, 64);
            UIFactory.Btn(right, "II", gm.Pause, ButtonStyle.Secondary, 30).Size(84, 64);

            // Thẻ chọn trụ (dưới giữa)
            var cards = UIFactory.Panel(s, "TowerBar", Palette.WithAlpha(Palette.Ink, 0.88f));
            cards.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(1040, 172), new Vector2(0, 20));
            UIFactory.HLayout(cards.gameObject, 14, new RectOffset(16, 16, 14, 14));
            foreach (var t in GameContent.Towers)
            {
                var data = t;
                var btn = UIFactory.Btn(cards.transform, "", () => gm.Build.BeginPlacing(data), ButtonStyle.Secondary);
                btn.Size(240, 144);
                Destroy(btn.GetComponentInChildren<TextMeshProUGUI>().gameObject);
                var name = UIFactory.Text(btn.transform, t.displayName, 22, Palette.Cream, TextAlignmentOptions.Center, true);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(180, 34), new Vector2(14, -10));
                var coin = UIFactory.Img(btn.transform, "Coin", UIFactory.Icon("coin"), Palette.Gold);
                coin.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(26, 26), new Vector2(-28, 12));
                var cost = UIFactory.Text(btn.transform, t.cost.ToString(), 26, Palette.Gold, TextAlignmentOptions.MidlineLeft, true);
                cost.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(80, 34), new Vector2(30, 8));
                var key = UIFactory.Panel(btn.transform, "Key", Palette.WithAlpha(Palette.Shadow, 0.9f), UIFactory.RoundedSmall);
                key.raycastTarget = false;
                key.rectTransform.Place(new Vector2(0, 1), new Vector2(34, 34), new Vector2(8, -8));
                var kt = UIFactory.Text(key.transform, t.hotkey, 20, Palette.Cream, TextAlignmentOptions.Center, true);
                kt.rectTransform.Stretch();
                var desc = UIFactory.Text(btn.transform, t.description, 16, Palette.WithAlpha(Palette.Cream, 0.65f), TextAlignmentOptions.Top);
                desc.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(222, 56), new Vector2(0, -46));
                towerCards.Add((t, btn, btn.GetComponent<Image>()));
            }

            // Bảng thông tin trụ đang chọn (phải giữa)
            var tp = UIFactory.Panel(s, "TowerPanel", Palette.WithAlpha(Palette.Ink, 0.92f));
            towerPanel = tp.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(380, 430), new Vector2(-24, 20));
            tpName = UIFactory.Text(tp.transform, "", 32, Palette.Gold, TextAlignmentOptions.Center, true);
            tpName.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(340, 46), new Vector2(0, -18));
            tpLevel = UIFactory.Text(tp.transform, "", 22, Palette.Cream, TextAlignmentOptions.Center);
            tpLevel.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(340, 32), new Vector2(0, -64));
            tpStats = UIFactory.Text(tp.transform, "", 22, Palette.Cream, TextAlignmentOptions.TopLeft);
            tpStats.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(320, 140), new Vector2(0, -106));
            tpKills = UIFactory.Text(tp.transform, "", 20, Palette.WithAlpha(Palette.Cream, 0.6f), TextAlignmentOptions.Center);
            tpKills.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(340, 30), new Vector2(0, 170));
            tpUpgrade = UIFactory.Btn(tp.transform, "Nâng cấp", () => gm.Build.UpgradeSelected(), ButtonStyle.Primary, 24);
            ((RectTransform)tpUpgrade.transform).Place(new Vector2(0.5f, 0), new Vector2(330, 62), new Vector2(0, 94));
            tpSell = UIFactory.Btn(tp.transform, "Bán", () => gm.Build.SellSelected(), ButtonStyle.Danger, 24);
            ((RectTransform)tpSell.transform).Place(new Vector2(0.5f, 0), new Vector2(330, 56), new Vector2(0, 24));
            towerPanel.gameObject.SetActive(false);

            // Gợi ý thao tác (dưới trái)
            hintText = UIFactory.Text(s, "", 21, Palette.WithAlpha(Palette.Cream, 0.85f), TextAlignmentOptions.BottomLeft);
            hintText.rectTransform.Place(new Vector2(0, 0), new Vector2(380, 160), new Vector2(24, 24));
            hintText.outlineWidth = 0.2f;
            hintText.outlineColor = Palette.Shadow;

            // Biểu ngữ thông báo đợt
            banner = UIFactory.Node(s, "Banner").Place(new Vector2(0.5f, 0.62f), new Vector2(1200, 200), Vector2.zero);
            bannerText = UIFactory.Title(banner, "", 96, Palette.Gold);
            bannerText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(1200, 130), new Vector2(0, 30));
            bannerSub = UIFactory.Text(banner, "", 30, Palette.Cream, TextAlignmentOptions.Center, true);
            bannerSub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(1200, 50), new Vector2(0, -50));
            bannerSub.outlineWidth = 0.2f;
            bannerSub.outlineColor = Palette.Shadow;
            banner.gameObject.SetActive(false);

            session.Changed += RefreshHud;
            session.WaveStarted += OnWaveStarted;
            session.CastleHit += () => StartCoroutine(Punch(livesText.transform.parent));
            gm.Build.SelectionChanged += RefreshHud;
            return s;
        }

        TextMeshProUGUI Stat(Transform parent, string icon, Color color, float width)
        {
            var row = UIFactory.Node(parent, "Stat_" + icon);
            row.Size(width, 64);
            var img = UIFactory.Img(row, "Icon", UIFactory.Icon(icon), color);
            img.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(40, 40), Vector2.zero);
            var t = UIFactory.Text(row, "0", 34, Palette.Cream, TextAlignmentOptions.MidlineLeft, true);
            t.rectTransform.Stretch(50, 0, 0, 0);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        public void ShowHud()
        {
            Show(hudScreen);
            RefreshHud();
        }

        void Update()
        {
            if (session == null || gm.State != GameState.Playing) return;
            // cập nhật đếm ngược mỗi khung hình
            UpdateWaveBox();
        }

        void UpdateWaveBox()
        {
            if (session.Finished) { waveButton.gameObject.SetActive(false); waveInfo.text = ""; return; }
            bool canCall = session.CanCallWave;
            waveButton.gameObject.SetActive(canCall);
            if (session.WaitingFirstWave)
            {
                waveButton.SetLabel("Bắt đầu đợt 1  [Space]");
                waveInfo.text = "Xây trụ phòng thủ rồi bấm bắt đầu!";
            }
            else if (canCall && session.Countdown > 0)
            {
                int sec = Mathf.CeilToInt(session.Countdown);
                waveButton.SetLabel($"Gọi đợt {session.WavesStarted + 1} sớm  +{sec * 2} vàng");
                waveInfo.text = $"Đợt tiếp theo sau {sec} giây";
            }
            else if (session.Spawning)
                waveInfo.text = $"<color=#D9503F>Quân giặc đang tấn công!</color>  Còn {Enemy.Active.Count} địch trên chiến trường";
            else
                waveInfo.text = Enemy.Active.Count > 0 ? $"Còn {Enemy.Active.Count} địch" : "";
        }

        public void RefreshHud()
        {
            if (session == null || goldText == null) return;
            if (shownGold < 0) { shownGold = session.Gold; goldText.text = N(session.Gold); }
            else if (shownGold != session.Gold)
            {
                if (goldTween != null) StopCoroutine(goldTween);
                goldTween = StartCoroutine(CountTo(session.Gold));
            }
            livesText.text = $"{session.Lives}/{session.Level.lives}";
            livesText.color = session.Lives <= session.Level.lives * 0.3f ? Palette.Danger : Palette.Cream;
            waveText.text = $"Đợt {Mathf.Max(1, session.WavesStarted)}/{session.TotalWaves}";
            speedButton.SetLabel(gm.GameSpeed > 1.5f ? "x2" : "x1");
            UpdateWaveBox();

            var build = gm.Build;
            foreach (var (data, btn, bg) in towerCards)
            {
                bool afford = session.CanAfford(data.cost);
                btn.interactable = afford;
                bg.color = build.Placing == data ? Palette.Jade : Palette.InkLight;
            }

            var t = build.Selected;
            towerPanel.gameObject.SetActive(t != null);
            if (t != null)
            {
                var st = t.Stats;
                tpName.text = t.Data.displayName;
                tpLevel.text = $"Cấp {t.Level}/{t.Data.MaxLevel}";
                string extra = t.Data.kind switch
                {
                    TowerKind.Crossbow => $"\nXuyên: {st.pierce} địch",
                    TowerKind.Catapult => $"\nBán kính nổ: {st.splashRadius:0.0}",
                    TowerKind.Drum => $"\nLàm chậm: {st.slow * 100:0}%",
                    _ => ""
                };
                string next = "";
                if (t.CanUpgrade)
                {
                    var nx = t.Data.levels[t.Level];
                    next = $" <color=#6BBF59>» {nx.damage:0}</color>";
                }
                tpStats.text = $"Sát thương: <b>{st.damage:0}</b>{next}\nTầm bắn: <b>{st.range:0.0}</b>\nTốc độ: <b>{st.fireRate:0.00}</b>/giây{extra}";
                tpKills.text = $"Đã hạ {t.Kills} địch · {N((int)t.DamageDealt)} sát thương";
                tpUpgrade.gameObject.SetActive(t.CanUpgrade);
                if (t.CanUpgrade)
                {
                    tpUpgrade.SetLabel($"Nâng cấp [U]  -{t.UpgradeCost}");
                    tpUpgrade.interactable = session.CanAfford(t.UpgradeCost);
                }
                tpSell.SetLabel($"Bán [X]  +{t.SellValue}");
            }

            hintText.text = build.Placing != null
                ? $"<b>{build.Placing.displayName}</b>\nClick ô cỏ để xây\nGiữ Shift: xây liên tiếp\nChuột phải / Esc: huỷ"
                : build.Selected != null
                    ? "U: nâng cấp · X: bán\nEsc: bỏ chọn"
                    : "1-4: chọn trụ · Space: gọi đợt\nF: tốc độ x2 · Esc: tạm dừng\nWASD · Q/E · cuộn chuột: camera";
        }

        void RefreshHudStatus()
        {
            if (connMini == null) return;
            connMini.text = svc.IsOnline ? (svc.IsLoggedIn ? "ONLINE" : "ONLINE·KHÁCH") : "OFFLINE";
            connDot.color = svc.IsOnline ? Palette.Good : Palette.Danger;
        }

        IEnumerator CountTo(int target)
        {
            int from = shownGold;
            yield return Ease.Tween(0.3f, k =>
            {
                shownGold = Mathf.RoundToInt(Mathf.Lerp(from, target, k));
                goldText.text = N(shownGold);
            }, Ease.OutCubic);
            StartCoroutine(Punch(goldText.transform.parent));
        }

        IEnumerator Punch(Transform t)
        {
            yield return Ease.Tween(0.2f, k => { if (t) t.localScale = Vector3.one * (1f + 0.18f * (1f - k)); }, Ease.OutCubic);
        }

        void OnWaveStarted(int index)
        {
            var wave = session.Level.waves[index];
            var parts = new List<string>();
            bool boss = false;
            foreach (var g in wave.groups)
            {
                var e = GameContent.Enemy(g.enemyId);
                if (e == null) continue;
                if (e.isBoss) boss = true;
                parts.Add($"{g.count} {e.displayName.ToLower()}");
            }
            bool last = index == session.TotalWaves - 1;
            StartCoroutine(Banner(boss ? "TƯỚNG GIẶC XUẤT TRẬN!" : last ? $"ĐỢT CUỐI {index + 1}" : $"ĐỢT {index + 1}",
                string.Join("  ·  ", parts), boss ? Palette.Danger : Palette.Gold));
        }

        IEnumerator Banner(string title, string sub, Color color)
        {
            banner.gameObject.SetActive(true);
            bannerText.text = title;
            bannerText.color = color;
            bannerSub.text = sub;
            if (!banner.TryGetComponent<CanvasGroup>(out var cg)) cg = banner.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 1;
            yield return Ease.Tween(0.35f, k => banner.localScale = Vector3.one * k, Ease.OutBack);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Ease.Tween(0.3f, k => { cg.alpha = 1 - k; banner.localScale = Vector3.one * (1 - 0.2f * k); }, Ease.OutCubic);
            banner.gameObject.SetActive(false);
        }

        // ================================================================ Tạm dừng
        RectTransform BuildPause()
        {
            var s = NewScreen("Pause");
            var sc = UIFactory.Panel(s, "Scrim", Palette.WithAlpha(Palette.Shadow, 0.7f));
            sc.sprite = null;
            sc.rectTransform.Stretch();
            var panel = UIFactory.Panel(s, "Dialog", Palette.WithAlpha(Palette.Ink, 0.96f));
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(560, 520), Vector2.zero);
            var h = UIFactory.Title(panel.transform, "TẠM DỪNG", 56, Palette.Gold);
            h.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(520, 90), new Vector2(0, -30));
            var col = UIFactory.Node(panel.transform, "Col").Stretch(50, 140, 50, 40);
            UIFactory.VLayout(col.gameObject, 14);
            UIFactory.Btn(col, "Tiếp tục", gm.Resume).Size(h: 76);
            UIFactory.Btn(col, "Chơi lại", gm.Restart, ButtonStyle.Secondary).Size(h: 66);
            UIFactory.Btn(col, "Cài đặt", () => ShowSettings(pauseScreen), ButtonStyle.Secondary).Size(h: 66);
            UIFactory.Btn(col, "Về màn hình chính", gm.QuitToTitle, ButtonStyle.Ghost).Size(h: 62);
            return s;
        }

        public void ShowPause() => Show(pauseScreen, true);

        // ================================================================ Kết thúc
        public void ShowEnd(bool won)
        {
            var body = Dialog(endScreen, won ? "CHIẾN THẮNG!" : "THÀNH ĐÃ THẤT THỦ", 900, 760, scrim: true);
            var heading = lastHeading;
            heading.color = won ? Palette.Gold : Palette.Danger;
            heading.fontSize = 64;

            var col = UIFactory.Node(body, "Col").Stretch();
            UIFactory.VLayout(col.gameObject, 12);
            UIFactory.Text(col, won ? $"Màn {session.Level.number}: {session.Level.title} đã được bảo vệ an toàn." : "Quân giặc đã tràn vào thành. Hãy củng cố phòng tuyến và thử lại!",
                24, Palette.WithAlpha(Palette.Cream, 0.8f), TextAlignmentOptions.Center).Size(h: 64);

            var stars = UIFactory.Node(col, "Stars");
            stars.Size(h: 110);
            UIFactory.HLayout(stars.gameObject, 22);
            var starImgs = new List<Image>();
            for (int i = 0; i < 3; i++)
            {
                var img = UIFactory.Img(stars, "Star", UIFactory.Icon("star"), Palette.WithAlpha(Palette.Cream, 0.15f));
                img.Size(100, 100);
                starImgs.Add(img);
            }

            var m = gm.LastMatch;
            var grid = UIFactory.Panel(col, "Stats", Palette.WithAlpha(Palette.InkLight, 0.8f));
            grid.Size(h: 230);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(350, 46);
            gl.spacing = new Vector2(40, 2);
            gl.padding = new RectOffset(20, 20, 14, 14);
            gl.childAlignment = TextAnchor.MiddleCenter;
            StatLine(grid.transform, "Điểm", N(m.Score), Palette.Gold);
            StatLine(grid.transform, "Quân địch bị hạ", m.Kills.ToString(), Palette.Cream);
            StatLine(grid.transform, "Máu thành còn lại", $"{m.LivesLeft}/{session.Level.lives}", Palette.Cream);
            StatLine(grid.transform, "Đợt đã vượt qua", $"{m.WavesCleared}/{m.TotalWaves}", Palette.Cream);
            StatLine(grid.transform, "Vàng kiếm được", N(m.GoldEarned), Palette.Cream);
            StatLine(grid.transform, "Thời gian", $"{(int)m.DurationSec / 60:00}:{(int)m.DurationSec % 60:00}", Palette.Cream);
            StatLine(grid.transform, "Trụ đã xây", session.Towers.Count.ToString(), Palette.Cream);
            StatLine(grid.transform, "Tổng sát thương", N((int)session.DamageTotal), Palette.Cream);

            var saveText = UIFactory.Text(col, SaveStatus(), 21, Palette.WithAlpha(Palette.Cream, 0.65f), TextAlignmentOptions.Center);
            saveText.Size(h: 34);
            StartCoroutine(UpdateSaveStatus(saveText));

            var row = UIFactory.Node(col, "Buttons");
            row.Size(h: 74);
            UIFactory.HLayout(row.gameObject, 16);
            bool hasNext = won && GameContent.LevelByNumber(session.Level.number + 1) != null;
            if (hasNext) UIFactory.Btn(row, "Màn tiếp theo", gm.NextLevel).Size(260, 70);
            UIFactory.Btn(row, "Chơi lại", gm.Restart, hasNext ? ButtonStyle.Secondary : ButtonStyle.Primary).Size(220, 70);
            UIFactory.Btn(row, "Về menu", gm.QuitToTitle, ButtonStyle.Ghost).Size(200, 70);

            Show(endScreen, true);
            StartCoroutine(RevealStars(starImgs, m.Stars));
        }

        string SaveStatus()
        {
            if (!svc.StoreAvailable) return "Không lưu được: CSDL cục bộ lỗi";
            if (svc.Player.IsGuest) return "Đã lưu vào CSDL SQLite trên máy (khách). Đăng nhập để lên bảng xếp hạng toàn cầu.";
            if (svc.IsOnline && svc.IsLoggedIn) return svc.PendingSyncCount == 0 ? "Đã lưu vào SQLite và đồng bộ lên máy chủ" : "Đã lưu SQLite · đang đồng bộ lên máy chủ...";
            return "Đã lưu SQLite (offline) · sẽ tự đồng bộ khi có mạng";
        }

        IEnumerator UpdateSaveStatus(TextMeshProUGUI t)
        {
            for (int i = 0; i < 10 && t; i++)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                if (t) t.text = SaveStatus();
            }
        }

        static void StatLine(Transform parent, string label, string value, Color valueColor)
        {
            var row = UIFactory.Node(parent, "Line");
            var l = UIFactory.Text(row, label, 24, Palette.WithAlpha(Palette.Cream, 0.7f), TextAlignmentOptions.MidlineLeft);
            l.rectTransform.Stretch();
            var v = UIFactory.Text(row, value, 26, valueColor, TextAlignmentOptions.MidlineRight, true);
            v.rectTransform.Stretch();
        }

        IEnumerator RevealStars(List<Image> imgs, int count)
        {
            yield return new WaitForSecondsRealtime(0.4f);
            for (int i = 0; i < count; i++)
            {
                var img = imgs[i];
                img.color = Palette.Gold;
                AudioManager.PlayStatic(Sfx.Coin, 0.8f, 0f, 0f);
                yield return Ease.Tween(0.35f, k => img.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, k), Ease.OutBack);
                yield return new WaitForSecondsRealtime(0.12f);
            }
        }
    }
}
