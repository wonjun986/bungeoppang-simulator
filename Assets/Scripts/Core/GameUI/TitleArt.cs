using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 타이틀 화면 그림을 코드로 그림 (이미지 파일 없이): 붕어빵, 동그라미, 부드러운 동그라미(눈송이·김), 화면 가장자리 어둡게.
    /// 처음 한 번만 만들고 다시 씀
    /// </summary>
    public static class TitleArt
    {
        private static Sprite fish, circle, softCircle, vignette, edgeGlow;

        // ---- 붕어빵 (머리 왼쪽, 꼬리 오른쪽) ----
        private const int FishW = 200, FishH = 136;
        private static readonly Color FishOutline = new Color(0.42f, 0.2f, 0.07f);
        private static readonly Color FishLine = new Color(0.58f, 0.3f, 0.1f);

        public static Sprite Fish()
        {
            if (fish != null) return fish;

            // 1) 모양 (3×3 샘플로 가장자리 부드럽게)
            var mask = new float[FishW * FishH];
            for (int y = 0; y < FishH; y++)
            for (int x = 0; x < FishW; x++)
            {
                int hit = 0;
                for (int sy = 0; sy < 3; sy++)
                for (int sx = 0; sx < 3; sx++)
                    if (InFish(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f)) hit++;
                mask[y * FishW + x] = hit / 9f;
            }

            // 2) 가장자리까지 거리 → 외곽선, 안쪽은 색·무늬
            var offsets = new List<Vector2Int>();
            for (int dy = -6; dy <= 6; dy++)
            for (int dx = -6; dx <= 6; dx++)
                if (dx * dx + dy * dy <= 36) offsets.Add(new Vector2Int(dx, dy));
            offsets.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));

            var pixels = new Color[FishW * FishH];
            for (int y = 0; y < FishH; y++)
            for (int x = 0; x < FishW; x++)
            {
                int i = y * FishW + x;
                if (mask[i] <= 0f)
                {
                    pixels[i] = new Color(FishOutline.r, FishOutline.g, FishOutline.b, 0f);
                    continue;
                }
                float edge = 7f;
                foreach (Vector2Int o in offsets)
                {
                    int nx = x + o.x, ny = y + o.y;
                    if (nx < 0 || ny < 0 || nx >= FishW || ny >= FishH || mask[ny * FishW + nx] < 0.5f)
                    {
                        edge = o.magnitude;
                        break;
                    }
                }
                float px = x + 0.5f, py = y + 0.5f;
                Color c = Color.Lerp(FishOutline, BodyColor(px, py), Mathf.Clamp01(edge - 3.5f));
                if (edge >= 4.5f) c = Details(c, px, py);
                c.a = mask[i];
                pixels[i] = c;
            }

            var tex = new Texture2D(FishW, FishH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(pixels);
            tex.Apply();
            fish = Sprite.Create(tex, new Rect(0, 0, FishW, FishH), new Vector2(0.5f, 0.5f), 100f);
            fish.name = "TitleFish";
            return fish;
        }

        private static readonly Dictionary<Color, Sprite> tinted = new Dictionary<Color, Sprite>();

        /// <summary>몸 색을 바꾼 붕어빵 (도감: 탄 것, 황금 등). 밝고 어두운 무늬는 그대로</summary>
        public static Sprite Fish(Color body)
        {
            if (tinted.TryGetValue(body, out Sprite made) && made != null) return made;
            Sprite src = Fish();
            Color[] pixels = src.texture.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                float k = pixels[i].grayscale / 0.68f; // 0.68 = 원래 몸 가운데 밝기
                pixels[i] = new Color(Mathf.Min(1f, body.r * k), Mathf.Min(1f, body.g * k), Mathf.Min(1f, body.b * k), pixels[i].a);
            }
            var tex = new Texture2D(FishW, FishH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(pixels);
            tex.Apply();
            made = Sprite.Create(tex, new Rect(0, 0, FishW, FishH), new Vector2(0.5f, 0.5f), 100f);
            tinted[body] = made;
            return made;
        }

        private static bool InFish(float x, float y)
        {
            // 몸통 (통통한 타원)
            float ex = (x - 84f) / 70f, ey = (y - 66f) / 50f;
            if (ex * ex + ey * ey <= 1f) return true;
            // 등지느러미
            float fx = (x - 100f) / 24f, fy = (y - 110f) / 13f;
            if (fx * fx + fy * fy <= 1f) return true;
            // 꼬리: 부채꼴 + 가운데 오목하게
            if (x >= 138f && x <= 194f && Mathf.Abs(y - 66f) <= 12f + (x - 138f) * 0.9f)
            {
                float nx = x - 212f, ny = y - 66f;
                return nx * nx + ny * ny > 30f * 30f;
            }
            return false;
        }

        private static Color BodyColor(float x, float y)
        {
            // 아래는 진하게 구운 색, 위는 밝은 황금색
            Color c = Color.Lerp(new Color(0.86f, 0.5f, 0.18f), new Color(1f, 0.8f, 0.42f), Mathf.InverseLerp(24f, 118f, y));
            // 반짝이는 부분
            float hx = (x - 70f) / 34f, hy = (y - 94f) / 11f;
            float h = 1f - (hx * hx + hy * hy);
            if (h > 0f) c = Color.Lerp(c, new Color(1f, 0.93f, 0.7f), Mathf.Clamp01(h * 2f) * 0.6f);
            return c;
        }

        private static Color Details(Color c, float x, float y)
        {
            // 눈
            float de = Dist(x, y, 40f, 80f);
            if (de < 9f)
            {
                c = Color.Lerp(c, new Color(0.16f, 0.08f, 0.03f), Mathf.Clamp01(9f - de));
                float dh = Dist(x, y, 37f, 83f);
                if (dh < 3.4f) c = Color.Lerp(c, Color.white, Mathf.Clamp01(3.4f - dh));
                return c;
            }
            // 아가미 선
            float dg = Mathf.Abs(Dist(x, y, 20f, 66f) - 42f);
            if (x > 50f && Mathf.Abs(y - 66f) < 34f && dg < 2.2f) c = Color.Lerp(c, FishLine, Mathf.Clamp01(2.2f - dg));
            // 비늘 (∪ 모양 세 줄)
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                float cx = 78f + col * 20f + (row % 2) * 10f, cy = 50f + row * 16f;
                float ds = Mathf.Abs(Dist(x, y, cx, cy) - 9f);
                if (y < cy && ds < 1.8f) c = Color.Lerp(c, FishLine, Mathf.Clamp01(1.8f - ds) * 0.85f);
            }
            // 꼬리 줄무늬
            if (x > 152f)
            {
                float d1 = Mathf.Abs((y - 66f) - (x - 152f) * 0.6f);
                float d2 = Mathf.Abs((y - 66f) + (x - 152f) * 0.6f);
                float d = Mathf.Min(d1, d2);
                if (d < 1.6f) c = Color.Lerp(c, FishLine, Mathf.Clamp01(1.6f - d) * 0.85f);
            }
            return c;
        }

        private static float Dist(float x, float y, float cx, float cy) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

        // ---- 동그라미 ----
        /// <summary>가장자리가 또렷한 흰 동그라미 (천막 끝 둥근 부분, 번호 배지)</summary>
        public static Sprite Circle()
        {
            if (circle != null) return circle;
            circle = MakeRound("TitleCircle", 64, d => Mathf.Clamp01(32f - d + 0.5f));
            return circle;
        }

        /// <summary>가운데만 진한 흰 동그라미 (눈송이·김)</summary>
        public static Sprite SoftCircle()
        {
            if (softCircle != null) return softCircle;
            softCircle = MakeRound("TitleSoftCircle", 64, d => Mathf.Pow(Mathf.Clamp01(1f - d / 32f), 1.6f));
            return softCircle;
        }

        private static Sprite MakeRound(string name, int size, System.Func<float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Dist(x + 0.5f, y + 0.5f, half, half);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(d)));
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = name;
            return sp;
        }

        // ---- 화면 가장자리 빛 (피버 타임) ----
        /// <summary>흰색, 가장자리만 진하고 안쪽은 투명함 (색을 입혀서 화면 전체에 늘려 씀)</summary>
        public static Sprite EdgeGlow()
        {
            if (edgeGlow != null) return edgeGlow;
            const int w = 160, h = 90;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Min(x + 0.5f, w - x - 0.5f), dy = Mathf.Min(y + 0.5f, h - y - 0.5f);
                float a = Mathf.Max(1f - dx / 16f, 1f - dy / 12f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a > 0f ? a * a : 0f));
            }
            tex.Apply();
            edgeGlow = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            edgeGlow.name = "EdgeGlow";
            return edgeGlow;
        }

        // ---- 화면 가장자리 어둡게 ----
        /// <summary>검은색, 가운데는 투명하고 가장자리로 갈수록 진함 (화면 전체에 늘려서 씀)</summary>
        public static Sprite Vignette()
        {
            if (vignette != null) return vignette;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = ((y + 0.5f) / size * 2f - 1f) * 0.9f;
                float d = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.3f, d)) * 0.85f;
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
            tex.Apply();
            vignette = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            vignette.name = "TitleVignette";
            return vignette;
        }
    }
}
