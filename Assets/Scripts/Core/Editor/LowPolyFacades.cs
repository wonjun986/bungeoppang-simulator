using UnityEngine;
using P = BungeoppangSim.Core.EditorTools.StreetParts;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>건너편 건물의 위층: 벽·창·발코니·지붕을 건물마다 다르게. 창 몇 개는 불이 꺼지고, 커튼·사람·고양이·화분 그림자가 보임</summary>
    internal static class LowPolyFacades
    {
        public const float FloorHeight = 1.85f;
        private const float First = LowPolyShops.Height;

        // ---- 같이 쓰는 것 ----
        private static void Wall(P t, Block b, string wall) => t.Box(wall, b.x0, b.x1, First, b.Top, b.front, b.front + b.depth);

        /// <summary>창 하나 (y = 창 가운데)</summary>
        private static void Window(P t, System.Random rnd, float x, float y, float z, float w = 0.86f, float h = 1.12f, string frame = "Trim")
        {
            int mood = rnd.Next(10);
            string pane = mood < 3 ? "Off" : mood < 5 ? "LitCool" : "Lit";
            float x0 = x - w * 0.5f, x1 = x + w * 0.5f, y0 = y - h * 0.5f, y1 = y + h * 0.5f;
            t.Box(pane, x0, x1, y0, y1, z - 0.03f, z + 0.02f);
            const float f = 0.05f;
            t.Box(frame, x0 - f, x0 + 0.01f, y0, y1, z - 0.08f, z);
            t.Box(frame, x1 - 0.01f, x1 + f, y0, y1, z - 0.08f, z);
            t.Box(frame, x0 - f, x1 + f, y1 - 0.01f, y1 + f, z - 0.08f, z);
            t.Box(frame, x0 - f * 2f, x1 + f * 2f, y0 - f, y0 + 0.01f, z - 0.15f, z);
            t.Box(frame, x - 0.018f, x + 0.018f, y0, y1, z - 0.06f, z);
            t.Box(frame, x0, x1, y0 + h * 0.66f, y0 + h * 0.66f + 0.035f, z - 0.06f, z);
            if (pane == "Off") return;
            float g0 = z - 0.045f, g1 = z - 0.03f; // 유리 바로 앞 (창살보다 안쪽)
            switch (rnd.Next(7))
            {
                case 0: case 1: // 커튼
                    t.Box("Curtain", x0, x0 + w * 0.2f, y0, y1, g0, g1);
                    t.Box("Curtain", x1 - w * 0.2f, x1, y0, y1, g0, g1);
                    t.Box("Curtain", x0, x1, y1 - 0.12f, y1, g0, g1);
                    break;
                case 2: // 창가에 선 사람
                    float px = x + w * 0.2f;
                    t.Disc("Shade", px, y0 + 0.66f, g0, 0.105f, 0.02f, 10);
                    t.Box("Shade", px - 0.04f, px + 0.04f, y0 + 0.48f, y0 + 0.6f, g0, g1);
                    t["Shade"].TaperBox(P.At(px, y0, (g0 + g1) * 0.5f), new Vector2(0.36f, g1 - g0), new Vector2(0.34f, g1 - g0), 0.4f);
                    t["Shade"].TaperBox(P.At(px, y0 + 0.4f, (g0 + g1) * 0.5f), new Vector2(0.34f, g1 - g0), new Vector2(0.1f, g1 - g0), 0.1f);
                    break;
                case 3: // 고양이
                    t.Disc("Shade", x - w * 0.2f, y0 + 0.13f, g0, 0.12f, 0.02f, 9);
                    t.Disc("Shade", x - w * 0.2f, y0 + 0.29f, g0, 0.08f, 0.02f, 8);
                    foreach (float s in new[] { -1f, 1f }) t.Box("Shade", x - w * 0.2f + s * 0.05f - 0.02f, x - w * 0.2f + s * 0.05f + 0.02f, y0 + 0.33f, y0 + 0.41f, g0, g1);
                    break;
                case 4: // 화분
                    t.Box("Terracotta", x + 0.12f, x + 0.28f, y0, y0 + 0.13f, g0, g1);
                    for (int i = -2; i <= 2; i++) // 부채꼴로 뻗은 잎
                        t["Leaf"].Bar(P.At(x + 0.2f, y0 + 0.11f, g1 - 0.007f), P.At(x + 0.2f + i * 0.075f, y0 + 0.42f - Mathf.Abs(i) * 0.05f, g1 - 0.007f), 0.045f, 0.014f, Vector3.forward);
                    break;
                case 5: // 블라인드
                    for (int i = 0; i < 4; i++) t.Box("Curtain", x0, x1, y1 - 0.1f - i * 0.1f, y1 - 0.04f - i * 0.1f, g0, g1);
                    break;
            }
        }

        private delegate void Cell(int floor, int col, float x, float y);

        /// <summary>창 자리마다 부름 (y = 창 가운데)</summary>
        private static void Grid(Block b, int cols, Cell visit, float margin = 0.35f)
        {
            float w = (b.x1 - b.x0 - margin * 2f) / cols;
            for (int f = 0; f < b.floors; f++)
            for (int c = 0; c < cols; c++)
                visit(f, c, b.x0 + margin + (c + 0.5f) * w, First + f * FloorHeight + 1f);
        }

        /// <summary>에어컨 실외기</summary>
        private static void AirCon(P t, float x, float y, float z)
        {
            t.Box("PaintWhite", x - 0.27f, x + 0.27f, y, y + 0.4f, z - 0.32f, z - 0.06f);
            t.Disc("Dark", x - 0.06f, y + 0.2f, z - 0.32f, 0.15f, 0.02f, 10);
            t.Box("Metal", x - 0.3f, x + 0.3f, y - 0.05f, y, z - 0.34f, z);
        }

        /// <summary>빗물 관</summary>
        private static void Pipe(P t, float x, float top, float z)
        {
            t.Box("Metal", x - 0.045f, x + 0.045f, 0.1f, top, z - 0.11f, z - 0.02f);
            for (float y = 1.2f; y < top; y += 1.6f) t.Box("Metal", x - 0.07f, x + 0.07f, y, y + 0.06f, z - 0.13f, z);
        }

        /// <summary>옥상 난간벽</summary>
        private static void Parapet(P t, Block b, string wall, float height = 0.45f)
        {
            float y0 = b.Top, y1 = y0 + height, z0 = b.front, z1 = b.front + b.depth;
            t.Box(wall, b.x0, b.x1, y0, y1, z0, z0 + 0.16f);
            t.Box(wall, b.x0, b.x1, y0, y1, z1 - 0.16f, z1);
            t.Box(wall, b.x0, b.x0 + 0.16f, y0, y1, z0, z1);
            t.Box(wall, b.x1 - 0.16f, b.x1, y0, y1, z0, z1);
            t.Box("Trim", b.x0 - 0.08f, b.x1 + 0.08f, y1, y1 + 0.08f, z0 - 0.1f, z0 + 0.2f);
        }

        private static void Antenna(P t, float x, float y, float z)
        {
            t.Bar("Metal", P.At(x, y, z), P.At(x, y + 1.3f, z), 0.04f);
            for (int i = 0; i < 4; i++) t.Bar("Metal", P.At(x - 0.36f + i * 0.05f, y + 0.8f + i * 0.14f, z), P.At(x + 0.36f - i * 0.05f, y + 0.8f + i * 0.14f, z), 0.025f);
        }

        /// <summary>노란 물탱크</summary>
        private static void WaterTank(P t, float x, float y, float z)
        {
            t.Box("Metal", x - 0.6f, x + 0.6f, y, y + 0.3f, z - 0.6f, z + 0.6f);
            t.Tube("Tank", x, y + 0.3f, y + 1.3f, z, 0.62f, 0.55f, 10);
            t.Tube("Tank", x, y + 1.3f, y + 1.45f, z, 0.55f, 0.18f, 10);
        }

        /// <summary>빨랫줄 (x0~x1)</summary>
        private static void Washing(P t, float x0, float x1, float y, float z)
        {
            t.Bar("Dark", P.At(x0, y, z), P.At(x1, y, z), 0.015f);
            string[] cloth = { "Red", "White", "Blue", "Yellow" };
            int n = Mathf.Max(2, Mathf.FloorToInt((x1 - x0) / 0.42f));
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0, x1, (i + 0.5f) / n), w = i % 2 == 0 ? 0.15f : 0.1f;
                t.Box(cloth[i % 4], x - w, x + w, y - (i % 2 == 0 ? 0.36f : 0.46f), y, z - 0.015f, z + 0.015f);
            }
        }

        /// <summary>벽에 붙은 세로 간판 (앞을 봄)</summary>
        private static void TallSign(P t, string word, float x, float top, float z, string panel, string letter)
        {
            const float size = 0.36f;
            float h = word.Length * size * 1.22f + 0.22f;
            t.Box("Dark", x - 0.32f, x + 0.32f, top - h - 0.05f, top + 0.05f, z - 0.2f, z);
            t.Box(panel, x - 0.28f, x + 0.28f, top - h, top, z - 0.24f, z - 0.1f);
            LowPolyHangul.Word(t[letter], word, P.At(x, top - h * 0.5f, z - 0.26f), size, 0.04f, vertical: true);
        }

        // ---- 건물 ----
        /// <summary>벽돌 건물: 드문드문 튀어나온 벽돌, 창 위 돌, 톱니 처마</summary>
        public static void Brick(P t, Block b, string wall)
        {
            Wall(t, b, wall);
            var rnd = new System.Random(21);
            float z = b.front;
            Grid(b, 4, (f, c, x, y) =>
            {
                Window(t, rnd, x, y, z);
                t.Box("Trim", x - 0.56f, x + 0.56f, y + 0.63f, y + 0.77f, z - 0.07f, z);
                t.Box("Trim", x - 0.09f, x + 0.09f, y + 0.61f, y + 0.84f, z - 0.1f, z);
                if (f == 0 && c == 3) AirCon(t, x, y - 1.02f + 0.1f, z);
            });
            Bricks(t, b, rnd, 4, 60);
            for (int i = 0; i < 2; i++) // 모서리 돌
            for (float y = First + 0.12f; y < b.Top - 0.2f; y += 0.42f)
            {
                float x = i == 0 ? b.x0 : b.x1, w = Mathf.RoundToInt(y / 0.42f) % 2 == 0 ? 0.26f : 0.17f;
                t.Box("Trim", i == 0 ? x - 0.02f : x - w, i == 0 ? x + w : x + 0.02f, y, y + 0.26f, z - 0.035f, z + 0.1f);
            }
            Parapet(t, b, wall, 0.5f);
            for (float x = b.x0 + 0.1f; x < b.x1; x += 0.32f) t.Box("Trim", x, x + 0.15f, b.Top + 0.32f, b.Top + 0.5f, z - 0.1f, z);
            t.Box("Trim", b.x0 - 0.06f, b.x1 + 0.06f, b.Top - 0.06f, b.Top + 0.06f, z - 0.08f, z);
            Antenna(t, b.x0 + 1.2f, b.Top, z + 1.6f);
        }

        // 창을 피해서 벽돌 몇 장만 튀어나오게
        private static void Bricks(P t, Block b, System.Random rnd, int cols, int count)
        {
            float cell = (b.x1 - b.x0 - 0.7f) / cols;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(b.x0 + 0.45f, b.x1 - 0.45f, (float)rnd.NextDouble()), y = Mathf.Lerp(First + 0.15f, b.Top - 0.2f, (float)rnd.NextDouble());
                float dx = Mathf.Abs(Mathf.Repeat(x - b.x0 - 0.35f, cell) - cell * 0.5f), dy = Mathf.Abs(Mathf.Repeat(y - First, FloorHeight) - 1.05f);
                if (dx < 0.72f && dy < 0.82f) continue;
                t.Box("BrickLight", x - 0.13f, x + 0.13f, y, y + 0.08f, b.front - 0.02f, b.front);
            }
        }

        /// <summary>기와지붕 집: 덧문 달린 창, 지붕 창, 굴뚝</summary>
        public static void Tiled(P t, Block b, string wall)
        {
            Wall(t, b, wall);
            var rnd = new System.Random(4);
            float z = b.front;
            Grid(b, 3, (f, c, x, y) =>
            {
                Window(t, rnd, x, y, z);
                foreach (float s in new[] { -1f, 1f })
                {
                    float sx = x + s * 0.66f;
                    t.Box("Shutters", sx - 0.17f, sx + 0.17f, y - 0.6f, y + 0.6f, z - 0.06f, z);
                    for (int i = 0; i < 5; i++) t.Box("Trim", sx - 0.12f, sx + 0.12f, y - 0.46f + i * 0.22f, y - 0.43f + i * 0.22f, z - 0.07f, z - 0.05f);
                }
            }, 0.55f);
            // 앞뒤로 기운 지붕
            float top = b.Top, ridge = top + 1.5f, over = 0.42f, mz = z + b.depth * 0.5f, x0 = b.x0 - 0.2f, x1 = b.x1 + 0.2f;
            LowPolyMesh roof = t["RoofTile"];
            foreach (float s in new[] { -1f, 1f })
            {
                float ez = mz + s * (b.depth * 0.5f + over);
                roof.DoubleQuad(P.At(x0, top - 0.12f, ez), P.At(x1, top - 0.12f, ez), P.At(x1, ridge, mz), P.At(x0, ridge, mz), new Vector3(0f, 1f, s));
            }
            foreach (float x in new[] { b.x0 + 0.05f, b.x1 - 0.05f })
                t[wall].Tri(P.At(x, top, z), P.At(x, top, z + b.depth), P.At(x, ridge - 0.06f, mz), x < b.X ? Vector3.left : Vector3.right);
            for (float x = x0 + 0.12f; x < x1; x += 0.3f)
                roof.Bar(P.At(x, top - 0.09f, z - over - 0.03f), P.At(x, ridge + 0.02f, mz), 0.09f, 0.07f);
            t.Box("RoofTile", x0, x1, ridge - 0.02f, ridge + 0.12f, mz - 0.1f, mz + 0.1f);
            t.Box("Trim", x0, x1, top - 0.24f, top - 0.1f, z - over - 0.02f, z - over + 0.06f);
            // 지붕 창
            float dx = b.X + 0.9f, dz = z + 0.35f;
            t.Box(wall, dx - 0.45f, dx + 0.45f, top + 0.1f, top + 0.95f, dz, mz);
            t.Box("Lit", dx - 0.26f, dx + 0.26f, top + 0.32f, top + 0.82f, dz - 0.03f, dz);
            t.Box("Trim", dx - 0.02f, dx + 0.02f, top + 0.32f, top + 0.82f, dz - 0.05f, dz);
            t.Box("Trim", dx - 0.34f, dx + 0.34f, top + 0.26f, top + 0.32f, dz - 0.08f, dz);
            foreach (float s in new[] { -1f, 1f })
                roof.DoubleQuad(P.At(dx, top + 1.32f, dz - 0.16f), P.At(dx + s * 0.62f, top + 0.88f, dz - 0.16f), P.At(dx + s * 0.62f, top + 0.88f, mz), P.At(dx, top + 1.32f, mz), new Vector3(s, 1f, 0f));
            t[wall].Tri(P.At(dx - 0.45f, top + 0.95f, dz), P.At(dx + 0.45f, top + 0.95f, dz), P.At(dx, top + 1.28f, dz), Vector3.back);
            // 굴뚝
            t.Box("BrickLight", b.x0 + 0.9f, b.x0 + 1.4f, top + 0.6f, ridge + 0.55f, mz - 0.6f, mz - 0.1f);
            t.Box("Trim", b.x0 + 0.84f, b.x0 + 1.46f, ridge + 0.55f, ridge + 0.65f, mz - 0.66f, mz - 0.04f);
        }

        /// <summary>발코니가 있는 연립: 난간, 빨래, 실외기, 옥상 물탱크</summary>
        public static void Balconies(P t, Block b, string wall)
        {
            Wall(t, b, wall);
            var rnd = new System.Random(9);
            float z = b.front;
            Grid(b, 4, (f, c, x, y) =>
            {
                Window(t, rnd, x, y, z, 0.92f, 1.2f);
                if ((c + f) % 4 == 0) AirCon(t, x, y - 1.1f, z);
                if (c == 1) // 가운데 두 칸을 잇는 발코니
                {
                    float x0 = x - 0.62f, x1 = b.X + (b.X - x0), y0 = y - 0.74f, out0 = z - 0.62f;
                    t.Box("Trim", x0, x1, y0, y0 + 0.1f, out0, z);
                    t.Box("Metal", x0, x1, y0 + 0.62f, y0 + 0.67f, out0, out0 + 0.05f);
                    int n = Mathf.RoundToInt((x1 - x0) / 0.2f);
                    for (int i = 0; i <= n; i++)
                    {
                        float bx = Mathf.Lerp(x0 + 0.02f, x1 - 0.02f, i / (float)n);
                        t.Box("Metal", bx - 0.012f, bx + 0.012f, y0 + 0.1f, y0 + 0.62f, out0 + 0.01f, out0 + 0.035f);
                    }
                    foreach (float sx in new[] { x0, x1 - 0.05f }) t.Box("Metal", sx, sx + 0.05f, y0 + 0.62f, y0 + 0.67f, out0, z);
                    if (f == 0)
                    {
                        for (int i = 0; i < 4; i++) t.Ball("Leaf", x0 + 0.3f + i * 0.22f, y0 + 0.26f, out0 + 0.2f, 0.13f);
                        for (int i = 0; i < 5; i++) t.Ball(i % 2 == 0 ? "Pink" : "Yellow", x0 + 0.24f + i * 0.2f, y0 + 0.37f, out0 + 0.14f, 0.045f, 5, 3);
                    }
                    else if (f % 2 == 1) Washing(t, x0 + 0.15f, x1 - 0.15f, y0 + 1.5f, out0 + 0.12f);
                }
            }, 0.25f);
            for (int f = 1; f < b.floors; f++) t.Box("Trim", b.x0 - 0.02f, b.x1 + 0.02f, First + f * FloorHeight - 0.04f, First + f * FloorHeight + 0.05f, z - 0.05f, z);
            Pipe(t, b.x0 + 0.12f, b.Top, z);
            Parapet(t, b, wall);
            WaterTank(t, b.X + 1.6f, b.Top, z + 2.2f);
            Antenna(t, b.X - 1.9f, b.Top, z + 1.4f);
        }

        /// <summary>창마다 꽃 상자, 꺾인 지붕과 지붕 창</summary>
        public static void FlowerBoxes(P t, Block b, string wall)
        {
            Wall(t, b, wall);
            var rnd = new System.Random(16);
            float z = b.front;
            Grid(b, 3, (f, c, x, y) =>
            {
                Window(t, rnd, x, y, z, 0.96f, 1.12f, "PaintWhite");
                t.Box("Wood", x - 0.52f, x + 0.52f, y - 0.82f, y - 0.62f, z - 0.3f, z - 0.06f);
                for (int i = 0; i < 6; i++) t.Ball("Leaf", x - 0.42f + i * 0.168f, y - 0.6f, z - 0.18f, 0.1f, 5, 3);
                string flower = new[] { "Pink", "Violet", "Yellow" }[(f + c) % 3];
                for (int i = 0; i < 7; i++) t.Ball(flower, x - 0.44f + i * 0.147f, y - 0.53f + 0.03f * (i % 2), z - 0.24f, 0.055f, 5, 3);
            }, 0.4f);
            t.Box("Trim", b.x0 - 0.12f, b.x1 + 0.12f, b.Top - 0.08f, b.Top + 0.1f, z - 0.22f, z + b.depth);
            t["RoofSlate"].TaperBox(P.At(b.X, b.Top + 0.1f, z + b.depth * 0.5f), new Vector2(b.x1 - b.x0 + 0.1f, b.depth + 0.1f), new Vector2(b.x1 - b.x0 - 1f, b.depth - 1.1f), 1.5f);
            for (int i = 0; i < 3; i++)
            {
                float x = Mathf.Lerp(b.x0 + 1.05f, b.x1 - 1.05f, i / 2f), y = b.Top + 0.3f, dz = z + 0.08f;
                t.Box("PaintWhite", x - 0.4f, x + 0.4f, y, y + 0.86f, dz, dz + 0.7f);
                t.Box(i == 1 ? "Lit" : "LitCool", x - 0.26f, x + 0.26f, y + 0.12f, y + 0.72f, dz - 0.03f, dz);
                t.Box("PaintWhite", x - 0.02f, x + 0.02f, y + 0.12f, y + 0.72f, dz - 0.05f, dz);
                t["RoofSlate"].Loft(new[] { new Vector3(y + 0.86f, 0.55f, 0.5f), new Vector3(y + 1.16f, 0f, 0f) }, 4, P.At(x, 0f, dz + 0.32f), angleOffsetDeg: 45f);
            }
            Pipe(t, b.x1 - 0.12f, b.Top, z);
        }

        /// <summary>가로로 긴 창의 상가: 층마다 띠, 세로 간판</summary>
        public static void Strips(P t, Block b, string wall)
        {
            Wall(t, b, wall);
            var rnd = new System.Random(30);
            float z = b.front;
            Grid(b, 2, (f, c, x, y) =>
            {
                x += 0.42f; // 왼쪽은 세로 간판 자리
                const float half = 1.12f;
                string[] lit = { "Lit", "Lit", "LitCool", "Off" };
                for (int i = 0; i < 3; i++)
                {
                    float x0 = x - half + i * half * 2f / 3f, x1 = x0 + half * 2f / 3f;
                    string pane = f == 0 ? "LitCool" : lit[rnd.Next(4)];
                    t.Box(pane, x0, x1, y - 0.42f, y + 0.5f, z - 0.03f, z);
                    t.Box("Metal", x0 - 0.02f, x0 + 0.02f, y - 0.42f, y + 0.5f, z - 0.07f, z);
                    if (pane != "Off" && rnd.Next(2) == 0) t.Box("Curtain", x0 + 0.02f, x1, y + 0.16f, y + 0.5f, z - 0.045f, z - 0.03f);
                }
                t.Box("Metal", x + half - 0.02f, x + half + 0.02f, y - 0.42f, y + 0.5f, z - 0.07f, z);
                t.Box("Metal", x - half - 0.04f, x + half + 0.04f, y + 0.5f, y + 0.56f, z - 0.09f, z);
                t.Box("Metal", x - half - 0.04f, x + half + 0.04f, y - 0.48f, y - 0.42f, z - 0.12f, z);
                if (f > 0 && c == 1) AirCon(t, x + 0.5f, y - 0.94f, z);
            }, 0.5f);
            for (int f = 1; f <= b.floors; f++) t.Box("PaintWhite", b.x0 - 0.05f, b.x1 + 0.05f, First + f * FloorHeight - 0.12f, First + f * FloorHeight + 0.06f, z - 0.1f, z);
            TallSign(t, "피아노", b.x0 + 0.5f, First + 1.72f, z, "SignNavy", "Letter");
            TallSign(t, "미술", b.x0 + 0.5f, First + FloorHeight + 1.5f, z, "SignRed", "Letter");
            Parapet(t, b, wall);
            WaterTank(t, b.X - 1.4f, b.Top, z + 2.4f);
        }

        /// <summary>작은 차양 달린 창, 옥탑방과 빨랫줄</summary>
        public static void Rooftop(P t, Block b, string wall)
        {
            Wall(t, b, wall);
            var rnd = new System.Random(13);
            float z = b.front;
            Grid(b, 3, (f, c, x, y) =>
            {
                Window(t, rnd, x, y, z);
                if (f == 0) // 창 위 차양
                    t["AwningNavy"].DoubleQuad(P.At(x - 0.56f, y + 0.74f, z), P.At(x + 0.56f, y + 0.74f, z), P.At(x + 0.62f, y + 0.5f, z - 0.36f), P.At(x - 0.62f, y + 0.5f, z - 0.36f), Vector3.up);
                else if (c == 1) AirCon(t, x, y - 1.04f, z);
            }, 0.4f);
            Bricks(t, b, rnd, 3, 24);
            Pipe(t, b.x0 + 0.12f, b.Top, z);
            t.Box("RoofGreen", b.x0 + 0.16f, b.x1 - 0.16f, b.Top - 0.02f, b.Top + 0.04f, z + 0.16f, z + b.depth - 0.16f);
            Parapet(t, b, wall);
            float r0 = b.x0 + 0.5f, r1 = b.x0 + 2.7f, y0 = b.Top;
            t.Box("PaintWhite", r0, r1, y0, y0 + 1.6f, z + 1.1f, z + b.depth - 0.4f);
            t.Box("RoofTile", r0 - 0.15f, r1 + 0.15f, y0 + 1.6f, y0 + 1.72f, z + 0.9f, z + b.depth - 0.3f);
            t.Box("Lit", r0 + 0.3f, r0 + 1.1f, y0 + 0.75f, y0 + 1.35f, z + 1.06f, z + 1.1f);
            t.Box("Wood", r1 - 0.75f, r1 - 0.2f, y0, y0 + 1.35f, z + 1.05f, z + 1.1f);
            Washing(t, r1 + 0.3f, b.x1 - 0.3f, y0 + 1.35f, z + 0.9f);
            foreach (float x in new[] { r1 + 0.3f, b.x1 - 0.3f }) t.Bar("Metal", P.At(x, y0, z + 0.9f), P.At(x, y0 + 1.45f, z + 0.9f), 0.04f);
        }

        /// <summary>끝쪽 건물: 창만 있는 수수한 벽</summary>
        public static void Plain(P t, Block b, string wall, int seed)
        {
            Wall(t, b, wall);
            var rnd = new System.Random(seed);
            Grid(b, 3, (f, c, x, y) =>
            {
                Window(t, rnd, x, y, b.front);
                if (rnd.Next(4) == 0) AirCon(t, x, y - 1.04f, b.front);
            }, 0.4f);
            Bricks(t, b, rnd, 3, 30);
            Parapet(t, b, wall);
            Pipe(t, b.x1 - 0.14f, b.Top, b.front);
        }
    }
}
