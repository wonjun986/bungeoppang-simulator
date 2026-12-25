using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>가판대 앞면 메시 (나무판, 천, 공구 걸이, 메뉴판, 상자·포대). 배치는 CounterBuilder. 가판대 기준: 윗면 y 0, 바닥 y -1, 앞면 z -1.15</summary>
    internal static class LowPolyCounter
    {
        public const float Front = -1.15f, HalfWidth = 4.45f;

        // 앞(-Z)을 보는 판. 앞쪽 모서리를 깎음. z = 뒷면
        private static void Board(LowPolyMesh m, Vector3 center, Vector2 size, float depth, float bevel, float roll = 0f) =>
            m.Append(new LowPolyMesh().TaperBox(Vector3.zero, size, size - Vector2.one * bevel * 2f, depth), center, new Vector3(-90f, 0f, 0f) + new Vector3(0f, roll, 0f), Vector3.one);

        // 얇은 천·반죽: 앞면 격자 P(가로 i, 세로 j)에 두께를 줘서 닫힌 모양으로 (닫혀 있어야 외곽선이 깨끗함)
        private static void Sheet(LowPolyMesh m, int columns, int rows, float thickness, System.Func<int, int, Vector3> P)
        {
            Vector3 Normal(int i, int j) // 가로 × 아래 = 겉쪽
            {
                Vector3 right = P(Mathf.Min(i + 1, columns), j) - P(Mathf.Max(i - 1, 0), j), down = P(i, Mathf.Min(j + 1, rows)) - P(i, Mathf.Max(j - 1, 0));
                return Vector3.Cross(right * 100f, down * 100f).normalized;
            }
            Vector3 Q(int i, int j) => P(i, j) - Normal(i, j) * thickness;
            for (int i = 0; i < columns; i++)
            for (int j = 0; j < rows; j++)
            {
                Vector3 n = Normal(i, j) + Normal(i + 1, j + 1);
                m.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), n);
                m.Quad(Q(i, j), Q(i + 1, j), Q(i + 1, j + 1), Q(i, j + 1), -n);
            }
            for (int i = 0; i < columns; i++)
            {
                m.Quad(P(i, 0), P(i + 1, 0), Q(i + 1, 0), Q(i, 0), Vector3.up);
                m.Quad(P(i, rows), P(i + 1, rows), Q(i + 1, rows), Q(i, rows), Vector3.down);
            }
            for (int j = 0; j < rows; j++)
            {
                m.Quad(P(0, j), P(0, j + 1), Q(0, j + 1), Q(0, j), Vector3.left);
                m.Quad(P(columns, j), P(columns, j + 1), Q(columns, j + 1), Q(columns, j), Vector3.right);
            }
        }

        // ---- 나무 ----
        /// <summary>세로 나무판. 세 가지 색(tone 0~2)으로 나눠 만들고, 폭과 튀어나온 정도가 조금씩 다름. back = 손님 쪽</summary>
        public static Mesh Planks(int tone, bool back) => L.Save($"CounterFront{(back ? "Back" : "")}{tone}", m =>
        {
            var rnd = new System.Random(back ? 23 : 11);
            var side = new LowPolyMesh();
            float x = -HalfWidth;
            int last = -1;
            while (x < HalfWidth - 0.05f)
            {
                float w = 0.27f + (float)rnd.NextDouble() * 0.12f;
                if (HalfWidth - x - w < 0.2f) w = HalfWidth - x; // 마지막 판이 너무 가늘지 않게
                float depth = 0.03f + (float)rnd.NextDouble() * 0.022f;
                int t = rnd.Next(3);
                if (t == last) t = (t + 1) % 3; // 같은 색이 나란히 안 오게
                last = t;
                if (t == tone) Board(side, new Vector3(x + w * 0.5f, -0.55f, Front + 0.01f), new Vector2(w - 0.014f, 0.88f), depth, 0.012f);
                x += w;
            }
            m.Append(side, Vector3.zero, back ? new Vector3(0f, 180f, 0f) : Vector3.zero, Vector3.one);
        });

        /// <summary>윗단·아랫단 가로대 + 세로 기둥 (앞뒤 둘 다)</summary>
        public static Mesh Frame => L.Save("CounterFrame", m =>
        {
            var side = new LowPolyMesh();
            Board(side, new Vector3(0f, -0.155f, Front - 0.03f), new Vector2(8.96f, 0.11f), 0.035f, 0.014f);
            Board(side, new Vector3(0f, -0.93f, Front - 0.03f), new Vector2(8.96f, 0.13f), 0.045f, 0.016f);
            foreach (float x in new[] { -4.4f, -1.5f, 1.5f, 4.4f }) Board(side, new Vector3(x, -0.55f, Front - 0.03f), new Vector2(0.14f, 0.9f), 0.055f, 0.018f);
            m.Append(side, Vector3.zero, Vector3.zero, Vector3.one);
            m.Append(side, Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one);
        });

        /// <summary>기둥에 박은 못 머리</summary>
        public static Mesh Nails => L.Save("CounterNails", m =>
        {
            foreach (float x in new[] { -4.4f, -1.5f, 1.5f, 4.4f })
            foreach (float y in new[] { -0.36f, -0.8f })
                m.Sphere(new Vector3(x, y, Front - 0.086f), new Vector3(0.02f, 0.02f, 0.01f), 7, 4);
        });

        // ---- 천 ----
        /// <summary>윗단에 두른 짧은 천 (한 칸 0.37, 짝수·홀수 칸 따로). 아래가 둥글고 앞으로 살짝 부풂</summary>
        public static Mesh Cloth(bool odd) => L.Save(odd ? "CounterClothB" : "CounterClothA", m =>
        {
            const int count = 24, steps = 6;
            const float top = -0.085f, bottom = -0.235f, z = Front - 0.105f;
            float w = HalfWidth * 2f / count;
            for (int i = odd ? 1 : 0; i < count; i += 2)
            {
                int cell = i;
                Sheet(m, steps, 2, 0.008f, (k, j) =>
                {
                    float u = k / (float)steps, wave = Mathf.Sin(u * Mathf.PI), down = j * 0.5f;
                    return new Vector3(-HalfWidth + (cell + 0.01f + u * 0.98f) * w, Mathf.Lerp(top, bottom - 0.065f * wave, down), z - down * (0.012f + 0.035f * wave));
                });
            }
        });

        // ---- 반죽 자국 ----
        /// <summary>가판대 끝에 흘러내린 반죽 한 덩어리 (가운데 x 0, 윗면 y 0, 판자 끝 z 0). drops: 방울마다 (가운데 x, 반폭, 길이)</summary>
        public static Mesh Drip(int shape) => L.Save($"CounterDrip{shape}", m =>
        {
            Vector3[][] shapes =
            {
                new[] { new Vector3(-0.075f, 0.042f, 0.12f), new Vector3(0.03f, 0.05f, 0.05f), new Vector3(0.115f, 0.032f, 0.085f) },
                new[] { new Vector3(-0.03f, 0.036f, 0.07f), new Vector3(0.055f, 0.034f, 0.035f) },
                new[] { new Vector3(-0.13f, 0.04f, 0.06f), new Vector3(-0.03f, 0.046f, 0.15f), new Vector3(0.075f, 0.04f, 0.045f), new Vector3(0.155f, 0.03f, 0.1f) }
            };
            Vector3[] drops = shapes[shape];
            float x0 = drops[0].x - drops[0].y * 1.5f, x1 = drops[drops.Length - 1].x + drops[drops.Length - 1].y * 1.5f;
            const int columns = 26;
            float Length(float x) // 이 자리에서 흘러내린 길이
            {
                float y = 0.016f * Mathf.Sin(Mathf.InverseLerp(x0, x1, x) * Mathf.PI);
                foreach (Vector3 d in drops)
                {
                    float u = (x - d.x) / d.y;
                    if (Mathf.Abs(u) < 1f) y = Mathf.Max(y, d.z * Mathf.Sqrt(1f - u * u * u * u)); // 끝이 둥근 기둥
                }
                return y;
            }
            Sheet(m, columns, 5, 0.004f, (i, j) =>
            {
                float t = i / (float)columns, x = Mathf.Lerp(x0, x1, t), edge = Mathf.Sin(t * Mathf.PI), len = Length(x);
                float back = 0.03f + 0.06f * Mathf.Sqrt(Mathf.Max(0f, edge)) * (0.8f + 0.2f * Mathf.Sin(t * 14f)); // 윗면에 고인 자국
                switch (j)
                {
                    case 0: return new Vector3(x, 0.004f, back);
                    case 1: return new Vector3(x, 0.012f, back * 0.6f);
                    case 2: return new Vector3(x, 0.008f, -0.006f);
                    case 3: return new Vector3(x, -len * 0.4f, -0.014f);
                    case 4: return new Vector3(x, -len * 0.85f, -0.02f);
                    default: return new Vector3(x, -len, -0.007f);
                }
            });
        });

        // ---- 공구 걸이 (봉 가운데 기준) ----
        /// <summary>봉을 잡는 받침 두 개</summary>
        public static Mesh RailEnds => L.Save("CounterRailEnds", m =>
        {
            foreach (float x in new[] { -0.74f, 0.74f })
            {
                m.Box(new Vector3(x, 0f, 0.07f), new Vector3(0.05f, 0.05f, 0.16f));
                m.Box(new Vector3(x, 0f, 0.14f), new Vector3(0.09f, 0.13f, 0.03f));
            }
        });

        /// <summary>봉에 걸친 수건 (폭 0.42). stripe = 아래 줄무늬만</summary>
        public static Mesh Towel(bool stripe) => L.Save(stripe ? "CounterTowelStripe" : "CounterTowel", m =>
        {
            const float w = 0.42f;
            // 옆에서 본 윤곽: 봉 뒤 → 위 → 앞 → 아래로 (y, z)
            var front = new[] { new Vector2(-0.14f, 0.05f), new Vector2(0.008f, 0.042f), new Vector2(0.034f, 0.016f), new Vector2(0.036f, -0.012f), new Vector2(0.012f, -0.042f), new Vector2(-0.16f, -0.05f), new Vector2(-0.34f, -0.068f) };
            Vector3 P(float x, Vector2 p, float wave) => new Vector3(x, p.x, p.y - wave);
            const int folds = 6;
            if (stripe)
            {
                foreach (Vector2 band in new[] { new Vector2(-0.235f, -0.265f), new Vector2(-0.285f, -0.3f) })
                for (int k = 0; k < folds; k++)
                {
                    float x0 = (k / (float)folds - 0.5f) * w, x1 = ((k + 1) / (float)folds - 0.5f) * w, a = k % 2 == 0 ? 0f : 0.014f, b = k % 2 == 0 ? 0.014f : 0f;
                    float Z(float y) => Mathf.Lerp(-0.05f, -0.068f, (-0.16f - y) / 0.18f) - 0.003f;
                    m.DoubleQuad(P(x0, new Vector2(band.x, Z(band.x)), a), P(x1, new Vector2(band.x, Z(band.x)), b), P(x1, new Vector2(band.y, Z(band.y)), b), P(x0, new Vector2(band.y, Z(band.y)), a), Vector3.back);
                }
                return;
            }
            Sheet(m, folds, front.Length - 1, 0.01f, (k, i) => P((k / (float)folds - 0.5f) * w, front[i], i < 5 || k % 2 == 0 ? 0f : 0.014f)); // 아래로 갈수록 주름
        });

        /// <summary>S자 고리</summary>
        public static Mesh Hook => L.Save("CounterHook", m =>
        {
            m.Bar(new Vector3(0f, 0.03f, 0.02f), new Vector3(0f, 0.03f, -0.028f), 0.012f, 0.012f);
            m.Bar(new Vector3(0f, 0.034f, -0.028f), new Vector3(0f, -0.07f, -0.032f), 0.012f, 0.012f);
        });

        /// <summary>집게: 쇠 다리 두 개 (걸린 곳 y 0, 아래로)</summary>
        public static Mesh Tongs => L.Save("CounterTongs", m =>
        {
            foreach (int s in new[] { -1, 1 })
            {
                m.Bar(new Vector3(0.012f * s, 0f, 0f), new Vector3(0.05f * s, -0.2f, 0f), 0.026f, 0.012f, Vector3.back);
                m.Bar(new Vector3(0.05f * s, -0.2f, 0f), new Vector3(0.03f * s, -0.35f, 0f), 0.026f, 0.012f, Vector3.back);
                m.Sphere(new Vector3(0.028f * s, -0.365f, 0f), new Vector3(0.022f, 0.032f, 0.014f), 7, 4);
            }
            m.Sphere(Vector3.zero, new Vector3(0.026f, 0.022f, 0.016f), 7, 4);
        });

        /// <summary>집게 손잡이 고무</summary>
        public static Mesh TongsGrip => L.Save("CounterTongsGrip", m =>
        {
            foreach (int s in new[] { -1, 1 })
                m.Bar(new Vector3(0.024f * s, -0.06f, 0f), new Vector3(0.047f * s, -0.18f, 0f), 0.036f, 0.022f, Vector3.back);
        });

        /// <summary>기름솔·송곳의 나무 손잡이</summary>
        public static Mesh Handle => L.Save("CounterHandle", m =>
        {
            m.Loft(new[] { new Vector3(-0.2f, 0.017f, 0.014f), new Vector3(-0.12f, 0.024f, 0.018f), new Vector3(-0.03f, 0.018f, 0.014f), new Vector3(0.01f, 0.022f, 0.016f) }, 7, Vector3.zero);
        });

        /// <summary>기름솔의 털</summary>
        public static Mesh Bristles => L.Save("CounterBristles", m =>
            m.Loft(new[] { new Vector3(-0.345f, 0.056f, 0.02f), new Vector3(-0.27f, 0.047f, 0.02f), new Vector3(-0.235f, 0.042f, 0.018f) }, 8, Vector3.zero));

        /// <summary>기름솔 쇠테</summary>
        public static Mesh BrushBand => L.Save("CounterBrushBand", m =>
            m.Loft(new[] { new Vector3(-0.245f, 0.045f, 0.023f), new Vector3(-0.19f, 0.03f, 0.019f) }, 8, Vector3.zero));

        /// <summary>붕어빵 뒤집는 송곳의 쇠 부분</summary>
        public static Mesh Pick => L.Save("CounterPick", m =>
        {
            m.Bar(new Vector3(0f, -0.19f, 0f), new Vector3(0f, -0.35f, 0f), 0.012f, 0.012f);
            m.Bar(new Vector3(0f, -0.35f, 0f), new Vector3(0.028f, -0.385f, 0f), 0.012f, 0.012f);
        });

        /// <summary>국자</summary>
        public static Mesh Ladle => L.Save("CounterLadle", m =>
        {
            m.Bar(new Vector3(0f, 0.01f, 0f), new Vector3(0f, -0.29f, 0f), 0.022f, 0.012f, Vector3.back);
            m.Append(new LowPolyMesh().Loft(new[] { new Vector3(0f, 0.03f, 0.03f), new Vector3(0.018f, 0.052f, 0.052f), new Vector3(0.05f, 0.064f, 0.064f) }, 10, Vector3.zero, capTop: false, doubleSided: true),
                new Vector3(0f, -0.35f, 0.012f), new Vector3(-62f, 0f, 0f), Vector3.one);
        });

        // ---- 메뉴판 (아래 가운데 기준, 앞이 -Z) ----
        public const float MenuWidth = 1f, MenuHeight = 0.7f;

        public static Mesh MenuFrame => L.Save("CounterMenuFrame", m =>
        {
            const float b = 0.055f, w = MenuWidth, h = MenuHeight;
            Board(m, new Vector3(0f, h - b * 0.5f, 0.02f), new Vector2(w, b), 0.055f, 0.012f);
            Board(m, new Vector3(0f, b * 0.5f, 0.02f), new Vector2(w, b), 0.055f, 0.012f);
            foreach (int s in new[] { -1, 1 }) Board(m, new Vector3(s * (w - b) * 0.5f, h * 0.5f, 0.02f), new Vector2(b, h), 0.05f, 0.012f);
        });

        /// <summary>분필 글씨: 위에 별과 밑줄, 아래 rows줄은 메뉴 이름처럼 보이는 선. row 2(고구마)는 따로</summary>
        public static Mesh MenuChalk(bool sweetPotato) => L.Save(sweetPotato ? "CounterMenuChalkB" : "CounterMenuChalkA", m =>
        {
            void Line(float x0, float y0, float x1, float y1, float w = 0.016f) => m.Bar(new Vector3(x0, y0, 0f), new Vector3(x1, y1, 0f), w, 0.004f, Vector3.back);
            void Row(int row, float length)
            {
                float y = MenuRowY(row);
                float x = -0.13f;
                for (int i = 0; i < 4; i++) // 이름: 물결선
                {
                    float step = length / 4f;
                    Line(x, y + (i % 2 == 0 ? -0.016f : 0.016f), x + step, y + (i % 2 == 0 ? 0.016f : -0.016f), 0.02f);
                    x += step;
                }
                for (int i = 0; i < 3; i++) m.Box(new Vector3(0.24f + i * 0.055f, y, 0f), new Vector3(0.036f, 0.036f, 0.004f)); // 값: 네모 점
            }
            if (sweetPotato) { Row(2, 0.28f); return; }
            Row(0, 0.18f);
            Row(1, 0.27f);
            Line(-0.4f, 0.53f, 0.4f, 0.53f, 0.012f);
            foreach (float x in new[] { -0.32f, 0.32f }) // 제목 옆 별
            for (int i = 0; i < 3; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.034f;
                Line(x - d.x, 0.59f - d.y, x + d.x, 0.59f + d.y, 0.011f);
            }
        });

        public static float MenuRowY(int row) => 0.43f - row * 0.155f;

        // ---- 바닥에 둔 것 ----
        /// <summary>나무 상자 (0.62 × 0.36 × 0.34, 바닥 y 0)</summary>
        public static Mesh Crate => L.Save("CounterCrate", m =>
        {
            const float w = 0.62f, h = 0.36f, d = 0.34f, t = 0.025f;
            m.Box(new Vector3(0f, t * 0.5f, 0f), new Vector3(w, t, d));
            for (int i = 0; i < 3; i++)
            {
                float y = 0.065f + i * 0.118f;
                foreach (int s in new[] { -1, 1 })
                {
                    m.Box(new Vector3(0f, y, s * (d * 0.5f)), new Vector3(w, 0.095f, t));
                    m.Box(new Vector3(s * (w * 0.5f), y, 0f), new Vector3(t, 0.095f, d - 0.02f));
                }
            }
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                m.Box(new Vector3(sx * (w * 0.5f - 0.03f), h * 0.5f, sz * (d * 0.5f - 0.03f)), new Vector3(0.045f, h, 0.045f));
        });

        /// <summary>붕어빵 봉투 묶음 (상자에 꽂힌 종이봉투들, 바닥 y 0)</summary>
        public static Mesh PaperBags => L.Save("CounterPaperBags", m =>
        {
            var rnd = new System.Random(5);
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3(-0.24f + i * 0.06f, 0f, (float)rnd.NextDouble() * 0.04f - 0.02f);
                float h = 0.42f + (float)rnd.NextDouble() * 0.05f;
                var bag = new LowPolyMesh().TaperBox(Vector3.zero, new Vector2(0.034f, 0.2f), new Vector2(0.012f, 0.25f), h); // 위가 납작한 봉투
                for (int k = 0; k < 5; k++) bag.TaperBox(new Vector3(0f, h, -0.1f + k * 0.05f), new Vector2(0.012f, 0.05f), new Vector2(0.012f, 0.004f), 0.022f); // 톱니 모양 입구
                m.Append(bag, at, new Vector3(0f, 0f, (float)rnd.NextDouble() * 10f - 5f), Vector3.one);
            }
        });

        /// <summary>밀가루 포대 (바닥 y 0, 높이 약 0.6). 위를 묶어 오므림</summary>
        public static Mesh Sack => L.Save("CounterSack", m =>
        {
            m.Loft(new[]
            {
                new Vector3(0f, 0.19f, 0.135f), new Vector3(0.05f, 0.235f, 0.165f), new Vector3(0.2f, 0.245f, 0.175f), new Vector3(0.36f, 0.215f, 0.15f),
                new Vector3(0.45f, 0.12f, 0.085f), new Vector3(0.485f, 0.07f, 0.055f), new Vector3(0.55f, 0.125f, 0.08f), new Vector3(0.575f, 0.1f, 0.05f)
            }, 9, Vector3.zero, angleOffsetDeg: 12f);
        });

        /// <summary>포대를 묶은 끈</summary>
        public static Mesh SackTie => L.Save("CounterSackTie", m => m.Loft(new[] { new Vector3(0.468f, 0.088f, 0.07f), new Vector3(0.502f, 0.088f, 0.07f) }, 9, Vector3.zero));

        /// <summary>가스통 (바닥 y 0, 높이 0.62): 몸통 / 손잡이 고리와 밸브</summary>
        public static Mesh GasBody => L.Save("CounterGasBody", m => m.Loft(new[]
        {
            new Vector3(0f, 0.15f, 0.15f), new Vector3(0.03f, 0.17f, 0.17f), new Vector3(0.38f, 0.17f, 0.17f), new Vector3(0.45f, 0.13f, 0.13f), new Vector3(0.48f, 0.05f, 0.05f)
        }, 12, Vector3.zero));
        public static Mesh GasTop => L.Save("CounterGasTop", m =>
        {
            m.Loft(new[] { new Vector3(0.455f, 0.115f, 0.115f), new Vector3(0.6f, 0.115f, 0.115f) }, 12, Vector3.zero, false, false, doubleSided: true);
            m.Cylinder(new Vector3(0f, 0.53f, 0f), 0.03f, 0.12f, 8);
            m.Bar(new Vector3(-0.05f, 0.6f, 0f), new Vector3(0.05f, 0.6f, 0f), 0.03f, 0.03f);
        });

        /// <summary>팥 깡통 (바닥 y 0, 높이 0.34)과 띠</summary>
        public static Mesh Can => L.Save("CounterCan", m =>
        {
            m.Loft(new[] { new Vector3(0f, 0.13f, 0.13f), new Vector3(0.02f, 0.138f, 0.138f), new Vector3(0.32f, 0.138f, 0.138f), new Vector3(0.34f, 0.13f, 0.13f) }, 12, Vector3.zero);
        });
        public static Mesh CanLabel => L.Save("CounterCanLabel", m => m.Loft(new[] { new Vector3(0.07f, 0.1415f, 0.1415f), new Vector3(0.27f, 0.1415f, 0.1415f) }, 12, Vector3.zero, false, false));
    }
}
