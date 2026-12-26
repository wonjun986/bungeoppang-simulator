using UnityEngine;
using P = BungeoppangSim.Core.EditorTools.StreetParts;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;
using W = BungeoppangSim.Core.EditorTools.LowPolyHouse;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 골목 메시: 벽화 담, 전봇대, 장독대, 연탄, 자전거, 화분 상자, 쓰레기, 바닥 돌길.
    /// 재질 이름별로 StreetParts에 모으고, 색과 자리는 AlleyBuilder. 앞이 -Z, 높이는 땅바닥에서 잼
    /// </summary>
    internal static class LowPolyAlley
    {
        private static readonly float[] Sides = { -1f, 1f };

        private static Vector3 A(float x, float y, float z) => P.At(x, y, z);
        private static Vector2 V(float r, float y) => new Vector2(r, y);

        // ---- 담 (폭 x ±1.6, 앞면 z 0). 왼쪽 끝이 집 모서리 ----
        public const float WallHalf = 1.6f;

        /// <summary>벽돌 기둥과 기와를 얹은 담. 가운데 회벽에 벽화 (붕어빵은 AlleyBuilder가 붙임)</summary>
        public static P Wall()
        {
            var t = new P();
            const float top = 1.62f;
            t.Box("Plaster", -WallHalf, WallHalf, 0f, top, 0f, 0.2f);
            W.Bricks(t, -WallHalf + 0.02f, WallHalf - 0.02f, 0f, 4, 0f, 5);
            t.Box("StoneLight", -WallHalf, WallHalf, 0.4f, 0.44f, -0.05f, 0f);
            W.Bricks(t, WallHalf - 0.27f, WallHalf + 0.03f, 0.44f, 12, -0.004f, 8);
            t.Box("Brick", WallHalf - 0.27f, WallHalf + 0.03f, 0f, 1.64f, 0f, 0.22f);

            // 담 위 기와: 앞뒤로 한 장씩, 가운데 둥근 기와
            const int rows = 17;
            foreach (float s in Sides)
            {
                Vector3 Q(float x, float v) => A(x, Mathf.Lerp(top + 0.02f, top + 0.19f, v), 0.1f + s * Mathf.Lerp(0.24f, 0f, v));
                S.Sheet(t["Roof"], 1, 1, 0.04f, (i, j) => Q(s * (i == 0 ? 1f : -1f) * (WallHalf + 0.06f), 1f - j));
                for (int i = 0; i < rows; i++)
                {
                    float x = Mathf.Lerp(-WallHalf + 0.02f, WallHalf - 0.02f, i / (rows - 1f));
                    Vector3 a = Q(x, 0f), b = Q(x, 1f), up = new Vector3(0f, 0.24f, s * 0.17f);
                    W.Tile(t["Roof"], a + up * 0.04f, b, up, 0.058f, 0.05f);
                    if (s < 0f) t.Disc("RoofEdge", x, a.y - P.Ground + 0.012f, a.z - 0.01f, 0.064f, 0.03f, 10);
                }
            }
            S.Tube(t["Roof"], new[] { A(-WallHalf - 0.08f, top + 0.21f, 0.1f), A(WallHalf + 0.08f, top + 0.21f, 0.1f) }, 0.07f, 8, Vector3.up);

            Mural(t);
            return t;
        }

        /// <summary>벽화 붕어빵: 가운데 자리, 기울기(도), 크기. 물결 위로 헤엄쳐 감</summary>
        public static readonly (Vector2 at, float tilt, float size)[] MuralFish = { (new Vector2(-0.72f, 0.93f), 10f, 0.5f), (new Vector2(0.02f, 1.04f), -8f, 0.62f), (new Vector2(0.78f, 0.9f), 14f, 0.42f) };

        // 밤바다: 하늘색 칠 + 물결 세 줄 + 거품 + 글자
        private static void Mural(P t)
        {
            const float x0 = -1.42f, x1 = 1.24f, z = -0.004f;
            void Fill(string key, float lift, System.Func<float, float> high, float low)
            {
                const int n = 28;
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(x0, x1, i / (float)n), b = Mathf.Lerp(x0, x1, (i + 1f) / n);
                    t[key].Quad(A(a, low, z - lift), A(b, low, z - lift), A(b, high(b), z - lift), A(a, high(a), z - lift), Vector3.back);
                }
            }
            Fill("MuralSky", 0f, x => 1.52f + 0.015f * Mathf.Sin(x * 9f), 0.46f);
            Fill("MuralWaveA", 0.003f, x => 0.77f + 0.045f * Mathf.Sin(x * 7f), 0.46f);
            Fill("MuralWaveB", 0.006f, x => 0.66f + 0.04f * Mathf.Sin(x * 8f + 1.6f), 0.46f);
            Fill("MuralFoam", 0.008f, x => 0.555f + 0.025f * Mathf.Sin(x * 11f + 0.6f), 0.46f);
            LowPolyHangul.Word(t["MuralInk"], "붕어빵골목", A(-0.09f, 1.36f, z - 0.004f), 0.15f, 0.006f);
            var rng = new System.Random(12);
            for (int i = 0; i < 15; i++)
            {
                float x = Mathf.Lerp(x0 + 0.1f, x1 - 0.1f, (float)rng.NextDouble()), y = Mathf.Lerp(0.82f, 1.22f, (float)rng.NextDouble());
                t.Disc("MuralFoam", x, y, z - 0.004f, 0.014f + 0.016f * (float)rng.NextDouble(), 0.004f, 10);
            }
            t.Disc("MuralMoon", 1.02f, 1.36f, z - 0.004f, 0.085f, 0.005f, 16);
            t.Disc("MuralSky", 1.055f, 1.385f, z - 0.006f, 0.07f, 0.005f, 16);
            foreach ((float x, float y) in new[] { (-1.2f, 1.36f), (-1.02f, 1.2f), (0.82f, 1.22f), (0.72f, 1.43f), (-1.32f, 1.12f) })
                for (int k = 0; k < 2; k++)
                {
                    Vector3 d = (k == 0 ? Vector3.right : Vector3.up) * 0.028f;
                    t["MuralMoon"].Bar(A(x, y, z - 0.004f) - d, A(x, y, z - 0.004f) + d, 0.012f, 0.004f, Vector3.back);
                }
        }

        // ---- 전봇대 ----
        /// <summary>등이 달린 자리 (전봇대 기준, 땅에서 잰 높이)</summary>
        public static readonly Vector3 PoleLamp = new Vector3(-0.62f, 2.86f, -0.42f);
        /// <summary>전깃줄을 거는 자리 (전봇대 기준)</summary>
        public static readonly Vector3[] PoleHooks = { new Vector3(-0.42f, 5.42f, 0f), new Vector3(0f, 5.42f, 0f), new Vector3(0.42f, 5.42f, 0f) };

        /// <summary>전봇대 (바닥 가운데 0): 콘크리트 기둥, 노랑·검정 보호대, 변압기, 전단지, 골목등</summary>
        public static P Pole()
        {
            var t = new P();
            t["Concrete"].Lathe(new[] { V(0.155f, 0f), V(0.15f, 0.1f), V(0.1f, 5.75f), V(0f, 5.78f) }, 12, A(0f, 0f, 0f));
            for (int i = 0; i < 6; i++) t["" + (i % 2 == 0 ? "Hazard" : "Dark")].Lathe(new[] { V(0.14f, 0.2f + i * 0.17f), V(0.158f, 0.2f + i * 0.17f), V(0.157f, 0.37f + i * 0.17f), V(0.14f, 0.37f + i * 0.17f) }, 12, A(0f, 0f, 0f));
            for (int i = 0; i < 8; i++) // 발 디딤쇠
            {
                float y = 2f + i * 0.4f, s = i % 2 == 0 ? 1f : -1f;
                t.Bar("Iron", A(s * 0.1f, y, 0.02f), A(s * 0.25f, y, 0.02f), 0.022f);
            }
            // 가로대와 애자
            t.Box("Iron", -0.55f, 0.55f, 5.25f, 5.32f, -0.13f, -0.06f);
            t.Box("Iron", -0.4f, 0.4f, 4.85f, 4.91f, -0.13f, -0.06f);
            foreach (Vector3 h in PoleHooks) t["White"].Lathe(new[] { V(0.02f, 0f), V(0.05f, 0.02f), V(0.03f, 0.045f), V(0.045f, 0.065f), V(0.026f, 0.09f), V(0f, 0.11f) }, 8, A(h.x, 5.31f, h.x == 0f ? 0f : -0.095f));
            // 변압기
            t["Metal"].Lathe(new[] { V(0f, 0f), V(0.17f, 0f), V(0.19f, 0.03f), V(0.19f, 0.5f), V(0.2f, 0.52f), V(0.2f, 0.56f), V(0.08f, 0.62f), V(0f, 0.62f) }, 12, A(0.33f, 4.1f, 0f));
            foreach (float y in new[] { 4.2f, 4.5f }) t.Box("Iron", 0f, 0.3f, y, y + 0.05f, -0.03f, 0.03f);
            foreach (float s in Sides) t["White"].Lathe(new[] { V(0.028f, 0f), V(0.04f, 0.03f), V(0.022f, 0.06f), V(0.034f, 0.09f), V(0f, 0.12f) }, 8, A(0.33f + s * 0.09f, 4.69f, 0f));
            // 전단지: 떼어 가는 종이가 달린 것과 붕어빵 전단지
            t.Box("Paper", -0.115f, 0.115f, 1.42f, 1.74f, -0.155f, -0.148f);
            t.Box("Tarp", -0.095f, 0.095f, 1.62f, 1.72f, -0.158f, -0.154f);
            LowPolyHangul.Word(t["Paper"], "붕어빵", A(0f, 1.67f, -0.16f), 0.045f, 0.004f);
            for (int i = 0; i < 4; i++) t.Box("Dark", -0.085f, 0.085f - (i == 3 ? 0.07f : 0f), 1.58f - i * 0.03f, 1.588f - i * 0.03f, -0.1565f, -0.154f);
            for (int i = 0; i < 6; i++) if (i != 2) t.Box("Paper", -0.112f + i * 0.038f, -0.08f + i * 0.038f, 1.35f, 1.43f, -0.154f, -0.149f);
            // 골목등: 굽은 팔 + 갓 + 전구
            Vector3 lamp = A(PoleLamp.x, PoleLamp.y, PoleLamp.z);
            S.Tube(t["Iron"], S.Smooth(new[] { A(0f, 2.75f, 0f), A(-0.2f, 3.1f, -0.13f), A(-0.45f, 3.22f, -0.31f), lamp + Vector3.up * 0.2f }, 5), 0.022f, 6, new Vector3(0.6f, 0f, -0.8f));
            t["LampShade"].Lathe(new[] { V(0.17f, 0.02f), V(0.19f, 0.015f), V(0.16f, 0.09f), V(0.07f, 0.16f), V(0.045f, 0.22f), V(0f, 0.23f) }, 12, lamp);
            t["LampShade"].Lathe(new[] { V(0.05f, 0.13f), V(0.17f, 0.02f) }, 12, lamp);
            t["Bulb"].Sphere(lamp + Vector3.up * 0.04f, new Vector3(0.07f, 0.075f, 0.07f), 10, 6);
            return t;
        }

        /// <summary>처진 전깃줄 (땅 기준이 아니라 놓을 자리 그대로의 좌표)</summary>
        public static void Wire(LowPolyMesh m, Vector3 a, Vector3 b, float sag, int steps = 12)
        {
            Vector3 Q(int i)
            {
                float k = i / (float)steps;
                return Vector3.Lerp(a, b, k) + Vector3.down * (sag * 4f * k * (1f - k));
            }
            for (int i = 0; i < steps; i++) m.Bar(Q(i), Q(i + 1), 0.018f, 0.018f);
        }

        // ---- 집 앞에 놓인 것 ----
        /// <summary>장독대: 돌 받침 위 항아리 넷 (폭 x 0~1.2, 뒤가 z 0)</summary>
        public static P Jars()
        {
            var t = new P();
            W.Slab(t, "Stone", 0.6f, 0f, 0.12f, -0.27f, 1.24f, 0.5f, 0.05f, 0.025f);
            void Jar(float x, float z, float r, float h)
            {
                var profile = new[] { V(0f, 0f), V(r * 0.62f, 0f), V(r * 0.9f, h * 0.22f), V(r, h * 0.48f), V(r * 0.95f, h * 0.7f), V(r * 0.72f, h * 0.9f), V(r * 0.66f, h * 0.95f), V(r * 0.74f, h * 0.99f) };
                t["Jar"].Lathe(profile, 14, A(x, 0.12f, z));
                t["Jar"].Lathe(new[] { V(r * 0.86f, 0f), V(r * 0.88f, 0.018f), V(r * 0.74f, 0.05f), V(r * 0.3f, 0.066f), V(r * 0.2f, 0.09f), V(0f, 0.098f) }, 14, A(x, 0.12f + h * 0.97f, z));
                foreach (float y in new[] { 0.58f, 0.64f }) // 손으로 그은 띠
                    t["JarLine"].Lathe(new[] { V(r * 0.95f, h * y - 0.006f), V(r * 1.005f, h * y), V(r * 0.95f, h * y + 0.006f) }, 14, A(x, 0.12f, z));
            }
            Jar(0.24f, -0.25f, 0.2f, 0.42f);
            Jar(0.62f, -0.22f, 0.165f, 0.33f);
            Jar(0.94f, -0.28f, 0.145f, 0.27f);
            Jar(0.5f, -0.43f, 0.085f, 0.15f);
            return t;
        }

        /// <summary>연탄 더미 (폭 x 0~0.62, 뒤가 z 0): 까만 연탄과 다 탄 연탄재</summary>
        public static P Briquettes()
        {
            var t = new P();
            const float r = 0.074f, h = 0.142f;
            for (int row = 0; row < 3; row++)
            for (int i = 0; i < 4 - (row == 2 ? 1 : 0); i++)
            for (int k = 0; k < 2; k++)
            {
                float x = 0.08f + i * 0.155f + (row == 2 ? 0.03f : 0f), z = -0.09f - k * 0.155f, y = row * h;
                string key = row == 2 && i != 1 ? "CoalAsh" : "Coal";
                t[key].Lathe(new[] { V(r * 0.95f, y), V(r, y + 0.008f), V(r, y + h - 0.012f), V(r * 0.93f, y + h - 0.003f), V(0f, y + h - 0.003f) }, 12, A(x, 0f, z));
                if (row < 1 || row == 1 && i < 3) continue;
                for (int n = 0; n < 7; n++) // 구멍
                {
                    float a = n * 60f * Mathf.Deg2Rad, d = n == 6 ? 0f : r * 0.56f;
                    t["Dark"].Cylinder(A(x + Mathf.Cos(a) * d, y + h - 0.002f, z + Mathf.Sin(a) * d), 0.0115f, 0.004f, 6);
                }
            }
            return t;
        }

        /// <summary>자전거 (가운데 0, 앞바퀴가 +X). 바구니에 붕어빵 봉투</summary>
        public static P Bicycle()
        {
            var t = new P();
            const float r = 0.29f;
            Vector3 rear = A(-0.5f, r, 0f), front = A(0.5f, r, 0f), crank = A(-0.06f, 0.27f, 0f), seat = A(-0.2f, 0.72f, 0f), head = A(0.34f, 0.76f, 0f), neck = A(0.37f, 0.62f, 0f);
            foreach (Vector3 c in new[] { rear, front })
            {
                Ring(t["Tire"], c, r - 0.02f, 0.021f, 20, 6);
                Ring(t["Metal"], c, r - 0.045f, 0.009f, 20, 4);
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 40f * Mathf.Deg2Rad;
                    t["Metal"].Bar(c, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (r - 0.045f), 0.006f, 0.006f);
                }
                t["Metal"].Append(new LowPolyMesh().Cylinder(Vector3.zero, 0.026f, 0.07f, 8), c, new Vector3(90f, 0f, 0f), Vector3.one);
                for (int i = 0; i < 6; i++) // 흙받기
                {
                    float a = Mathf.Lerp(20f, 160f, i / 6f) * Mathf.Deg2Rad, b = Mathf.Lerp(20f, 160f, (i + 1) / 6f) * Mathf.Deg2Rad;
                    t["Bike"].Bar(c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (r + 0.025f), c + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * (r + 0.025f), 0.055f, 0.012f, Vector3.up);
                }
            }
            void Pipe(string key, Vector3 a, Vector3 b, float radius) => S.Tube(t[key], new[] { a, b }, radius, 6, Vector3.forward);
            Pipe("Bike", crank, seat, 0.018f); Pipe("Bike", crank, neck, 0.02f); Pipe("Bike", Vector3.Lerp(crank, seat, 0.62f), Vector3.Lerp(neck, head, 0.4f), 0.017f);
            Pipe("Bike", neck, head, 0.022f);
            foreach (float s in Sides)
            {
                Vector3 o = Vector3.forward * (s * 0.032f);
                Pipe("Bike", crank + o, rear + o, 0.011f); Pipe("Bike", Vector3.Lerp(crank, seat, 0.9f) + o * 0.5f, rear + o, 0.01f); Pipe("Metal", neck + o * 0.8f, front + o, 0.012f);
            }
            // 안장, 손잡이, 짐받이, 페달, 받침대
            Pipe("Metal", seat, seat + new Vector3(-0.02f, 0.08f, 0f), 0.012f);
            t["Leather"].Sphere(seat + new Vector3(-0.05f, 0.1f, 0f), new Vector3(0.1f, 0.032f, 0.07f), 10, 5);
            t["Leather"].Sphere(seat + new Vector3(0.05f, 0.1f, 0f), new Vector3(0.09f, 0.024f, 0.028f), 8, 5);
            Pipe("Metal", head, head + new Vector3(-0.02f, 0.1f, 0f), 0.012f);
            foreach (float s in Sides)
            {
                Vector3 top = head + new Vector3(-0.02f, 0.1f, 0f);
                S.Tube(t["Metal"], S.Smooth(new[] { top, top + new Vector3(0.02f, 0.03f, s * 0.12f), top + new Vector3(-0.1f, 0.03f, s * 0.21f) }, 3), 0.01f, 6, Vector3.up);
                Pipe("Leather", top + new Vector3(-0.07f, 0.03f, s * 0.2f), top + new Vector3(-0.17f, 0.025f, s * 0.225f), 0.016f);
                t["Metal"].Bar(A(-0.62f, 0.66f, s * 0.06f), A(-0.2f, 0.66f, s * 0.06f), 0.014f, 0.014f);
                t["Metal"].Bar(A(-0.6f, 0.66f, s * 0.06f), rear + Vector3.forward * (s * 0.04f), 0.012f, 0.012f);
            }
            for (int i = 0; i < 4; i++) t["Metal"].Bar(A(-0.6f + i * 0.12f, 0.66f, -0.065f), A(-0.6f + i * 0.12f, 0.66f, 0.065f), 0.012f, 0.012f);
            Ring(t["Metal"], crank + Vector3.back * 0.045f, 0.06f, 0.01f, 12, 4);
            t["Metal"].Bar(crank + new Vector3(-0.07f, -0.1f, -0.06f), crank + new Vector3(0.07f, 0.1f, -0.06f), 0.014f, 0.014f);
            foreach (float s in Sides) t["Tire"].Box(crank + new Vector3(s * 0.07f, s * 0.1f, -0.09f), new Vector3(0.08f, 0.02f, 0.05f));
            t["Metal"].Bar(crank + new Vector3(-0.08f, -0.02f, -0.04f), A(-0.26f, 0.01f, -0.16f), 0.016f, 0.016f);
            // 바구니: 살과 테두리, 안에 종이봉투
            Vector3 basket = A(0.53f, 0.7f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float y = i * 0.085f, hw = 0.085f + i * 0.013f, hd = 0.12f + i * 0.015f;
                foreach (float s in Sides)
                {
                    t["Wicker"].Bar(basket + new Vector3(-hw, y, s * hd), basket + new Vector3(hw, y, s * hd), 0.012f, 0.02f);
                    t["Wicker"].Bar(basket + new Vector3(s * hw, y, -hd), basket + new Vector3(s * hw, y, hd), 0.012f, 0.02f);
                }
            }
            for (int i = 0; i < 5; i++)
                foreach (float s in Sides)
                {
                    float u = Mathf.Lerp(-1f, 1f, i / 4f);
                    t["Wicker"].Bar(basket + new Vector3(u * 0.085f, 0f, s * 0.12f), basket + new Vector3(u * 0.111f, 0.18f, s * 0.15f), 0.01f, 0.01f);
                    t["Wicker"].Bar(basket + new Vector3(s * 0.085f, 0f, u * 0.12f), basket + new Vector3(s * 0.111f, 0.18f, u * 0.15f), 0.01f, 0.01f);
                }
            t["Wicker"].Box(basket, new Vector3(0.17f, 0.012f, 0.24f));
            t["PaperBag"].TaperBox(basket + new Vector3(0f, 0.006f, 0.01f), new Vector2(0.11f, 0.15f), new Vector2(0.12f, 0.17f), 0.25f);
            return t;
        }

        // 세워 둔 고리 (앞을 봄)
        private static void Ring(LowPolyMesh m, Vector3 center, float radius, float thick, int steps, int sides)
        {
            var hoop = new LowPolyMesh();
            S.Hoop(hoop, Vector3.zero, radius, radius, thick, 0f, steps, sides);
            m.Append(hoop, center, new Vector3(90f, 0f, 0f), Vector3.one);
        }

        /// <summary>스티로폼 상자 텃밭 둘 (폭 x 0~1.15, 뒤가 z 0): 대파와 상추</summary>
        public static P Planters()
        {
            var t = new P();
            var rng = new System.Random(9);
            float Rand(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            for (int b = 0; b < 2; b++)
            {
                float x = 0.27f + b * 0.6f, z = -0.19f - b * 0.02f;
                const float hw = 0.26f, hd = 0.15f, h = 0.22f, wall = 0.03f;
                foreach (float s in Sides)
                {
                    t.Box("Foam", x - hw, x + hw, 0f, h, z + s * (hd - wall * 0.5f) - wall * 0.5f, z + s * (hd - wall * 0.5f) + wall * 0.5f);
                    t.Box("Foam", x + s * (hw - wall * 0.5f) - wall * 0.5f, x + s * (hw - wall * 0.5f) + wall * 0.5f, 0f, h, z - hd, z + hd);
                    t.Box("Foam", x + s * hw - 0.012f, x + s * hw + 0.012f, h - 0.05f, h - 0.02f, z - hd - 0.01f, z + hd);
                }
                t.Box("FoamLine", x - 0.15f, x + 0.15f, 0.09f, 0.13f, z - hd - 0.003f, z - hd);
                t.Box("Soil", x - hw + wall, x + hw - wall, h - 0.06f, h - 0.035f, z - hd + wall, z + hd - wall);
                if (b == 0) // 대파
                    for (int i = 0; i < 9; i++)
                    {
                        Vector3 root = A(x - 0.19f + (i % 5) * 0.095f + (i / 5) * 0.045f, h - 0.04f, z - 0.05f + (i / 5) * 0.1f);
                        S.Tube(t["White"], new[] { root, root + Vector3.up * 0.07f }, 0.012f, 6);
                        for (int k = 0; k < 3; k++)
                        {
                            Vector3 lean = new Vector3(Rand(-0.09f, 0.09f), Rand(0.19f, 0.3f), Rand(-0.05f, 0.05f));
                            S.Tube(t["Onion"], new[] { root + Vector3.up * 0.06f, root + Vector3.up * 0.06f + lean * 0.55f, root + Vector3.up * 0.05f + lean + new Vector3(lean.x * 0.5f, -0.02f, 0f) }, new[] { 0.011f, 0.011f, 0.002f }, 5);
                        }
                    }
                else // 상추: 잎을 돌려 붙임
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 c = A(x - 0.17f + (i % 3) * 0.17f + (i / 3) * 0.085f, h - 0.035f, z - 0.045f + (i / 3) * 0.09f);
                        for (int k = 0; k < 8; k++)
                        {
                            float a = (k * 45f + i * 20f) * Mathf.Deg2Rad, reach = k % 2 == 0 ? 0.075f : 0.045f, up = k % 2 == 0 ? 0.06f : 0.095f;
                            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                            t[k % 2 == 0 ? "Leaf" : "LeafLight"].Sphere(c + dir * reach * 0.6f + Vector3.up * up * 0.6f, new Vector3(0.045f, 0.05f, 0.045f), 6, 4);
                        }
                    }
            }
            return t;
        }

        /// <summary>쓰레기 내놓은 자리 (가운데 0): 묶은 봉투 둘, 접은 상자, 기대 세운 빗자루</summary>
        public static P Rubbish()
        {
            var t = new P();
            void Bag(float x, float z, float r, int seed)
            {
                var rng = new System.Random(seed);
                S.Blob(t["Bag"], A(x, r * 0.8f, z), new Vector3(r, r * 0.86f, r * 0.92f), rng, 0.13f);
                t["Bag"].Lathe(new[] { V(r * 0.45f, 0f), V(r * 0.16f, 0.07f), V(r * 0.13f, 0.09f), V(r * 0.36f, 0.16f), V(r * 0.2f, 0.15f) }, 7, A(x, r * 1.55f, z));
                t["Tarp"].Lathe(new[] { V(r * 0.12f, 0.06f), V(r * 0.24f, 0.065f), V(r * 0.24f, 0.085f), V(r * 0.12f, 0.09f) }, 7, A(x, r * 1.55f, z));
            }
            Bag(0.16f, -0.32f, 0.2f, 2);
            Bag(-0.17f, -0.42f, 0.165f, 6);
            // 상자 두 개와 테이프
            void Carton(float x, float y, float z, Vector3 size, float turn)
            {
                Quaternion q = Quaternion.Euler(0f, turn, 0f);
                t["Carton"].Append(new LowPolyMesh().Box(Vector3.zero, size), A(x, y + size.y * 0.5f, z), new Vector3(0f, turn, 0f), Vector3.one);
                t["Tape"].Append(new LowPolyMesh().Box(Vector3.zero, new Vector3(size.x + 0.004f, size.y * 0.3f, 0.05f)), A(x, y + size.y * 0.86f, z), new Vector3(0f, turn, 0f), Vector3.one);
                t["Tape"].Append(new LowPolyMesh().Box(Vector3.zero, new Vector3(size.x, 0.004f, 0.05f)), A(x, y + size.y + 0.001f, z), new Vector3(0f, turn, 0f), Vector3.one);
            }
            Carton(-0.42f, 0f, -0.18f, new Vector3(0.38f, 0.26f, 0.3f), 8f);
            Carton(-0.4f, 0.26f, -0.17f, new Vector3(0.28f, 0.19f, 0.24f), -14f);
            // 싸리 빗자루
            Vector3 foot = A(0.45f, 0f, -0.2f), top = A(0.41f, 1.15f, 0.02f), dir = (top - foot).normalized;
            S.Tube(t["Planter"], new[] { foot + dir * 0.4f, top }, 0.014f, 6);
            for (int i = 0; i < 11; i++)
            {
                float u = i / 10f - 0.5f;
                t["Broom"].Bar(foot + dir * 0.44f, foot + new Vector3(u * 0.3f, 0.01f, (i % 2) * 0.03f - 0.02f), 0.022f, 0.022f);
            }
            t["Tarp"].Bar(foot + dir * 0.36f, foot + dir * 0.43f, 0.06f, 0.06f);
            return t;
        }

        // ---- 바닥 (좌표는 월드 x, z. 높이는 땅에서) ----
        /// <summary>문까지 이어지는 돌길, 맨홀, 벽 밑 풀</summary>
        public static P Floor()
        {
            var t = new P();
            var rng = new System.Random(17);
            float Rand(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            var spots = new[] { new Vector2(4.75f, -4.35f), new Vector2(5.35f, -4.0f), new Vector2(5.42f, -4.62f), new Vector2(6.02f, -4.22f), new Vector2(6.12f, -3.6f), new Vector2(6.68f, -3.92f), new Vector2(6.76f, -3.28f), new Vector2(4.1f, -4.1f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var outline = new System.Collections.Generic.List<Vector2>();
                float turn = Rand(0f, 60f), size = Rand(0.25f, 0.31f);
                for (int k = 0; k < 7; k++)
                {
                    float a = (turn + k * 360f / 7f + Rand(-9f, 9f)) * Mathf.Deg2Rad, r = size * Rand(0.88f, 1.1f);
                    outline.Add(new Vector2(Mathf.Cos(a) * r * 1.12f, Mathf.Sin(a) * r));
                }
                var m = new LowPolyMesh();
                LowPolyOutline.Prism(m, outline, 0f, 0.016f, 0.012f);
                t[i % 3 == 1 ? "SlabLight" : "Slab"].Append(m, A(spots[i].x, 0f, spots[i].y), Vector3.zero, Vector3.one);
            }
            // 맨홀
            Vector3 hole = A(5.3f, 0f, -5.45f);
            t["Manhole"].Lathe(new[] { V(0.31f, 0f), V(0.31f, 0.012f), V(0.27f, 0.014f), V(0.265f, 0.008f), V(0f, 0.008f) }, 20, hole);
            for (int i = -3; i <= 3; i++)
            {
                float half = Mathf.Sqrt(0.065f - i * i * 0.0052f);
                t["Manhole"].Box(hole + new Vector3(0f, 0.011f, i * 0.072f), new Vector3(half * 2f, 0.01f, 0.03f));
            }
            // 풀: 집 앞면과 담 밑
            void Tuft(float x, float z)
            {
                for (int k = 0; k < 5; k++)
                {
                    Vector3 root = A(x + Rand(-0.04f, 0.04f), 0f, z + Rand(-0.03f, 0.03f));
                    S.Tube(t["Grass"], new[] { root, root + new Vector3(Rand(-0.06f, 0.06f), Rand(0.06f, 0.13f), Rand(-0.05f, 0.05f)) }, new[] { 0.01f, 0.001f }, 3);
                }
            }
            foreach (float z in new[] { -0.55f, -2.35f, -3.05f, -4.4f, -5.35f, -6.35f }) Tuft(7.9f, z);
            foreach (float x in new[] { 7.45f, 6.35f, 5.95f, 4.78f, 4.62f }) Tuft(x, -6.62f);
            return t;
        }
    }
}
