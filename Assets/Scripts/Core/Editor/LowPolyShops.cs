using UnityEngine;
using P = BungeoppangSim.Core.EditorTools.StreetParts;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 건너편 1층 가게: 책방, 분식, 카페, 꽃집, 약국, 빨래방, 문 닫은 가게.
    /// 앞을 파내고 안쪽에 환한 벽과 물건을 놓아서 들여다보임. 포장마차에서 늘 보이는 높이라 가장 자세히 만듦
    /// </summary>
    internal static class LowPolyShops
    {
        public const float Height = 2.86f;      // 1층 높이 (위층이 시작하는 곳)
        private const float Open = 2f;          // 앞이 트인 높이. 그 위는 간판
        private const float Inside = 0.95f;     // 안쪽 깊이
        private const float Pier = 0.34f;       // 양옆 기둥 폭

        private static readonly string[] Goods = { "Red", "Yellow", "Green", "Blue", "Pink", "White" };

        // ---- 같이 쓰는 뼈대 ----
        /// <summary>벽·기둥·안쪽 벽. paint = 가게 앞을 칠한 색, glow = 안쪽 불빛</summary>
        private static void Shell(P t, Block b, string wall, string paint, string glow)
        {
            float z = b.front, a0 = b.x0 + Pier, a1 = b.x1 - Pier;
            t.Box(wall, b.x0, b.x1, 0f, Height, z + Inside, z + b.depth);
            t.Box(paint, b.x0, a0, 0f, Open, z, z + Inside);
            t.Box(paint, a1, b.x1, 0f, Open, z, z + Inside);
            t.Box(paint, b.x0, b.x1, Open, Height, z, z + Inside);
            foreach (float x in new[] { b.x0 + Pier * 0.5f, b.x1 - Pier * 0.5f }) // 기둥 받침과 머리
            {
                t.Box("Trim", x - 0.2f, x + 0.2f, 0f, 0.22f, z - 0.05f, z + 0.1f);
                t.Box("Trim", x - 0.2f, x + 0.2f, Open - 0.06f, Open + 0.06f, z - 0.05f, z + 0.1f);
            }
            t.Box("Dark", a0, a1, 0f, 0.1f, z - 0.04f, z + Inside);
            t.Box(glow, a0, a1, 0.1f, Open, z + Inside - 0.04f, z + Inside);
            t.Box(glow, a0, a0 + 0.03f, 0.1f, Open, z + 0.12f, z + Inside);
            t.Box(glow, a1 - 0.03f, a1, 0.1f, Open, z + 0.12f, z + Inside);
            t.Box("Trim", b.x0 - 0.04f, b.x1 + 0.04f, Height - 0.07f, Height + 0.06f, z - 0.12f, z + 0.1f); // 위층과 나누는 띠
        }

        /// <summary>진열창 틀 (유리는 없음: 안이 그대로 보임)</summary>
        private static void Glazing(P t, string paint, float x0, float x1, float z, int panes, float sill)
        {
            t.Box(paint, x0, x1, 0.1f, sill, z + 0.02f, z + 0.12f);
            t.Box("Trim", x0, x1, sill, sill + 0.05f, z - 0.03f, z + 0.14f);
            t.Box(paint, x0, x1, 1.52f, 1.57f, z + 0.03f, z + 0.1f);
            for (int i = 0; i <= panes; i++)
            {
                float x = Mathf.Lerp(x0 + 0.03f, x1 - 0.03f, i / (float)panes);
                t.Box(paint, x - 0.03f, x + 0.03f, sill, Open, z + 0.02f, z + 0.11f);
            }
        }

        private static void Door(P t, string paint, float x0, float z)
        {
            const float w = 0.95f;
            t.Box(paint, x0, x0 + 0.09f, 0.1f, Open, z + 0.02f, z + 0.12f);
            t.Box(paint, x0 + w - 0.09f, x0 + w, 0.1f, Open, z + 0.02f, z + 0.12f);
            t.Box(paint, x0, x0 + w, 1.78f, Open, z + 0.02f, z + 0.12f);
            t.Box(paint, x0, x0 + w, 0.1f, 0.5f, z + 0.04f, z + 0.1f);
            t.Box("Metal", x0 + 0.14f, x0 + 0.18f, 0.75f, 1.15f, z - 0.03f, z + 0.02f);
            t.Box("Trim", x0 + 0.4f, x0 + 0.62f, 1.25f, 1.4f, z + 0.02f, z + 0.04f); // 영업 중 팻말
        }

        /// <summary>줄무늬 차양</summary>
        private static void Awning(P t, string colour, float x0, float x1, float z, int stripes, float reach = 0.55f)
        {
            for (int i = 0; i < stripes; i++)
            {
                float a = Mathf.Lerp(x0, x1, i / (float)stripes), c = Mathf.Lerp(x0, x1, (i + 1f) / stripes);
                LowPolyMesh m = t[i % 2 == 0 ? colour : "Stripe"];
                Vector3 top0 = P.At(a, Open + 0.04f, z - 0.02f), top1 = P.At(c, Open + 0.04f, z - 0.02f);
                Vector3 low1 = P.At(c, Open - 0.2f, z - reach), low0 = P.At(a, Open - 0.2f, z - reach);
                m.DoubleQuad(top0, top1, low1, low0, Vector3.up);
                Vector3 mid = (low0 + low1) * 0.5f + Vector3.down * 0.15f;
                m.DoubleQuad(low0, low1, low1 + Vector3.down * 0.09f, mid, Vector3.back);
                m.Tri(low0, mid, low0 + Vector3.down * 0.09f, Vector3.back);
            }
        }

        /// <summary>가로 간판: 테두리 있는 판과 글자</summary>
        private static void Sign(P t, Block b, string word, string panel, string letter, float width)
        {
            float x = b.X, z = b.front, y = (Open + Height) * 0.5f + 0.02f;
            t.Box("Trim", x - width * 0.5f - 0.05f, x + width * 0.5f + 0.05f, y - 0.36f, y + 0.36f, z - 0.09f, z);
            t.Box(panel, x - width * 0.5f, x + width * 0.5f, y - 0.31f, y + 0.31f, z - 0.13f, z - 0.05f);
            LowPolyHangul.Word(t[letter], word, P.At(x, y, z - 0.15f), 0.46f);
        }

        private static void Pendant(P t, float x, float z, float y = 1.55f)
        {
            t.Bar("Dark", P.At(x, Open, z), P.At(x, y, z), 0.02f);
            t.Tube("Dark", x, y - 0.02f, y + 0.09f, z, 0.13f, 0.03f, 8);
            t.Ball("Bulb", x, y - 0.05f, z, 0.07f);
        }

        /// <summary>발밑 화분</summary>
        private static void Pot(P t, float x, float z, float size, string flower = null)
        {
            t.Tube("Terracotta", x, 0f, 0.3f * size, z, 0.12f * size, 0.17f * size);
            t.Ball("Leaf", x, 0.48f * size, z, 0.24f * size, 7, 4);
            t.Ball("Leaf", x + 0.1f * size, 0.62f * size, z, 0.16f * size);
            if (flower == null) return;
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.3f;
                t.Ball(flower, x + Mathf.Cos(a) * 0.17f * size, (0.5f + 0.05f * (i % 3)) * size, z - 0.14f * size + Mathf.Sin(a) * 0.06f, 0.055f * size, 5, 3);
            }
        }

        // 책방 간판: 동그란 판에 쌓은 책
        private static void BookSign(P t, float x, float y, float z)
        {
            t.Disc("SignWood", x, y, z - 0.2f, 0.36f, 0.12f, 16);
            string[] colours = { "Red", "Letter", "Green" };
            float[] shift = { 0f, 0.035f, -0.02f };
            for (int i = 0; i < 3; i++)
            {
                float bx = x + shift[i], y0 = y - 0.17f + i * 0.115f;
                t.Box(colours[i], bx - 0.19f, bx + 0.19f, y0, y0 + 0.095f, z - 0.3f, z - 0.25f);
                t.Box("SignWood", bx - 0.13f, bx - 0.1f, y0, y0 + 0.095f, z - 0.31f, z - 0.29f);
            }
        }

        // 카페 간판: 동그란 판에 커피 잔
        private static void CupSign(P t, float cx, float cy, float z)
        {
            t.Disc("SignBrown", cx, cy, z - 0.2f, 0.36f, 0.12f, 16);
            t.Tube("Letter", cx - 0.03f, cy - 0.16f, cy + 0.08f, z - 0.27f, 0.1f, 0.15f, 8);
            t.Box("Letter", cx + 0.11f, cx + 0.2f, cy - 0.06f, cy + 0.05f, z - 0.3f, z - 0.26f);
            foreach (float s in new[] { -0.08f, 0.02f }) t.Box("Letter", cx + s - 0.012f, cx + s + 0.012f, cy + 0.13f, cy + 0.23f, z - 0.3f, z - 0.27f);
        }

        // ---- 가게 ----
        /// <summary>책방: 천장까지 책장, 문 앞 책 매대. word를 주면 다른 이름의 가게로</summary>
        public static void Books(P t, Block b, string wall, string word)
        {
            Shell(t, b, wall, "PaintGreen", "GlowWarm");
            float z = b.front, a0 = b.x0 + Pier, a1 = b.x1 - Pier;
            Door(t, "PaintGreen", a0, z);
            Glazing(t, "PaintGreen", a0 + 0.95f, a1, z, 4, 0.5f);
            var rnd = new System.Random(5);
            for (int row = 0; row < 4; row++)
            {
                float y = 0.36f + row * 0.36f;
                t.Box("Wood", a0, a1, y - 0.04f, y, z + 0.62f, z + Inside);
                for (float x = a0 + 0.06f; x < a1 - 0.12f;)
                {
                    float w = 0.05f + (float)rnd.NextDouble() * 0.05f, h = 0.2f + (float)rnd.NextDouble() * 0.09f;
                    if (rnd.Next(9) > 0) t.Box(Goods[rnd.Next(Goods.Length)], x, x + w, y, y + h, z + 0.68f, z + 0.86f);
                    x += w + 0.012f;
                }
            }
            for (int i = 1; i < 4; i++) t.Box("Wood", Mathf.Lerp(a0, a1, i / 4f) - 0.03f, Mathf.Lerp(a0, a1, i / 4f) + 0.03f, 0.1f, Open, z + 0.6f, z + Inside);
            // 창가에 세워 둔 책
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Lerp(a0 + 1.25f, a1 - 0.3f, i / 5f);
                t.Box(Goods[(i * 5 + 1) % 6], x - 0.11f, x + 0.11f, 0.56f, 0.86f, z + 0.2f, z + 0.24f);
                t.Box("White", x - 0.06f, x + 0.06f, 0.72f, 0.78f, z + 0.19f, z + 0.2f);
            }
            Pendant(t, b.X - 0.6f, z + 0.35f);
            Pendant(t, b.X + 1.3f, z + 0.35f);
            // 문 앞 매대
            float s = b.X + 1.1f;
            t.Box("Wood", s - 0.75f, s + 0.75f, 0.42f, 0.5f, z - 0.62f, z - 0.16f);
            foreach (float x in new[] { s - 0.68f, s + 0.68f }) t.Box("Wood", x - 0.04f, x + 0.04f, 0f, 0.42f, z - 0.58f, z - 0.2f);
            for (int i = 0; i < 5; i++)
            for (int k = 0; k <= (i * 2) % 3; k++)
                t.Box(Goods[(i + k * 2) % 6], s - 0.66f + i * 0.28f, s - 0.44f + i * 0.28f, 0.5f + k * 0.06f, 0.555f + k * 0.06f, z - 0.52f, z - 0.24f);
            Awning(t, "AwningGreen", b.x0 + 0.1f, b.x1 - 0.1f, z, 11, 0.5f);
            Sign(t, b, word, "SignWood", "Letter", 2.4f);
            BookSign(t, b.x0 + 0.42f, 3.36f, z);
        }

        /// <summary>분식: 앞이 트인 가게, 떡볶이 판과 어묵 통</summary>
        public static void Snacks(P t, Block b, string wall)
        {
            Shell(t, b, wall, "PaintRed", "GlowWarm");
            float z = b.front, a0 = b.x0 + Pier, a1 = b.x1 - Pier, c1 = a1 - 1.25f;
            // 앞 조리대
            t.Box("Stripe", a0, c1, 0.1f, 0.86f, z - 0.12f, z + 0.4f);
            t.Box("AwningRed", a0, c1, 0.3f, 0.62f, z - 0.135f, z - 0.1f);
            t.Box("Metal", a0 - 0.02f, c1 + 0.04f, 0.86f, 0.92f, z - 0.2f, z + 0.44f);
            // 떡볶이
            float p = a0 + 0.62f;
            t.Box("Metal", p - 0.46f, p + 0.46f, 0.92f, 1f, z - 0.14f, z + 0.36f);
            t.Box("Red", p - 0.42f, p + 0.42f, 0.98f, 1.02f, z - 0.1f, z + 0.32f);
            for (int i = 0; i < 11; i++)
            {
                float x = p - 0.34f + (i % 6) * 0.135f, dz = z - 0.03f + (i / 6) * 0.2f, turn = i * 0.9f;
                var d = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 0.06f;
                t["White"].Bar(P.At(x, 1.05f, dz) - d, P.At(x, 1.05f, dz) + d, 0.055f, 0.055f);
            }
            // 어묵
            float o = p + 1.02f;
            t.Box("Metal", o - 0.36f, o + 0.36f, 0.92f, 1.12f, z - 0.1f, z + 0.34f);
            t.Box("Yellow", o - 0.32f, o + 0.32f, 1.1f, 1.13f, z - 0.06f, z + 0.3f);
            for (int i = 0; i < 6; i++)
            {
                float x = o - 0.26f + i * 0.105f;
                t.Bar("Wood", P.At(x, 1.1f, z + 0.05f), P.At(x + 0.03f, 1.48f, z - 0.02f), 0.018f);
                t.Box("Skewer", x - 0.03f, x + 0.05f, 1.14f, 1.28f, z + 0.01f, z + 0.05f);
            }
            // 튀김
            float f = o + 0.86f;
            t.Box("Metal", f - 0.36f, f + 0.36f, 0.92f, 0.96f, z - 0.12f, z + 0.34f);
            for (int i = 0; i < 12; i++) t.Ball("Skewer", f - 0.27f + (i % 4) * 0.18f, 1f + (i / 8) * 0.06f, z - 0.02f + (i / 4 % 2) * 0.18f, 0.09f, 6, 3);
            // 안쪽: 차림표, 그릇장, 불
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Lerp(a0 + 0.35f, c1 - 0.1f, i / 5f);
                t.Box("White", x - 0.13f, x + 0.13f, 1.18f, 1.72f, z + Inside - 0.09f, z + Inside - 0.05f);
                for (int k = 0; k < 3; k++) t.Box(k == 0 ? "Red" : "Dark", x - 0.05f, x + 0.05f, 1.56f - k * 0.13f, 1.64f - k * 0.13f, z + Inside - 0.1f, z + Inside - 0.08f);
            }
            for (int i = 0; i < 3; i++) Pendant(t, Mathf.Lerp(a0 + 0.6f, c1 - 0.5f, i / 2f), z + 0.3f, 1.62f);
            // 드나드는 쪽: 안에 놓인 탁자, 앞에 동그란 의자
            t.Box("Wood", c1 + 0.35f, a1 - 0.12f, 0.62f, 0.68f, z + 0.4f, z + 0.85f);
            t.Box("Dark", c1 + 0.62f, c1 + 0.7f, 0.1f, 0.62f, z + 0.58f, z + 0.66f);
            foreach (float x in new[] { a0 + 0.5f, a0 + 1.5f, a0 + 2.45f })
            {
                t.Tube("Red", x, 0.46f, 0.54f, z - 0.55f, 0.17f, 0.17f, 10);
                t.Tube("Metal", x, 0f, 0.46f, z - 0.55f, 0.06f, 0.04f, 6);
            }
            // 빨간 등
            foreach (float x in new[] { b.x0 + 0.17f, b.x1 - 0.17f })
            {
                t["Lantern"].Loft(new[] { new Vector3(1.38f, 0.06f, 0.06f), new Vector3(1.46f, 0.14f, 0.14f), new Vector3(1.62f, 0.16f, 0.16f), new Vector3(1.78f, 0.14f, 0.14f), new Vector3(1.86f, 0.06f, 0.06f) }, 8, P.At(x, 0f, z - 0.24f));
                t.Tube("Dark", x, 1.86f, 1.94f, z - 0.24f, 0.07f, 0.05f);
            }
            Awning(t, "AwningRed", b.x0 + 0.4f, b.x1 - 0.4f, z, 11);
            Sign(t, b, "분식", "SignRed", "Letter", 2.4f);
        }

        /// <summary>카페: 큰 창 안에 탁자와 커피 기계</summary>
        public static void Cafe(P t, Block b, string wall)
        {
            Shell(t, b, wall, "PaintBrown", "GlowWarm");
            float z = b.front, a0 = b.x0 + Pier, a1 = b.x1 - Pier, d = b.X - 0.475f;
            Glazing(t, "PaintBrown", a0, d, z, 2, 0.42f);
            Door(t, "PaintBrown", d, z);
            Glazing(t, "PaintBrown", d + 0.95f, a1, z, 2, 0.42f);
            // 오른쪽: 계산대와 커피 기계, 칠판 차림표
            t.Box("Wood", d + 1.3f, a1 - 0.1f, 0.1f, 0.92f, z + 0.5f, z + 0.8f);
            t.Box("White", d + 1.25f, a1 - 0.05f, 0.92f, 0.97f, z + 0.46f, z + 0.84f);
            t.Box("Metal", a1 - 1.05f, a1 - 0.4f, 0.97f, 1.32f, z + 0.52f, z + 0.8f);
            t.Box("Dark", a1 - 0.97f, a1 - 0.48f, 1.02f, 1.15f, z + 0.5f, z + 0.53f);
            for (int i = 0; i < 3; i++) t.Tube("White", a1 - 0.92f + i * 0.2f, 1.32f, 1.4f, z + 0.66f, 0.04f, 0.055f);
            t.Box("Dark", d + 1.3f, d + 2.1f, 1.3f, 1.78f, z + Inside - 0.09f, z + Inside - 0.05f);
            for (int i = 0; i < 4; i++) t.Box("White", d + 1.38f, d + 1.38f + 0.35f + 0.1f * (i % 2), 1.38f + i * 0.09f, 1.41f + i * 0.09f, z + Inside - 0.1f, z + Inside - 0.08f);
            // 왼쪽: 창가 탁자 둘
            foreach (float x in new[] { a0 + 0.62f, a0 + 1.72f })
            {
                t.Tube("Wood", x, 0.74f, 0.79f, z + 0.42f, 0.27f, 0.27f, 10);
                t.Tube("Dark", x, 0.1f, 0.74f, z + 0.42f, 0.04f, 0.04f, 6);
                t.Tube("White", x - 0.08f, 0.79f, 0.87f, z + 0.36f, 0.035f, 0.05f);
                foreach (float s in new[] { -1f, 1f })
                {
                    float cx = x + s * 0.4f;
                    t.Box("Green", cx - 0.13f, cx + 0.13f, 0.46f, 0.52f, z + 0.3f, z + 0.56f);
                    t.Box("Green", cx + s * 0.1f - 0.02f, cx + s * 0.1f + 0.02f, 0.52f, 0.95f, z + 0.3f, z + 0.56f);
                }
                Pendant(t, x, z + 0.42f, 1.42f);
            }
            Pendant(t, a1 - 1.2f, z + 0.4f, 1.6f);
            // 밖: 화분과 세워 둔 칠판
            Pot(t, b.x0 + 0.3f, z - 0.32f, 1.15f);
            Pot(t, b.x1 - 0.3f, z - 0.32f, 1.15f);
            float s0 = d + 1.5f;
            t["Wood"].Bar(P.At(s0, 0f, z - 0.62f), P.At(s0, 0.8f, z - 0.45f), 0.52f, 0.05f, Vector3.back);
            t["Dark"].Bar(P.At(s0, 0.1f, z - 0.63f), P.At(s0, 0.74f, z - 0.495f), 0.42f, 0.05f, Vector3.back);
            Awning(t, "AwningNavy", a0 - 0.05f, d, z, 7, 0.45f);
            Awning(t, "AwningNavy", d + 0.95f, a1 + 0.05f, z, 7, 0.45f);
            Sign(t, b, "카페", "SignBrown", "Letter", 2.2f);
            CupSign(t, b.x1 - 0.42f, 3.36f, z);
        }

        /// <summary>꽃집: 가게 앞 계단 매대에 꽃 가득</summary>
        public static void Flowers(P t, Block b, string wall)
        {
            Shell(t, b, wall, "PaintSage", "GlowPink");
            float z = b.front, a0 = b.x0 + Pier, a1 = b.x1 - Pier, d = a1 - 0.95f;
            Glazing(t, "PaintSage", a0, d, z, 3, 0.34f);
            Door(t, "PaintSage", d, z);
            var rnd = new System.Random(8);
            void Bunch(float x, float y, float dz, float size)
            {
                t.Tube("Metal", x, y, y + 0.2f * size, z + dz, 0.09f * size, 0.13f * size);
                t.Ball("Leaf", x, y + 0.27f * size, z + dz, 0.15f * size);
                string c = new[] { "Pink", "Red", "Yellow", "White", "Violet" }[rnd.Next(5)];
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 0.9f + (float)rnd.NextDouble();
                    float r = i == 0 ? 0f : 0.12f * size;
                    t.Ball(c, x + Mathf.Cos(a) * r, y + (0.38f + 0.05f * (i % 3)) * size, z + dz + Mathf.Sin(a) * r * 0.7f, 0.065f * size, 5, 3);
                }
            }
            // 안쪽 선반 두 단
            for (int row = 0; row < 2; row++)
            {
                float y = 0.62f + row * 0.55f;
                t.Box("Wood", a0 + 0.05f, d - 0.1f, y - 0.05f, y, z + 0.55f, z + 0.9f);
                for (int i = 0; i < 7; i++) Bunch(Mathf.Lerp(a0 + 0.3f, d - 0.35f, i / 6f), y, 0.72f, 0.85f);
            }
            // 앞 계단 매대 세 단
            for (int row = 0; row < 3; row++)
            {
                float y = 0.14f + row * 0.17f, dz = -0.72f + row * 0.24f;
                t.Box("Wood", a0, d - 0.1f, 0f, y, z + dz - 0.12f, z + dz + 0.12f);
                for (int i = 0; i < 9; i++) Bunch(Mathf.Lerp(a0 + 0.2f, d - 0.3f, (i + (row % 2) * 0.5f) / 9f), y, dz, 0.95f);
            }
            // 천장에 매단 덩굴
            foreach (float x in new[] { a0 + 0.55f, a0 + 1.9f, d - 0.5f })
            {
                t.Bar("Dark", P.At(x, Open, z + 0.35f), P.At(x, 1.72f, z + 0.35f), 0.015f);
                t.Ball("Leaf", x, 1.66f, z + 0.35f, 0.17f, 7, 4);
                t.Ball("Leaf", x + 0.09f, 1.5f, z + 0.33f, 0.09f);
                t.Ball("Leaf", x - 0.08f, 1.46f, z + 0.35f, 0.08f);
            }
            Pot(t, b.x1 - 0.2f, z - 0.35f, 1.3f, "Yellow");
            Awning(t, "AwningPink", b.x0 + 0.1f, b.x1 - 0.1f, z, 11, 0.42f);
            Sign(t, b, "꽃집", "SignGreen", "LetterPink", 2.4f);
        }

        /// <summary>약국: 흰 불빛, 약 상자가 줄지은 선반</summary>
        public static void Pharmacy(P t, Block b, string wall)
        {
            Shell(t, b, wall, "PaintWhite", "GlowCool");
            float z = b.front, a0 = b.x0 + Pier, a1 = b.x1 - Pier;
            Door(t, "Metal", a0, z);
            Glazing(t, "Metal", a0 + 0.95f, a1, z, 3, 0.3f);
            string[] boxes = { "White", "Green", "Blue", "White", "Yellow", "Red" };
            var rnd = new System.Random(3);
            for (int row = 0; row < 4; row++)
            {
                float y = 0.5f + row * 0.34f;
                t.Box("PaintWhite", a0 + 0.1f, a1 - 0.1f, y - 0.035f, y, z + 0.66f, z + 0.92f);
                for (float x = a0 + 0.2f; x < a1 - 0.35f;)
                {
                    float w = 0.12f + (float)rnd.NextDouble() * 0.1f, h = 0.12f + (float)rnd.NextDouble() * 0.12f;
                    t.Box(boxes[rnd.Next(boxes.Length)], x, x + w, y, y + h, z + 0.7f, z + 0.84f);
                    x += w + 0.04f;
                }
            }
            t.Box("PaintWhite", b.X - 0.3f, a1 - 0.3f, 0.1f, 0.88f, z + 0.34f, z + 0.56f);
            t.Box("SignGreen", b.X - 0.3f, a1 - 0.3f, 0.62f, 0.7f, z + 0.325f, z + 0.345f);
            Cross(t, a1 - 0.55f, 1.2f, z + 0.13f, 0.17f);
            t.Box("PaintWhite", b.x0 + 0.05f, b.x1 - 0.05f, Open - 0.05f, Open + 0.03f, z - 0.4f, z); // 얇은 처마
            Sign(t, b, "약국", "SignWhite", "LetterGreen", 2.6f);
            t.Box("PaintWhite", b.x1 - 0.72f, b.x1, 3.06f, 3.78f, z - 0.2f, z);
            Cross(t, b.x1 - 0.36f, 3.42f, z - 0.2f, 0.32f);
        }

        /// <summary>초록 십자 (약국)</summary>
        private static void Cross(P t, float x, float y, float z, float r)
        {
            t.Box("LetterGreen", x - r, x + r, y - r * 0.36f, y + r * 0.36f, z - 0.05f, z);
            t.Box("LetterGreen", x - r * 0.36f, x + r * 0.36f, y - r, y + r, z - 0.052f, z);
        }

        /// <summary>빨래방: 동그란 문이 달린 세탁기 두 줄</summary>
        public static void Laundry(P t, Block b, string wall, string word)
        {
            Shell(t, b, wall, "PaintBlue", "GlowCool");
            float z = b.front, a0 = b.x0 + Pier, a1 = b.x1 - Pier, d = a1 - 0.95f;
            Glazing(t, "PaintBlue", a0, d, z, 3, 0.24f);
            Door(t, "PaintBlue", d, z);
            for (int row = 0; row < 2; row++)
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(a0 + 0.45f, a1 - 0.45f, i / 4f), y = 0.1f + row * 0.84f, f = z + 0.5f;
                t.Box("White", x - 0.4f, x + 0.4f, y, y + 0.8f, f, z + 0.9f);
                t.Disc("Metal", x, y + 0.36f, f, 0.27f, 0.06f, 14);
                t.Disc((i + row) % 3 == 0 ? "Blue" : "Dark", x, y + 0.36f, f - 0.02f, 0.21f, 0.06f, 14);
                if ((i + row) % 3 == 0) // 돌아가는 빨래
                {
                    t.Ball("Pink", x - 0.06f, y + 0.3f, f - 0.04f, 0.09f);
                    t.Ball("Yellow", x + 0.08f, y + 0.38f, f - 0.04f, 0.08f);
                }
                t.Box("Dark", x - 0.3f, x + 0.05f, y + 0.68f, y + 0.75f, f - 0.02f, f);
                t.Box("LetterGreen", x + 0.18f, x + 0.24f, y + 0.69f, y + 0.74f, f - 0.02f, f);
            }
            // 빨래 바구니와 긴 의자
            t.Tube("Yellow", a0 + 0.6f, 0.1f, 0.4f, z + 0.28f, 0.16f, 0.2f, 10);
            t.Ball("White", a0 + 0.55f, 0.42f, z + 0.28f, 0.12f);
            t.Ball("Pink", a0 + 0.68f, 0.42f, z + 0.27f, 0.1f);
            t.Box("Wood", b.X - 0.1f, b.X + 1f, 0.42f, 0.48f, z - 0.5f, z - 0.2f);
            foreach (float x in new[] { b.X, b.X + 0.9f }) t.Box("Dark", x - 0.03f, x + 0.03f, 0f, 0.42f, z - 0.46f, z - 0.24f);
            Awning(t, "AwningNavy", b.x0 + 0.1f, b.x1 - 0.1f, z, 11, 0.4f);
            Sign(t, b, word, "SignBlue", "Letter", 2.8f);
        }

        /// <summary>문 닫은 가게: 셔터를 내리고 간판 불을 끔</summary>
        public static void Closed(P t, Block b, string wall, string word)
        {
            float z = b.front, a0 = b.x0 + Pier, a1 = b.x1 - Pier;
            t.Box(wall, b.x0, b.x1, 0f, Height, z + 0.2f, z + b.depth);
            t.Box(wall, b.x0, a0, 0f, Open, z, z + 0.2f);
            t.Box(wall, a1, b.x1, 0f, Open, z, z + 0.2f);
            t.Box(wall, b.x0, b.x1, Open, Height, z, z + 0.2f);
            t.Box("Shutter", a0, a1, 0f, Open, z + 0.12f, z + 0.2f);
            for (int i = 0; i < 13; i++) t.Box("Shutter", a0, a1, 0.06f + i * 0.15f, 0.13f + i * 0.15f, z + 0.09f, z + 0.13f);
            t.Box("Metal", b.X - 0.1f, b.X + 0.1f, 0.06f, 0.12f, z + 0.05f, z + 0.1f);
            t.Box("Trim", b.x0 - 0.04f, b.x1 + 0.04f, Height - 0.07f, Height + 0.06f, z - 0.1f, z + 0.1f);
            Sign(t, b, word, "SignOff", "Trim", 2.2f);
        }
    }
}
