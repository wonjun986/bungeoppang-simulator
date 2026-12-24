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

        public static void UseFont(Font preferred)
        {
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
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.15f;
            t.raycastTarget = false;
            return t;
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
                Label(img.transform, "Text", text, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Stretch(8f);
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

        /// <summary>둥근 모서리 흰 사각형 (9-slice). 색은 Image.color로</summary>
        public static Sprite RoundedSprite()
        {
            if (rounded != null) return rounded;
            const int size = 48, radius = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d + 0.5f)));
            }
            tex.Apply();
            rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            rounded.name = "UIRounded";
            return rounded;
        }
    }
}
