using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoLoa
{
    public enum ButtonStyle { Primary, Secondary, Danger, Ghost }

    /// <summary>
    /// Bộ công cụ dựng giao diện uGUI bằng code theo bảng màu thống nhất:
    /// bảng (panel) bo góc, chữ TextMeshPro font Be Vietnam Pro, nút có hiệu ứng hover/nhấn, thanh trượt, ô nhập...
    /// </summary>
    public static class UIFactory
    {
        static TMP_FontAsset font, fontBold;
        static Sprite rounded, roundedSmall, circle;
        static readonly Dictionary<string, Sprite> icons = new();

        public static TMP_FontAsset Font
        {
            get
            {
                if (font == null) font = Resources.Load<TMP_FontAsset>("CoLoa/Fonts/BeVietnamPro-Regular SDF");
                if (font == null) font = TMP_Settings.defaultFontAsset;
                return font;
            }
        }

        public static TMP_FontAsset FontBold
        {
            get
            {
                if (fontBold == null) fontBold = Resources.Load<TMP_FontAsset>("CoLoa/Fonts/BeVietnamPro-Bold SDF");
                if (fontBold == null) fontBold = Font;
                return fontBold;
            }
        }

        public static bool PointerOverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // ------------------------------------------------------------ Sprite sinh bằng code
        public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRounded(64, 18);
        public static Sprite RoundedSmall => roundedSmall != null ? roundedSmall : roundedSmall = MakeRounded(32, 8);
        public static Sprite Circle => circle != null ? circle : circle = MakeRounded(64, 32, border: false);

        static Sprite MakeRounded(int size, int radius, bool border = true)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            var b = border ? radius : 0;
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        /// <summary>Biểu tượng vẽ bằng code: coin, heart, flag, star, lock, sword, clock, user, wifi.</summary>
        public static Sprite Icon(string name)
        {
            if (icons.TryGetValue(name, out var s) && s != null) return s;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            Func<float, float, float> shape = name switch
            {
                "coin" => (x, y) => Mathf.Max(Disc(x, y, 0, 0, 0.9f) - Ring(x, y, 0, 0, 0.62f, 0.08f) * 0.55f, 0),
                "heart" => (x, y) => Mathf.Max(Disc(x, y, -0.35f, 0.25f, 0.45f), Mathf.Max(Disc(x, y, 0.35f, 0.25f, 0.45f), Tri(x, y, -0.8f, 0.2f, 0.8f, 0.2f, 0, -0.85f))),
                "flag" => (x, y) => Mathf.Max(Box(x, y, -0.6f, 0, 0.07f, 0.9f), Tri(x, y, -0.55f, 0.85f, -0.55f, 0.05f, 0.75f, 0.45f)),
                "star" => (x, y) => Star(x, y),
                "lock" => (x, y) => Mathf.Max(Box(x, y, 0, -0.3f, 0.65f, 0.5f), Ring(x, y, 0, 0.25f, 0.42f, 0.12f) * (y > 0.1f ? 1 : 0)),
                "sword" => (x, y) => Mathf.Max(Box(Rx(x, y), Ry(x, y), 0, 0.15f, 0.1f, 0.75f), Box(Rx(x, y), Ry(x, y), 0, -0.55f, 0.4f, 0.07f)),
                "clock" => (x, y) => Mathf.Max(Ring(x, y, 0, 0, 0.8f, 0.13f), Mathf.Max(Box(x, y, 0, 0.25f, 0.06f, 0.3f), Box(x, y, 0.2f, 0, 0.25f, 0.06f))),
                "user" => (x, y) => Mathf.Max(Disc(x, y, 0, 0.35f, 0.38f), Disc(x, y, 0, -0.9f, 0.75f) * (y > -0.85f ? 1 : 0)),
                "wifi" => (x, y) => Mathf.Max(Disc(x, y, 0, -0.6f, 0.15f), Mathf.Max(Ring(x, y, 0, -0.6f, 0.55f, 0.11f), Ring(x, y, 0, -0.6f, 1.0f, 0.11f)) * (y > -0.5f && Mathf.Abs(x) < (y + 0.75f) ? 1 : 0)),
                _ => (x, y) => Disc(x, y, 0, 0, 0.8f)
            };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;
                // khử răng cưa bằng siêu lấy mẫu 2x2
                float a = 0;
                for (int sy = 0; sy < 2; sy++)
                for (int sx = 0; sx < 2; sx++)
                    a += shape(fx + (sx - 0.5f) / n, fy + (sy - 0.5f) / n);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a / 4f) * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            icons[name] = s;
            return s;
        }

        static float Rx(float x, float y) => (x + y) * 0.7071f;
        static float Ry(float x, float y) => (y - x) * 0.7071f;
        static float Disc(float x, float y, float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r ? 1 : 0;
        static float Ring(float x, float y, float cx, float cy, float r, float w) { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); return Mathf.Abs(d - r) <= w ? 1 : 0; }
        static float Box(float x, float y, float cx, float cy, float hw, float hh) => Mathf.Abs(x - cx) <= hw && Mathf.Abs(y - cy) <= hh ? 1 : 0;

        static float Tri(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = (x - bx) * (ay - by) - (ax - bx) * (y - by);
            float d2 = (x - cx) * (by - cy) - (bx - cx) * (y - cy);
            float d3 = (x - ax) * (cy - ay) - (cx - ax) * (y - ay);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return neg && pos ? 0 : 1;
        }

        /// <summary>Ngôi sao 5 cánh: kiểm tra điểm nằm trong đa giác 10 đỉnh (xen kẽ bán kính ngoài / trong).</summary>
        static float Star(float x, float y)
        {
            const int n = 10;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ai = Mathf.PI / 2 + i * Mathf.PI / 5, aj = Mathf.PI / 2 + j * Mathf.PI / 5;
                float ri = i % 2 == 0 ? 0.98f : 0.42f, rj = j % 2 == 0 ? 0.98f : 0.42f;
                float xi = Mathf.Cos(ai) * ri, yi = Mathf.Sin(ai) * ri - 0.06f;
                float xj = Mathf.Cos(aj) * rj, yj = Mathf.Sin(aj) * rj - 0.06f;
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside ? 1 : 0;
        }

        // ------------------------------------------------------------ Khung giao diện
        public static Canvas CreateCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(this RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Đặt neo + kích thước + vị trí. anchor (0..1) cũng là pivot.</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color, Sprite sprite = null)
        {
            var rt = Node(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite ?? Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Node(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            img.preserveAspect = true;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left, bool bold = false)
        {
            var rt = Node(parent, "Text");
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = bold ? FontBold : Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.characterSpacing = bold ? 2f : 0.5f;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        /// <summary>Chữ tiêu đề lớn có viền tối.</summary>
        public static TextMeshProUGUI Title(Transform parent, string text, float size, Color color)
        {
            var t = Text(parent, text, size, color, TextAlignmentOptions.Center, true);
            t.characterSpacing = 4f;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow; // chữ hoa có dấu tiếng Việt cao hơn khung -> không cắt
            t.fontMaterial.EnableKeyword("UNDERLAY_ON");
            t.fontMaterial.SetColor("_UnderlayColor", Palette.WithAlpha(Palette.Shadow, 0.85f));
            t.fontMaterial.SetFloat("_UnderlayOffsetX", 0.6f);
            t.fontMaterial.SetFloat("_UnderlayOffsetY", -0.6f);
            t.fontMaterial.SetFloat("_UnderlaySoftness", 0.25f);
            t.outlineWidth = 0.12f;
            t.outlineColor = Palette.Shadow;
            return t;
        }

        public static Button Btn(Transform parent, string label, Action onClick, ButtonStyle style = ButtonStyle.Primary, float fontSize = 30)
        {
            Color bg = style switch
            {
                ButtonStyle.Primary => Palette.Gold,
                ButtonStyle.Danger => Palette.Danger,
                ButtonStyle.Ghost => Palette.WithAlpha(Palette.Cream, 0.08f),
                _ => Palette.InkLight
            };
            Color fg = style == ButtonStyle.Primary ? Palette.Ink : Palette.Cream;
            var img = Panel(parent, "Btn_" + label, bg);
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            var txt = Text(img.transform, label, fontSize, fg, TextAlignmentOptions.Center, true);
            txt.rectTransform.Stretch(12, 4, 12, 4);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            img.gameObject.AddComponent<ButtonFx>();
            return btn;
        }

        public static void SetLabel(this Button b, string label)
        {
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            if (t) t.text = label;
        }

        public static Slider MakeSlider(Transform parent, float value, Action<float> onChange)
        {
            var root = Node(parent, "Slider");
            var slider = root.gameObject.AddComponent<Slider>();
            var bg = Panel(root, "Track", Palette.WithAlpha(Palette.Shadow, 0.9f), RoundedSmall);
            bg.rectTransform.Stretch(0, 14, 0, 14);
            var fillArea = Node(root, "FillArea").Stretch(0, 14, 0, 14);
            var fill = Panel(fillArea, "Fill", Palette.Gold, RoundedSmall);
            fill.rectTransform.Stretch();
            var handleArea = Node(root, "HandleArea").Stretch(12, 0, 12, 0);
            var handle = Panel(handleArea, "Handle", Palette.Cream, Circle);
            handle.rectTransform.sizeDelta = new Vector2(30, 30);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0; slider.maxValue = 1;
            slider.value = value;
            slider.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return slider;
        }

        public static Toggle MakeToggle(Transform parent, string label, bool value, Action<bool> onChange)
        {
            var root = Node(parent, "Toggle_" + label);
            var toggle = root.gameObject.AddComponent<Toggle>();
            var box = Panel(root, "Box", Palette.Shadow, RoundedSmall);
            box.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(40, 40), Vector2.zero);
            var check = Panel(box.transform, "Check", Palette.Gold, RoundedSmall);
            check.rectTransform.Stretch(7, 7, 7, 7);
            var txt = Text(root, label, 26, Palette.Cream);
            txt.rectTransform.Stretch(56, 0, 0, 0);
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = value;
            toggle.onValueChanged.AddListener(v => { AudioManager.PlayStatic(Sfx.Click, 0.6f); onChange?.Invoke(v); });
            return toggle;
        }

        public static TMP_InputField MakeInput(Transform parent, string placeholder, bool password = false)
        {
            var bg = Panel(parent, "Input", Palette.WithAlpha(Palette.Shadow, 0.95f), RoundedSmall);
            var field = bg.gameObject.AddComponent<TMP_InputField>();
            var viewport = Node(bg.transform, "Viewport").Stretch(16, 6, 16, 6);
            viewport.gameObject.AddComponent<RectMask2D>();
            var ph = Text(viewport, placeholder, 26, Palette.WithAlpha(Palette.Cream, 0.35f));
            ph.rectTransform.Stretch();
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            var txt = Text(viewport, "", 26, Palette.Cream);
            txt.rectTransform.Stretch();
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            field.textViewport = viewport;
            field.textComponent = txt;
            field.placeholder = ph;
            field.fontAsset = Font;
            field.pointSize = 26;
            field.caretColor = Palette.Gold;
            field.customCaretColor = true;
            field.selectionColor = Palette.WithAlpha(Palette.Gold, 0.35f);
            if (password) { field.contentType = TMP_InputField.ContentType.Password; field.inputType = TMP_InputField.InputType.Password; }
            field.targetGraphic = bg;
            return field;
        }

        public static VerticalLayoutGroup VLayout(GameObject go, float spacing, RectOffset padding = null, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding ?? new RectOffset(0, 0, 0, 0);
            v.childAlignment = align;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HLayout(GameObject go, float spacing, RectOffset padding = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = padding ?? new RectOffset(0, 0, 0, 0);
            h.childAlignment = align;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            return h;
        }

        /// <summary>Cố định kích thước mong muốn của phần tử trong Layout Group.</summary>
        public static T Size<T>(this T c, float w = -1, float h = -1, float flexW = -1) where T : Component
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0) le.preferredWidth = w;
            if (h >= 0) le.preferredHeight = h;
            if (flexW >= 0) le.flexibleWidth = flexW;
            return c;
        }
    }

    /// <summary>Hiệu ứng nút: phóng nhẹ khi rê chuột, nhún khi nhấn, phát tiếng click.</summary>
    public class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        float target = 1f, current = 1f;
        Selectable sel;

        void Awake() => sel = GetComponent<Selectable>();

        public void OnPointerEnter(PointerEventData e) { if (Interactable) target = 1.04f; }
        public void OnPointerExit(PointerEventData e) => target = 1f;
        public void OnPointerDown(PointerEventData e)
        {
            if (!Interactable) { AudioManager.PlayStatic(Sfx.Error, 0.4f); return; }
            target = 0.95f;
            AudioManager.PlayStatic(Sfx.Click, 0.7f, 0.05f);
        }
        public void OnPointerUp(PointerEventData e) => target = Interactable ? 1.04f : 1f;

        bool Interactable => sel == null || sel.IsInteractable();

        void OnDisable() { target = current = 1f; transform.localScale = Vector3.one; }

        void Update()
        {
            if (Mathf.Abs(current - target) < 0.001f) return;
            current = Mathf.Lerp(current, target, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
            transform.localScale = Vector3.one * current;
        }
    }
}
