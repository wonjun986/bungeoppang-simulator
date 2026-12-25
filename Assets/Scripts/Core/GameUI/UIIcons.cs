using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    public enum UIIcon { Batter, RedBean, Custard, SweetPotato, Coin, Star, Heart, Check }

    /// <summary>
    /// UI 아이콘을 코드로 그림 (이미지 파일 없이). 스티커처럼 크림색 테두리 + 진한 외곽선이라 어두운 판·밝은 카드 어디에 놓아도 보임.
    /// 별·하트는 흰색이라 Image.color로 색을 정함. 처음 쓸 때 한 번만 그리고 다시 씀 (WarmUp으로 미리 그려 둘 수 있음)
    /// </summary>
    public static class UIIcons
    {
        private const int Size = 80;
        private const int Samples = 2; // 한 픽셀을 2×2로 나눠 봐서 가장자리를 부드럽게
        private const float Rim = 0.1f, Line = 0.08f; // 크림색 테두리, 외곽선 두께 (그림 반쪽 = 1)

        private static readonly Color Cream = new Color(1f, 0.97f, 0.9f);
        private static readonly Color Dark = new Color(0.27f, 0.13f, 0.08f);
        private static readonly Sprite[] made = new Sprite[Enum.GetValues(typeof(UIIcon)).Length];

        public static Sprite Get(UIIcon icon)
        {
            int i = (int)icon;
            if (made[i] == null) made[i] = Draw(icon);
            return made[i];
        }

        /// <summary>속 종류 아이콘 (없으면 반죽)</summary>
        public static UIIcon Of(FillingType f) =>
            f == FillingType.RedBean ? UIIcon.RedBean : f == FillingType.Custard ? UIIcon.Custard : f == FillingType.SweetPotato ? UIIcon.SweetPotato : UIIcon.Batter;

        /// <summary>전부 미리 그림 (장사 중에 처음 그리느라 멈칫하지 않게)</summary>
        public static void WarmUp()
        {
            foreach (UIIcon icon in Enum.GetValues(typeof(UIIcon))) Get(icon);
        }

        private static Sprite Draw(UIIcon icon)
        {
            Func<Vector2, Color> paint = Painter(icon);
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float r = 0f, g = 0f, b = 0f, a = 0f;
                for (int sy = 0; sy < Samples; sy++)
                for (int sx = 0; sx < Samples; sx++)
                {
                    var p = new Vector2((x + (sx + 0.5f) / Samples) / Size * 2f - 1f, (y + (sy + 0.5f) / Samples) / Size * 2f - 1f);
                    Color c = paint(p);
                    r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                }
                // 투명한 곳도 테두리 색으로 둬야 작게 그릴 때 검은 티가 안 생김
                pixels[y * Size + x] = a > 0f ? new Color(r / a, g / a, b / a, a / (Samples * Samples)) : new Color(Cream.r, Cream.g, Cream.b, 0f);
            }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Icon" + icon };
            tex.SetPixels(pixels);
            tex.Apply(true);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Icon" + icon;
            return sprite;
        }

        private static Func<Vector2, Color> Painter(UIIcon icon)
        {
            switch (icon)
            {
                case UIIcon.Batter: return Batter;
                case UIIcon.RedBean: return RedBean;
                case UIIcon.Custard: return Custard;
                case UIIcon.SweetPotato: return SweetPotato;
                case UIIcon.Coin: return Coin;
                case UIIcon.Star: return p => Plain(Star(p + new Vector2(0f, 0.06f), 0.93f));
                case UIIcon.Heart: return Heart;
                default: return Check;
            }
        }

        // ---- 그림 (p는 -1~1, 위가 +). d는 가장자리까지 거리: 안쪽이 음수 ----
        private static Color Batter(Vector2 p)
        {
            // 물방울 모양 반죽
            float d = Mathf.Min(Ellipse(p, 0f, -0.24f, 0.6f, 0.58f), Drop(p));
            Color c = p.x < -0.12f - p.y * 0.1f ? new Color(1f, 0.95f, 0.78f) : new Color(1f, 0.88f, 0.6f);
            if (Ellipse(p, -0.24f, -0.12f, 0.1f, 0.2f, -15f) < 0f) c = Color.white;
            return Sticker(d, c);
        }

        private static float Drop(Vector2 p)
        {
            const float tip = 0.76f;
            if (p.y > tip) return Vector2.Distance(p, new Vector2(0f, tip));
            float width = 0.56f * Mathf.Pow(1f - Mathf.InverseLerp(-0.05f, tip, p.y), 1.15f);
            return Mathf.Max((Mathf.Abs(p.x) - width) * 0.8f, -0.05f - p.y);
        }

        private static Color RedBean(Vector2 p)
        {
            // 팥 세 알 (뒤에 하나, 앞에 둘). 앞의 것이 뒤의 것을 가림
            float a = Ellipse(p, 0.02f, 0.34f, 0.44f, 0.36f, -8f);
            float b = Ellipse(p, -0.36f, -0.26f, 0.44f, 0.36f, 28f);
            float c = Ellipse(p, 0.38f, -0.32f, 0.44f, 0.36f, -24f);
            float union = Mathf.Min(a, Mathf.Min(b, c));
            if (union > 0f) return Sticker(union, Dark);
            if (c < 0f) return Bean(p, c, 0.38f, -0.32f, -24f);
            if (b < 0f) return Bean(p, b, -0.36f, -0.26f, 28f);
            return Bean(p, a, 0.02f, 0.34f, -8f);
        }

        private static Color Bean(Vector2 p, float d, float x, float y, float turn)
        {
            if (d > -Line) return Dark;
            if (Ellipse(p, x - 0.1f, y + 0.12f, 0.17f, 0.07f, turn) < 0f) return new Color(0.98f, 0.72f, 0.64f);
            return p.y < y - 0.1f ? new Color(0.58f, 0.13f, 0.12f) : new Color(0.75f, 0.2f, 0.16f);
        }

        private static Color Custard(Vector2 p)
        {
            // 가판대에 있는 것처럼 파란 줄무늬 흰 그릇에 수북이 담긴 노란 크림
            float mound = Mathf.Min(Ellipse(p, -0.24f, 0.2f, 0.48f, 0.36f), Mathf.Min(Ellipse(p, 0.3f, 0.16f, 0.42f, 0.32f), Ellipse(p, 0.04f, 0.4f, 0.32f, 0.3f)));
            mound = Mathf.Max(mound, -0.02f - p.y);
            float drip = Mathf.Min(Segment(p, -0.4f, 0.04f, -0.4f, -0.16f), Segment(p, 0.12f, 0.04f, 0.12f, -0.26f)) - 0.13f; // 넘쳐서 흐르는 크림
            float bowl = Mathf.Max(Ellipse(p, 0f, 0.08f, 0.86f, 0.86f), p.y - 0.08f);
            float d = Mathf.Min(mound, bowl);
            if (d > -Line) return Sticker(d, Dark);
            if (drip < 0f || p.y > 0.08f)
            {
                if (Ellipse(p, -0.3f, 0.34f, 0.16f, 0.07f, 24f) < 0f || Ellipse(p, 0.02f, 0.54f, 0.1f, 0.05f, 16f) < 0f) return Cream;
                return p.y > 0.14f ? new Color(1f, 0.87f, 0.38f) : new Color(0.97f, 0.74f, 0.24f);
            }
            if (drip < 0.07f || p.y > 0.01f) return Dark;
            float ring = p.y + 0.2f * (1f - p.x * p.x); // 그릇을 따라 휜 줄
            if (ring < -0.28f && ring > -0.4f) return new Color(0.26f, 0.42f, 0.7f);
            return p.x > 0.4f ? new Color(0.86f, 0.84f, 0.82f) : new Color(0.98f, 0.97f, 0.95f);
        }

        private static Color SweetPotato(Vector2 p)
        {
            // 비스듬히 놓인 고구마, 오른쪽 위는 잘라서 노란 속이 보임
            Vector2 q = Turn(p, 36f);
            float body = Ellipse(q, -0.08f, 0f, 0.84f, 0.46f);
            float cut = Ellipse(q, 0.5f, 0f, 0.2f, 0.36f);
            float d = Mathf.Min(Mathf.Max(body, q.x - 0.5f), cut);
            if (d > -Line) return Sticker(d, Dark);
            if (cut < 0f) return cut > -0.06f ? Dark : Ellipse(q, 0.5f, 0f, 0.1f, 0.2f) < 0f ? new Color(1f, 0.92f, 0.6f) : new Color(1f, 0.8f, 0.36f);
            bool mark = Mathf.Abs(q.x + 0.42f) < 0.035f && q.y > 0.02f && q.y < 0.22f || Mathf.Abs(q.x + 0.1f) < 0.035f && q.y > -0.24f && q.y < -0.06f;
            if (mark) return new Color(0.4f, 0.14f, 0.36f);
            return q.y < -0.12f ? new Color(0.55f, 0.22f, 0.5f) : new Color(0.7f, 0.33f, 0.62f);
        }

        private static Color Coin(Vector2 p)
        {
            float d = p.magnitude - 0.86f;
            if (d > -Line) return Sticker(d, Dark);
            var ink = new Color(0.68f, 0.38f, 0.06f);
            if (d > -0.2f) return p.y > -0.1f ? new Color(1f, 0.84f, 0.32f) : new Color(0.95f, 0.68f, 0.18f);
            // ₩
            float w = Mathf.Min(Mathf.Min(Segment(p, -0.4f, 0.3f, -0.2f, -0.32f), Segment(p, -0.2f, -0.32f, 0f, 0.2f)),
                Mathf.Min(Segment(p, 0f, 0.2f, 0.2f, -0.32f), Segment(p, 0.2f, -0.32f, 0.4f, 0.3f)));
            float bar = Segment(p, -0.44f, 0.02f, 0.44f, 0.02f);
            if (w < 0.075f || bar < 0.055f) return ink;
            return new Color(1f, 0.77f, 0.24f);
        }

        private static Color Check(Vector2 p)
        {
            float d = Mathf.Min(Segment(p, -0.56f, -0.02f, -0.14f, -0.44f), Segment(p, -0.14f, -0.44f, 0.6f, 0.46f)) - 0.2f;
            return d < 0f ? new Color(0.3f, 0.7f, 0.3f) : d < 0.14f ? Cream : Color.clear;
        }

        // ---- 도구 ----
        /// <summary>안쪽은 fill, 가장자리는 외곽선, 그 바깥은 크림색 테두리</summary>
        private static Color Sticker(float d, Color fill) => d > Rim ? Color.clear : d > 0f ? Cream : d > -Line ? Dark : fill;

        /// <summary>색을 입힐 흰 그림: 가장자리만 조금 진하게</summary>
        private static Color Plain(float d) => d > 0f ? Color.clear : d > -0.09f ? new Color(0.72f, 0.72f, 0.72f) : Color.white;

        private static Vector2 Turn(Vector2 p, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(p.x * c + p.y * s, p.y * c - p.x * s);
        }

        private static float Ellipse(Vector2 p, float x, float y, float rx, float ry, float turn = 0f)
        {
            Vector2 q = Turn(new Vector2(p.x - x, p.y - y), turn);
            float k = Mathf.Sqrt(q.x * q.x / (rx * rx) + q.y * q.y / (ry * ry));
            if (k < 0.001f) return -Mathf.Min(rx, ry);
            return q.magnitude * (1f - 1f / k); // 가운데에서 가장자리까지 난 선을 따라 잰 거리
        }

        private static float Segment(Vector2 p, float ax, float ay, float bx, float by)
        {
            var a = new Vector2(ax, ay);
            Vector2 ab = new Vector2(bx, by) - a;
            return Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude));
        }

        private static float Star(Vector2 p, float size)
        {
            // 다섯 갈래를 한 갈래로 접어서 변까지의 거리를 잼
            const float inner = 0.52f;
            float step = Mathf.PI * 2f / 5f;
            float angle = Mathf.Atan2(p.x, p.y);
            angle = Mathf.Abs(Mathf.Repeat(angle + step * 0.5f, step) - step * 0.5f);
            Vector2 q = p.magnitude * new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            var tip = new Vector2(0f, size);
            Vector2 dent = size * inner * new Vector2(Mathf.Sin(step * 0.5f), Mathf.Cos(step * 0.5f));
            Vector2 edge = dent - tip;
            Vector2 normal = new Vector2(-edge.y, edge.x).normalized; // 바깥쪽
            return Vector2.Dot(q - tip, normal);
        }

        private static Color Heart(Vector2 p)
        {
            p.y += 0.02f;
            return !InHeart(p) ? Color.clear : InHeart(p * 1.16f) ? Color.white : new Color(0.72f, 0.72f, 0.72f);
        }

        private static bool InHeart(Vector2 p)
        {
            float x = p.x * 1.2f, y = p.y * 1.3f + 0.06f, k = x * x + y * y - 1f;
            return k * k * k < x * x * y * y * y;
        }
    }
}
