using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>코드로 uGUI 요소(패널·글자·버튼·막대)를 만드는 도우미. GameUI가 화면을 만들 때 씀</summary>
    public static class UIKit
    {
        private const int UILayer = 5;
        private static Font osFont;
        private static Sprite rounded;

        /// <summary>지금 쓰는 글꼴 (GameUI가 정함)</summary>
        public static Font Font { get; private set; }

        private static bool fontIsHeavy;
        private static float lineSpacing = 1.15f;

        /// <summary>heavy = 원래 굵은 글꼴 (굵게를 한 번 더 하면 뭉개져서 안 함). spacing = 줄 간격</summary>
        public static void UseFont(Font preferred, bool heavy = false, float spacing = 1.15f)
        {
            fontIsHeavy = preferred != null && heavy;
            lineSpacing = preferred != null ? spacing : 1.15f;
            if (preferred != null)
            {
                Font = preferred;
                return;
            }
            if (osFont == null)
                osFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "NanumGothic", "Noto Sans CJK KR", "Arial" }, 32);
            Font = osFont;
        }

        /// <summary>문장 속 굵은 글자. 원래 굵은 글꼴이면 그대로 (한글이 뭉개지지 않게)</summary>
        public static string Bold(string text) => fontIsHeavy ? text : $"<b>{text}</b>";

        /// <summary>별 다섯 개 글자 (채운 별 on 색, 빈 별 off 색). 리치 텍스트</summary>
        public static string Stars(int filled, Color on, Color off)
        {
            filled = Mathf.Clamp(filled, 0, 5);
            return $"<color=#{ColorUtility.ToHtmlStringRGBA(on)}>{new string('★', filled)}</color>" +
                   $"<color=#{ColorUtility.ToHtmlStringRGBA(off)}>{new string('☆', 5 - filled)}</color>";
        }

        /// <summary>1234 → "1,234원"</summary>
        public static string Won(int amount) => amount.ToString("N0", CultureInfo.InvariantCulture) + "원";

        // ---- 배치 ----
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = UILayer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>한 점(anchor) 기준으로 놓기</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>부모를 꽉 채우기 (inset만큼 안쪽으로)</summary>
        public static RectTransform Stretch(this RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        /// <summary>버튼 글자 자리: 아래 두께만큼 올려서 버튼 면 가운데로</summary>
        public static RectTransform Lift(this RectTransform rt, float inset)
        {
            rt.Stretch(inset);
            rt.offsetMin += new Vector2(0f, ButtonLip);
            return rt;
        }

        public static T Layout<T>(this T c, float preferredHeight = -1f, float preferredWidth = -1f) where T : Component
        {
            if (!c.TryGetComponent(out LayoutElement le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (preferredHeight >= 0f) le.preferredHeight = preferredHeight;
            if (preferredWidth >= 0f) le.preferredWidth = preferredWidth;
            return c;
        }

        // ---- 요소 ----
        /// <summary>둥근 모서리 패널</summary>
        public static Image Panel(Transform parent, string name, Color color, bool roundedCorners = true)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (roundedCorners)
            {
                img.sprite = RoundedSprite();
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = fontIsHeavy ? FontStyle.Normal : style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = lineSpacing;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>아이콘 그림 (UIIcons, TitleArt). 비율은 그대로</summary>
        public static Image Icon(Transform parent, string name, Sprite sprite, Color? tint = null)
        {
            Image img = Panel(parent, name, tint ?? Color.white, roundedCorners: false);
            img.sprite = sprite;
            img.preserveAspect = true;
            return img;
        }

        /// <summary>글자에 어두운 그림자 (밝은 배경 위에서도 읽히게)</summary>
        public static Text WithShadow(this Text t, float distance = 2f)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.6f);
            s.effectDistance = new Vector2(distance, -distance);
            return t;
        }

        public static Button Button(Transform parent, string name, string text, int fontSize, Color bg, Color fg, Action onClick)
        {
            Image img = Panel(parent, name, bg);
            img.sprite = ButtonSprite();
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.9f, 0.78f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.fadeDuration = 0.08f;
            b.colors = colors;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            if (!string.IsNullOrEmpty(text))
                Label(img.transform, "Text", text, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Lift(8f);
            return b;
        }

        /// <summary>막대: 배경 + 채움. 채움 정도는 SetFill</summary>
        public static Image Bar(Transform parent, string name, Color back, Color fill)
        {
            Image bg = Panel(parent, name, back);
            Image f = Panel(bg.transform, "Fill", fill);
            f.rectTransform.Stretch();
            return f;
        }

        public static void SetFill(Image fill, float t)
        {
            RectTransform rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
            // 아주 짧으면 둥근 모서리가 찌그러져서 숨김
            fill.enabled = t > 0.02f;
        }

        /// <summary>끄는 막대 (0~1, 가운데에 눈금). 손잡이를 끌거나 막대를 눌러서 바꿈</summary>
        public static Slider Slider(Transform parent, string name, Color back, Color fill, float value, Action<float> onChange)
        {
            const float Knob = 34f, Thick = 16f;
            // 막대보다 넉넉한 자리를 눌러도 되게
            Image hit = Panel(parent, name, Color.clear, roundedCorners: false);
            hit.raycastTarget = true;

            // 손잡이가 끝에서 튀어나오지 않게 안쪽만 오감
            RectTransform Lane(string laneName, float height)
            {
                RectTransform rt = Rect(laneName, hit.transform);
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.sizeDelta = new Vector2(-Knob, height);
                return rt;
            }

            RectTransform track = Lane("Track", Thick);
            Panel(track, "Back", back).rectTransform.Stretch().sizeDelta = new Vector2(Knob, 0f);
            Image bar = Panel(track, "Fill", fill);
            bar.rectTransform.sizeDelta = new Vector2(Knob, 0f);
            RectTransform lane = Lane("Handle", Knob);
            Panel(lane, "Middle", back).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, Knob - 4f));
            Image knob = Panel(lane, "Knob", Color.white);
            knob.sprite = CardSprite();
            knob.raycastTarget = true;
            knob.rectTransform.sizeDelta = new Vector2(Knob, 0f);

            var slider = hit.gameObject.AddComponent<Slider>();
            slider.fillRect = bar.rectTransform;
            slider.handleRect = knob.rectTransform;
            slider.targetGraphic = knob;
            slider.navigation = new Navigation { mode = Navigation.Mode.None }; // 마우스로만
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }

        public static VerticalLayoutGroup Column(GameObject go, float spacing, RectOffset padding, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding;
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup Row(GameObject go, float spacing, bool expandWidth)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = expandWidth;
            h.childForceExpandHeight = true;
            return h;
        }

        /// <summary>종이 카드처럼: 가장자리에 한 톤 진한 테두리 + 아래로 옅은 그림자</summary>
        public static Image AsCard(this Image img)
        {
            img.sprite = CardSprite();
            var shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.28f);
            shadow.effectDistance = new Vector2(0f, -8f);
            return img;
        }

        private const int ButtonLip = 6;
        private static Sprite button, card;

        /// <summary>둥근 모서리 흰 사각형 (9-slice). 색은 Image.color로</summary>
        public static Sprite RoundedSprite() => rounded != null ? rounded : rounded = MakeRounded("UIRounded", (x, y, d) => Color.white);

        /// <summary>버튼: 아래에 진한 두께, 윗변에 밝은 선</summary>
        private static Sprite ButtonSprite() => button != null ? button : button = MakeRounded("UIButton", (x, y, d) =>
            Color.white * (RoundedEdge(x, y - ButtonLip) < 0f ? 1f : 0.7f));

        /// <summary>카드: 가장자리 테두리 (크림색 카드에 얹으면 연한 갈색)</summary>
        private static Sprite CardSprite() => card != null ? card : card = MakeRounded("UICard", (x, y, d) =>
            d > -4f ? new Color(0.8f, 0.62f, 0.44f) : Color.white);

        private const int RoundedSize = 48, RoundedRadius = 16;

        /// <summary>둥근 사각형 가장자리까지 거리 (안쪽이 음수)</summary>
        private static float RoundedEdge(float x, float y)
        {
            float cx = Mathf.Clamp(x, RoundedRadius, RoundedSize - RoundedRadius);
            float cy = Mathf.Clamp(y, RoundedRadius, RoundedSize - RoundedRadius);
            return Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) - RoundedRadius;
        }

        private static Sprite MakeRounded(string name, Func<float, float, float, Color> color)
        {
            const int size = RoundedSize, radius = RoundedRadius;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = RoundedEdge(x + 0.5f, y + 0.5f);
                Color c = color(x + 0.5f, y + 0.5f, d);
                c.a = Mathf.Clamp01(0.5f - d);
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            Sprite made = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            made.name = name;
            return made;
        }
    }
}
