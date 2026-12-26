using System.Collections.Generic;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>가판대 위 물건 메시: 재료 그릇과 내용물, 도구, 돈통, 동전과 지폐, 거스름돈 접시, 나무판. 색과 자리는 TabletopBuilder</summary>
    internal static class LowPolyTabletop
    {
        // ---- 재료 그릇 (바닥 y 0, 높이 0.32, 반지름 0.278) ----
        private const int BowlSides = 20;
        private const float FillY = 0.258f, FillRadius = 0.2385f; // 내용물 가장자리

        /// <summary>두께가 있는 도자기 그릇: 굽, 배가 부른 옆면, 말린 테두리, 안쪽 면</summary>
        public static Mesh Bowl => L.Save("Bowl", m => m.Lathe(new[]
        {
            new Vector2(0f, 0.014f), new Vector2(0.112f, 0.014f), new Vector2(0.12f, 0f), new Vector2(0.144f, 0f), new Vector2(0.15f, 0.02f),
            new Vector2(0.19f, 0.045f), new Vector2(0.226f, 0.098f), new Vector2(0.246f, 0.165f), new Vector2(0.256f, 0.235f), new Vector2(0.264f, 0.282f),
            new Vector2(0.277f, 0.294f), new Vector2(0.278f, 0.308f), new Vector2(0.268f, 0.319f), new Vector2(0.254f, 0.318f), new Vector2(0.245f, 0.304f),
            new Vector2(0.239f, 0.255f), new Vector2(0.228f, 0.2f),
        }, BowlSides));

        /// <summary>그릇에 두른 띠: 굵은 줄 + 가는 줄 (재료마다 색이 다름)</summary>
        public static Mesh BowlBand => L.Save("BowlBand", m =>
        {
            Vector2 On(float y) => new Vector2(Mathf.Lerp(0.246f, 0.256f, (y - 0.165f) / 0.07f) + 0.0015f, y);
            m.Lathe(new[] { On(0.17f), On(0.208f) }, BowlSides);
            m.Lathe(new[] { On(0.22f), On(0.23f) }, BowlSides);
        });

        // 같은 자리에는 늘 같은 값이 나오는 무작위 (-1 ~ 1)
        private static float Noise(float t, float angle, int seed)
        {
            float v = Mathf.Sin(Mathf.Round(t * 50f) * 12.99f + Mathf.Round(angle * 50f) * 78.23f + seed * 37.7f) * 43758.55f;
            return (v - Mathf.Floor(v)) * 2f - 1f;
        }

        /// <summary>묽은 반죽: 국자 둘레로 퍼지는 잔물결</summary>
        public static Mesh BatterFill => L.Save("BatterFill", m => m.Disc(new Vector3(0f, FillY, 0f), FillRadius, 8, BowlSides, (t, a) =>
        {
            float x = Mathf.Cos(a) * t - 0.1f, z = Mathf.Sin(a) * t, d = Mathf.Sqrt(x * x + z * z);
            return Mathf.Cos(d * 16f) * 0.007f * (1f - t * 0.7f);
        }));

        /// <summary>팥소·고구마: 울퉁불퉁 소복하게 담음</summary>
        public static Mesh PasteFill => L.Save("PasteFill", m => m.Disc(new Vector3(0f, FillY, 0f), FillRadius, 6, 16, (t, a) =>
            0.055f * (1f - t * t) + (t < 0.99f ? Noise(t, a, 3) * 0.009f : 0f)));

        /// <summary>슈크림: 짤주머니로 빙글빙글 짠 모양</summary>
        public static Mesh CustardFill => L.Save("CustardFill", m => m.Disc(new Vector3(0f, FillY, 0f), FillRadius, 14, 24, (t, a) =>
        {
            float swirl = Mathf.Sin(t * Mathf.PI * 2f * 3f - a) * 0.013f * Mathf.Clamp01((1f - t) * 5f) * Mathf.Clamp01(t * 6f);
            return 0.05f * (1f - t * t) + swirl + Mathf.Max(0f, 0.12f - t) * 0.28f;
        }));

        private static float PasteTop(float r) => FillY + 0.055f * (1f - (r / FillRadius) * (r / FillRadius));

        /// <summary>팥알: 팥소 위에 반쯤 묻힘</summary>
        public static Mesh Beans => L.Save("BeanTopping", m =>
        {
            var rnd = new System.Random(7);
            var bean = new LowPolyMesh().Sphere(Vector3.zero, new Vector3(0.026f, 0.017f, 0.018f), 8, 5);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.4f, r = Mathf.Sqrt((i + 0.6f) / 26f) * 0.2f; // 해바라기씨처럼 고르게
                m.Append(bean, new Vector3(Mathf.Cos(a) * r, PasteTop(r) + 0.006f, Mathf.Sin(a) * r),
                    new Vector3((float)rnd.NextDouble() * 40f - 20f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 40f - 20f), Vector3.one * (0.85f + (float)rnd.NextDouble() * 0.35f));
            }
        });

        /// <summary>깍둑 썬 고구마</summary>
        public static Mesh PotatoCubes => L.Save("PotatoCubes", m =>
        {
            var rnd = new System.Random(5);
            var cube = new LowPolyMesh();
            O.Prism(cube, O.Rect(0.05f, 0.05f, 0.008f), -0.025f, 0.025f, 0.007f);
            for (int i = 0; i < 15; i++)
            {
                float a = i * 2.4f + 0.6f, r = Mathf.Sqrt((i + 0.4f) / 15f) * 0.185f;
                m.Append(cube, new Vector3(Mathf.Cos(a) * r, PasteTop(r) + 0.008f, Mathf.Sin(a) * r),
                    new Vector3((float)rnd.NextDouble() * 50f - 25f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 50f - 25f), Vector3.one * (0.75f + (float)rnd.NextDouble() * 0.4f));
            }
        });

        /// <summary>그릇 테두리를 타고 흘러내린 반죽</summary>
        public static Mesh BatterDrip => L.Save("BatterDrip", m =>
        {
            foreach ((float deg, float length, float size) in new[] { (-118f, 0.13f, 1f), (-104f, 0.07f, 0.7f), (150f, 0.1f, 0.85f) })
            {
                var d = new LowPolyMesh();
                d.Sphere(new Vector3(0.262f, 0.316f, 0f), new Vector3(0.026f, 0.012f, 0.03f * size), 8, 5);
                // 그릇 옆면을 따라 흐른 줄기와 끝에 맺힌 방울
                Vector3 top = new Vector3(0.276f, 0.312f, 0f), low = new Vector3(0.259f, 0.306f - length, 0f);
                d.Append(new LowPolyMesh().Sphere(Vector3.zero, new Vector3(0.011f, length * 0.5f + 0.02f, 0.015f * size), 8, 8), (top + low) * 0.5f, new Vector3(0f, 0f, -7f), Vector3.one);
                d.Sphere(low, new Vector3(0.014f, 0.022f, 0.02f * size), 8, 6);
                m.Append(d, Vector3.zero, new Vector3(0f, -deg, 0f), Vector3.one);
            }
        });

        /// <summary>틀에 넣은 속: 숟가락으로 떠 놓은 덩어리 (바닥 y 0, 붕어빵 몸통을 따라 길쭉함)</summary>
        public static Mesh FillingBlob => L.Save("FillingBlob", m =>
        {
            m.Append(new LowPolyMesh().Disc(Vector3.zero, 1f, 5, 14, (t, a) => t > 0.99f ? -0.02f : 0.052f * Mathf.Pow(1f - t * t, 0.6f) + Noise(t, a, 9) * 0.007f),
                Vector3.zero, Vector3.zero, new Vector3(0.125f, 1f, 0.165f));
            foreach ((float x, float z, float size) in new[] { (0.04f, 0.07f, 1f), (-0.055f, 0.02f, 1.1f), (0.05f, -0.045f, 0.95f), (-0.02f, -0.095f, 0.9f), (-0.015f, 0.115f, 0.85f) })
                m.Sphere(new Vector3(x, 0.037f, z), new Vector3(0.027f, 0.02f, 0.024f) * size, 8, 5);
        });

        // ---- 그릇에 꽂힌 도구 (꽂힌 곳이 0, 손잡이는 +X 위로) ----
        private static readonly Vector3 ToolBend = new Vector3(0.1f, 0.085f, 0f), ToolGripStart = new Vector3(0.17f, 0.15f, 0f), ToolGripEnd = new Vector3(0.32f, 0.29f, 0f);

        /// <summary>국자: 반쯤 잠긴 컵 + 휜 대</summary>
        public static Mesh Ladle => L.Save("StationLadle", m =>
        {
            m.Lathe(new[]
            {
                new Vector2(0f, -0.045f), new Vector2(0.04f, -0.037f), new Vector2(0.066f, -0.012f), new Vector2(0.074f, 0.022f), new Vector2(0.067f, 0.024f), new Vector2(0.058f, -0.006f), new Vector2(0f, -0.012f),
            }, 14);
            m.Bar(new Vector3(0.068f, 0.014f, 0f), ToolBend, 0.026f, 0.012f);
            m.Bar(ToolBend, Vector3.Lerp(ToolGripStart, ToolGripEnd, 0.2f), 0.022f, 0.014f);
        });

        /// <summary>국자에 담긴 반죽</summary>
        public static Mesh LadleFill => L.Save("StationLadleFill", m => m.Lathe(new[] { new Vector2(0.063f, 0.01f), new Vector2(0f, 0.013f) }, 14));

        /// <summary>납작한 숟가락 (팥·슈크림·고구마를 뜸)</summary>
        public static Mesh Scoop => L.Save("StationScoop", m =>
        {
            var blade = new LowPolyMesh();
            blade.Slab(new[]
            {
                new Vector2(0.05f, 0.018f), new Vector2(0.02f, 0.05f), new Vector2(-0.04f, 0.052f), new Vector2(-0.075f, 0.03f),
                new Vector2(-0.075f, -0.03f), new Vector2(-0.04f, -0.052f), new Vector2(0.02f, -0.05f), new Vector2(0.05f, -0.018f),
            }, new Vector2(-0.015f, 0f), 0f, 0.009f, 0.8f);
            m.Append(blade, new Vector3(0.045f, 0.02f, 0f), new Vector3(0f, 0f, 40f), Vector3.one);
            m.Bar(new Vector3(0.07f, 0.045f, 0f), Vector3.Lerp(ToolGripStart, ToolGripEnd, 0.2f), 0.024f, 0.014f);
        });

        /// <summary>도구의 나무 손잡이</summary>
        public static Mesh ToolGrip => L.Save("StationToolGrip", m =>
        {
            float length = (ToolGripEnd - ToolGripStart).magnitude;
            var grip = new LowPolyMesh().Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.013f, 0f), new Vector2(0.018f, 0.02f), new Vector2(0.016f, 0.06f), new Vector2(0.021f, length * 0.65f), new Vector2(0.019f, length * 0.92f), new Vector2(0.01f, length), new Vector2(0f, length),
            }, 8);
            m.Append(grip, Matrix4x4.TRS(ToolGripStart, Quaternion.FromToRotation(Vector3.up, ToolGripEnd - ToolGripStart), Vector3.one));
        });

        // ---- 돈통 (0.6 × 0.3 × 0.6, 바닥 y 0) ----
        public static Mesh CashBoxBody => L.Save("CashBoxBody", m =>
        {
            List<Vector2> low = O.Rect(0.56f, 0.56f, 0.05f), high = O.Rect(0.58f, 0.58f, 0.05f);
            O.Wall(m, low, 0.02f, high, 0.215f);
            // 앞면과 옆면의 눌린 테
            foreach (float y in new[] { 0.062f, 0.182f })
            {
                List<Vector2> at = O.Rect(0.57f, 0.57f, 0.05f), bead = O.Offset(at, 0.013f);
                O.Wall(m, at, y - 0.013f, bead, y);
                O.Wall(m, bead, y, at, y + 0.013f);
            }
        });

        public static Mesh CashBoxLid => L.Save("CashBoxLid", m =>
        {
            List<Vector2> outline = O.Rect(0.62f, 0.62f, 0.06f), shoulder = O.Offset(outline, -0.022f), top = O.Offset(outline, -0.075f);
            O.Wall(m, O.Offset(outline, -0.02f), 0.21f, outline, 0.21f);
            O.Wall(m, outline, 0.21f, outline, 0.25f);
            O.Wall(m, outline, 0.25f, shoulder, 0.276f);
            O.Wall(m, shoulder, 0.276f, top, 0.284f);
            O.Wall(m, top, 0.284f, O.Offset(top, -0.01f), 0.293f);
            O.Fill(m, O.Offset(top, -0.01f), 0.293f);
        });

        /// <summary>쇠붙이: 바닥 테, 발, 뒤 경첩, 앞 걸쇠, 동전 구멍 테두리, 뚜껑 모서리</summary>
        public static Mesh CashBoxTrim => L.Save("CashBoxTrim", m =>
        {
            List<Vector2> foot = O.Rect(0.6f, 0.6f, 0.06f);
            O.Wall(m, foot, 0.008f, foot, 0.024f);
            O.Wall(m, foot, 0.024f, O.Offset(foot, -0.025f), 0.03f);
            foreach (float x in new[] { -0.23f, 0.23f })
            foreach (float z in new[] { -0.23f, 0.23f }) m.Cylinder(new Vector3(x, 0.006f, z), 0.035f, 0.012f, 8);
            foreach (float x in new[] { -0.16f, 0.16f })
                m.Append(new LowPolyMesh().Cylinder(Vector3.zero, 0.02f, 0.13f, 8), new Vector3(x, 0.216f, 0.312f), new Vector3(0f, 0f, 90f), Vector3.one);
            // 걸쇠
            m.Box(new Vector3(0f, 0.232f, -0.315f), new Vector3(0.11f, 0.034f, 0.016f));
            m.Box(new Vector3(0f, 0.176f, -0.302f), new Vector3(0.09f, 0.085f, 0.02f));
            // 동전 구멍 테두리
            List<Vector2> slot = O.Rect(0.32f, 0.09f, 0.02f), hole = O.Rect(0.27f, 0.045f, 0.01f);
            O.Wall(m, slot, 0.29f, O.Offset(slot, -0.004f), 0.303f);
            O.Wall(m, O.Offset(slot, -0.004f), 0.303f, hole, 0.303f);
            // 뚜껑 모서리 보호대
            foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
            {
                Vector3 a = new Vector3(x * 0.313f, 0.23f, z * 0.235f), b = new Vector3(x * 0.235f, 0.23f, z * 0.313f);
                m.Bar(a, b, 0.012f, 0.044f);
            }
        });

        /// <summary>열쇠 구멍과 동전 구멍 (검은색)</summary>
        public static Mesh CashBoxHoles => L.Save("CashBoxHoles", m =>
        {
            O.Fill(m, O.Rect(0.275f, 0.05f, 0.01f), 0.2975f);
            var key = new LowPolyMesh();
            key.Lathe(new[] { new Vector2(0.012f, 0f), new Vector2(0.012f, 0.004f), new Vector2(0f, 0.004f) }, 8);
            m.Append(key, new Vector3(0f, 0.188f, -0.311f), new Vector3(-90f, 0f, 0f), Vector3.one);
            m.Box(new Vector3(0f, 0.17f, -0.312f), new Vector3(0.009f, 0.028f, 0.004f));
        });

        /// <summary>앞면과 뚜껑에 붙인 금색 동전 장식</summary>
        public static Mesh CashBoxEmblem => L.Save("CashBoxEmblem", m =>
        {
            var coin = new LowPolyMesh();
            CoinShape(coin, 16);
            m.Append(coin, new Vector3(0f, 0.288f, -0.155f), Vector3.zero, Vector3.one * 0.36f);
            m.Append(coin, new Vector3(-0.17f, 0.121f, -0.277f), new Vector3(-90f, 0f, 0f), Vector3.one * 0.3f);
            m.Append(coin, new Vector3(0.17f, 0.121f, -0.277f), new Vector3(-90f, 0f, 0f), Vector3.one * 0.3f);
        });

        // ---- 동전·지폐 ----
        public const float CoinHeight = 0.05f;

        // 반지름 0.18 · 높이 0.05, 바닥 y 0: 테두리가 솟고 가운데에 ₩
        private static void CoinShape(LowPolyMesh m, int sides)
        {
            m.Lathe(new[]
            {
                new Vector2(0.17f, 0f), new Vector2(0.18f, 0.008f), new Vector2(0.18f, 0.042f), new Vector2(0.172f, CoinHeight),
                new Vector2(0.15f, CoinHeight), new Vector2(0.143f, 0.041f), new Vector2(0f, 0.041f),
            }, sides);
            void Line(params Vector2[] points)
            {
                var path = new List<Vector3>();
                foreach (Vector2 p in points) path.Add(new Vector3(p.x, 0.041f, p.y));
                m.Ridge(path, 0.024f, 0.007f, Vector3.up, 1f);
            }
            Line(new Vector2(-0.092f, 0.066f), new Vector2(-0.05f, -0.07f), new Vector2(0f, 0.05f), new Vector2(0.05f, -0.07f), new Vector2(0.092f, 0.066f));
            Line(new Vector2(-0.112f, 0.012f), new Vector2(0.112f, 0.012f));
        }

        public static Mesh Coin => L.Save("Coin", m => CoinShape(m, 18));

        public const float BillWidth = 0.38f, BillDepth = 0.19f;

        // 지폐가 살짝 휜 모양: 양 끝이 들림
        private static float BillCurve(float x) => 0.004f + 0.022f * Mathf.Pow(Mathf.Abs(x) / (BillWidth * 0.5f), 2.4f) * (x > 0f ? 1f : 0.55f);

        /// <summary>지폐 한 장 (0.38 × 0.19)</summary>
        public static Mesh BillPaper => L.Save("BillPaper", m => BillSheet(m, true));

        /// <summary>겹쳐 놓는 지폐 (휘지 않음, 두께 0.02)</summary>
        public static Mesh BillFlat => L.Save("BillFlat", m => BillSheet(m, false));

        private static void BillSheet(LowPolyMesh m, bool curved)
        {
            const int n = 8;
            float z = BillDepth * 0.5f, thick = curved ? 0.007f : 0.018f;
            float Y(int i) => curved ? BillCurve(X(i)) : 0f;
            float X(int i) => (i / (float)n - 0.5f) * BillWidth;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = new Vector3(X(i), Y(i), -z), b = new Vector3(X(i + 1), Y(i + 1), -z), c = new Vector3(X(i + 1), Y(i + 1), z), d = new Vector3(X(i), Y(i), z), up = Vector3.up * thick;
                m.Quad(a + up, b + up, c + up, d + up, Vector3.up);
                m.Quad(a, b, c, d, Vector3.down);
                m.Quad(a, b, b + up, a + up, Vector3.back);
                m.Quad(d, c, c + up, d + up, Vector3.forward);
                if (i == 0) m.Quad(a, d, d + up, a + up, Vector3.left);
                if (i == n - 1) m.Quad(b, c, c + up, b + up, Vector3.right);
            }
        }

        /// <summary>지폐 무늬: 테두리, 인물 자리, 금액 줄</summary>
        public static Mesh BillPrint(bool curved) => L.Save(curved ? "BillPrint" : "BillPrintFlat", m =>
        {
            float top = curved ? 0.007f : 0.018f;
            Vector3 On(float x, float z) => new Vector3(x, (curved ? BillCurve(x) : 0f) + top + 0.0015f, z);
            void Patch(float x0, float x1, float z0, float z1)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 0.0475f));
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(x0, x1, i / (float)n), b = Mathf.Lerp(x0, x1, (i + 1f) / n);
                    m.Quad(On(a, z0), On(b, z0), On(b, z1), On(a, z1), Vector3.up);
                }
            }
            const float w = BillWidth * 0.5f - 0.014f, d = BillDepth * 0.5f - 0.014f, line = 0.007f;
            Patch(-w, w, d - line, d); Patch(-w, w, -d, -d + line);
            Patch(-w, -w + line, -d, d); Patch(w - line, w, -d, d);
            // 인물 자리 (동그라미)
            for (int i = 0; i < 12; i++)
            {
                float a0 = Mathf.PI * 2f * i / 12f, a1 = Mathf.PI * 2f * (i + 1) / 12f;
                m.Tri(On(0.082f, 0f), On(0.082f + Mathf.Cos(a0) * 0.052f, Mathf.Sin(a0) * 0.056f), On(0.082f + Mathf.Cos(a1) * 0.052f, Mathf.Sin(a1) * 0.056f), Vector3.up);
            }
            Patch(-0.145f, -0.02f, 0.022f, 0.044f);
            Patch(-0.145f, -0.05f, -0.008f, 0.002f);
            Patch(-0.145f, -0.065f, -0.03f, -0.02f);
        });

        /// <summary>거스름돈 접시: 턱이 있는 나무 쟁반, 칸막이 두 개 (0.98 × 0.4)</summary>
        public static Mesh ChangeTray => L.Save("ChangeTray", m =>
        {
            List<Vector2> outline = O.Rect(0.98f, 0.4f, 0.035f), lip = O.Offset(outline, -0.022f);
            O.Wall(m, outline, 0f, outline, 0.046f);
            O.Wall(m, outline, 0.046f, O.Offset(outline, -0.006f), 0.052f);
            O.Wall(m, O.Offset(outline, -0.006f), 0.052f, lip, 0.052f);
            O.Wall(m, lip, 0.052f, O.Offset(outline, -0.028f), 0.018f, inward: true);
            foreach (float x in new[] { -0.155f, 0.175f }) m.TaperBox(new Vector3(x, 0.018f, 0f), new Vector2(0.022f, 0.345f), new Vector2(0.014f, 0.345f), 0.026f);
        });

        /// <summary>접시 바닥에 깐 천</summary>
        public static Mesh ChangeTrayFelt => L.Save("ChangeTrayFelt", m => O.Fill(m, O.Rect(0.94f, 0.36f, 0.02f), 0.022f));

        // ---- 가판대 윗면 (y 0) ----
        // 길이 방향으로 이어 붙인 나무판: 줄마다 이음매 자리가 다름
        private static readonly float[][] PlankJoints =
        {
            new[] { -4.55f, -1.55f, 2.1f, 4.55f }, new[] { -4.55f, -2.9f, 0.35f, 4.55f }, new[] { -4.55f, 1.2f, 4.55f }, new[] { -4.55f, -0.7f, 2.95f, 4.55f }, new[] { -4.55f, -2.2f, 1.7f, 4.55f },
        };
        private const float PlankDepth = 0.5f;

        private static float PlankZ(int row) => -1.25f + (row + 0.5f) * PlankDepth;

        /// <summary>나무판. 세 가지 색(tone 0~2)으로 나눠 만듦</summary>
        public static Mesh CounterPlanks(int tone) => L.Save($"CounterPlanks{tone}", m =>
        {
            for (int row = 0; row < PlankJoints.Length; row++)
            for (int i = 0; i < PlankJoints[row].Length - 1; i++)
            {
                if ((row * 2 + i) % 3 != tone) continue;
                float a = PlankJoints[row][i], b = PlankJoints[row][i + 1];
                var board = new LowPolyMesh();
                List<Vector2> outline = O.Rect(b - a - 0.014f, PlankDepth - 0.022f, 0.008f);
                O.Prism(board, outline, -0.1f, 0f, 0.008f);
                O.Fill(board, outline, -0.1f, false);
                m.Append(board, new Vector3((a + b) * 0.5f, 0f, PlankZ(row)), Vector3.zero, Vector3.one);
            }
        });

        /// <summary>나뭇결: 옹이를 비켜 가는 가는 줄</summary>
        public static Mesh CounterGrain => L.Save("CounterGrain", m =>
        {
            const float y = 0.0018f;
            var rnd = new System.Random(31);
            float R(float min, float max) => min + (float)rnd.NextDouble() * (max - min);
            void Strip(System.Func<float, float> z, float x0, float x1, float width)
            {
                int n = Mathf.Max(4, Mathf.CeilToInt((x1 - x0) / 0.09f));
                for (int i = 0; i < n; i++)
                {
                    float t0 = i / (float)n, t1 = (i + 1f) / n, xa = Mathf.Lerp(x0, x1, t0), xb = Mathf.Lerp(x0, x1, t1);
                    float wa = width * Mathf.Sin(Mathf.PI * t0) * 0.5f, wb = width * Mathf.Sin(Mathf.PI * t1) * 0.5f; // 양 끝이 가늘어짐
                    m.Quad(new Vector3(xa, y, z(xa) - wa), new Vector3(xb, y, z(xb) - wb), new Vector3(xb, y, z(xb) + wb), new Vector3(xa, y, z(xa) + wa), Vector3.up);
                }
            }
            for (int row = 0; row < PlankJoints.Length; row++)
            for (int i = 0; i < PlankJoints[row].Length - 1; i++)
            {
                float a = PlankJoints[row][i] + 0.06f, b = PlankJoints[row][i + 1] - 0.06f, mid = PlankZ(row);
                float knotX = R(a + 0.4f, b - 0.4f), knotZ = mid + R(-0.09f, 0.09f), half = PlankDepth * 0.5f - 0.035f;
                // 옹이
                for (int k = 0; k < 10; k++)
                {
                    float a0 = Mathf.PI * 2f * k / 10f, a1 = Mathf.PI * 2f * (k + 1) / 10f;
                    Vector3 E(float ang, float s) => new Vector3(knotX + Mathf.Cos(ang) * 0.034f * s, y, knotZ + Mathf.Sin(ang) * 0.02f * s);
                    m.Quad(E(a0, 0.72f), E(a1, 0.72f), E(a1, 1f), E(a0, 1f), Vector3.up);
                    m.Tri(new Vector3(knotX, y, knotZ), E(a0, 0.36f), E(a1, 0.36f), Vector3.up);
                }
                foreach (float lane in new[] { -0.17f, -0.1f, -0.045f, 0.045f, 0.1f, 0.17f })
                {
                    float wave = R(0f, 6f), sway = R(0.004f, 0.01f);
                    float Z(float x)
                    {
                        float near = Mathf.Exp(-Mathf.Pow((x - knotX) / 0.16f, 2f)), away = mid + lane - knotZ;
                        float push = near * Mathf.Sign(away) * Mathf.Max(0f, 0.052f - Mathf.Abs(away) * 0.35f);
                        return Mathf.Clamp(mid + lane + Mathf.Sin(x * 1.7f + wave) * sway + push, mid - half, mid + half);
                    }
                    for (float x = a + R(0f, 0.5f); x < b - 0.25f;)
                    {
                        float end = Mathf.Min(b, x + R(0.5f, 1.5f));
                        Strip(Z, x, end, R(0.005f, 0.01f));
                        x = end + R(0.12f, 0.5f);
                    }
                }
            }
        });

        /// <summary>판 끝마다 박은 못</summary>
        public static Mesh CounterTopNails => L.Save("CounterTopNails", m =>
        {
            for (int row = 0; row < PlankJoints.Length; row++)
            for (int i = 0; i < PlankJoints[row].Length; i++)
            foreach (float s in new[] { -1f, 1f })
            {
                if ((i == 0 && s < 0f) || (i == PlankJoints[row].Length - 1 && s > 0f)) continue;
                foreach (float z in new[] { -0.15f, 0.15f })
                    m.Lathe(new[] { new Vector2(0.015f, 0f), new Vector2(0.012f, 0.004f), new Vector2(0f, 0.005f) }, 8, new Vector3(PlankJoints[row][i] + s * 0.05f, 0f, PlankZ(row) + z));
            }
        });
    }
}
