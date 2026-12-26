using UnityEngine;
using H = BungeoppangSim.Core.EditorTools.LowPolyHome;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;
using P = BungeoppangSim.Core.EditorTools.StreetParts;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 골목집 겉모습 메시: 기와지붕, 돌·벽돌·회벽, 나무 기둥, 창문, 문. 재질 이름별로 StreetParts에 모으고, 색과 자리는 AlleyBuilder.
    /// 앞(문)이 -Z, 벽 앞면이 z 0, 집은 +Z 쪽. 오른쪽이 +X. 높이는 땅바닥에서 잼
    /// </summary>
    internal static class LowPolyHouse
    {
        private const float WallTop = H.WallHeight - 0.17f; // 지붕 밑으로 조금 숨김
        private const float Over = 0.5f, EaveHalf = H.HalfWidth + 0.4f, Mid = H.Depth * 0.5f;
        private const float WindowX = 2.05f, WindowY = 1.6f;
        private static readonly float[] Sides = { -1f, 1f };

        private static Vector3 A(float x, float y, float z) => P.At(x, y, z);

        /// <summary>앞을 보는 판 (모서리를 깎음). x, y = 가운데, z = 뒷면</summary>
        internal static void Panel(P t, string key, float x, float y, float z, float w, float h, float depth, float corner = 0.012f, float bevel = 0.01f) =>
            S.Panel(t[key], x, P.Ground + y, z, w, h, depth, corner, bevel);

        /// <summary>바닥에 눕힌 판 (모서리를 깎음). x, z = 가운데</summary>
        internal static void Slab(P t, string key, float x, float y0, float y1, float z, float w, float d, float corner = 0.03f, float bevel = 0.015f)
        {
            var m = new LowPolyMesh();
            O.Prism(m, O.Rect(w, d, corner), 0f, y1 - y0, bevel);
            t[key].Append(m, A(x, y0, z), Vector3.zero, Vector3.one);
        }

        /// <summary>반원 기와 한 장 (a = 아래쪽 끝, b = 위쪽 끝, up = 겉쪽)</summary>
        internal static void Tile(LowPolyMesh m, Vector3 a, Vector3 b, Vector3 up, float ra, float rb, int seg = 4)
        {
            Vector3 side = Vector3.Cross(up, b - a).normalized, top = Vector3.Cross(b - a, side).normalized;
            Vector3 Q(Vector3 c, float r, int k)
            {
                float g = Mathf.PI * k / seg;
                return c + side * (Mathf.Cos(g) * r) + top * (Mathf.Sin(g) * r);
            }
            for (int k = 0; k < seg; k++)
            {
                Vector3 p = Q(a, ra, k), q = Q(a, ra, k + 1), r = Q(b, rb, k + 1), s = Q(b, rb, k);
                m.Quad(p, q, r, s, (p + q + r + s) * 0.25f - (a + b) * 0.5f);
                if (k > 0) m.Tri(Q(a, ra, 0), p, q, a - b);
            }
        }

        /// <summary>벽돌 쌓기 (줄마다 반 장씩 어긋남). 두 가지 색을 섞음</summary>
        internal static void Bricks(P t, float x0, float x1, float y0, int rows, float z, int seed)
        {
            const float w = 0.235f, h = 0.1f, gap = 0.014f, depth = 0.032f;
            var rng = new System.Random(seed);
            t.Box("Mortar", x0, x1, y0, y0 + rows * h, z - depth * 0.5f, z);
            for (int r = 0; r < rows; r++)
            for (float x = x0 - (r % 2) * w * 0.5f; x < x1 - 0.03f; x += w)
            {
                float a = Mathf.Max(x0, x) + gap * 0.5f, b = Mathf.Min(x1, x + w) - gap * 0.5f;
                if (b - a > 0.03f) t.Box(rng.Next(4) == 0 ? "BrickLight" : "Brick", a, b, y0 + r * h + gap * 0.5f, y0 + (r + 1) * h - gap * 0.5f, z - depth - rng.Next(3) * 0.004f, z);
            }
        }

        // ---- 지붕 ----
        // 지붕 겉면의 높이. t = 처마(0) → 용마루(1). 양 끝 처마가 살짝 들리고 가운데가 조금 꺼진 기와지붕 곡선
        private static float RoofY(float x, float t)
        {
            const float slope = (H.RidgeHeight - H.WallHeight) / Mid;
            float e = Mathf.Abs(x) / EaveHalf, down = 1f - t;
            return H.RidgeHeight - down * (Mid + Over) * slope + 0.2f * e * e * e * e * down * down - 0.09f * Mathf.Sin(Mathf.PI * t);
        }

        private static Vector3 Roof(float x, float t, bool front, float lift = 0f)
        {
            float z = Mathf.Lerp(-Over, Mid, t);
            return A(x, RoofY(x, t) + lift, front ? z : H.Depth - z);
        }

        private static void BuildRoof(P t)
        {
            foreach (bool front in new[] { true, false })
            {
                float s = front ? 1f : -1f;
                S.Sheet(t["Roof"], 14, 7, 0.09f, (i, j) => Roof(s * Mathf.Lerp(-EaveHalf, EaveHalf, i / 14f), 1f - j / 7f, front));
                // 수키와: 앞은 한 장씩 겹쳐 얹고, 안 보이는 뒤는 길게
                int courses = front ? 10 : 3;
                const int rows = 25;
                for (int r = 0; r < rows; r++)
                {
                    float x = Mathf.Lerp(-EaveHalf + 0.14f, EaveHalf - 0.14f, r / (rows - 1f));
                    for (int k = 0; k < courses; k++)
                    {
                        Vector3 a = Roof(x, k / (float)courses, front), b = Roof(x, Mathf.Min(1f, (k + 1.12f) / courses), front), up = Vector3.Cross(b - a, Vector3.right) * s;
                        Tile(t["Roof"], a + up.normalized * 0.016f, b, up, 0.078f, 0.066f);
                    }
                    if (!front) continue;
                    // 수막새: 처마 끝 동그란 기와
                    Vector3 end = Roof(x, 0f, true, 0.018f);
                    t.Disc("RoofEdge", end.x, end.y - P.Ground, end.z - 0.012f, 0.088f, 0.045f, 10);
                    t.Disc("Roof", end.x, end.y - P.Ground, end.z - 0.036f, 0.045f, 0.02f, 8);
                }
                if (!front) continue;
                // 암키와: 수키와 사이에 보이는 층
                for (int k = 0; k < courses; k++)
                for (int i = 0; i < 8; i++)
                    t["Roof"].Bar(Roof(Mathf.Lerp(-EaveHalf, EaveHalf, i / 8f), k / (float)courses + 0.004f, true), Roof(Mathf.Lerp(-EaveHalf, EaveHalf, (i + 1) / 8f), k / (float)courses + 0.004f, true), 0.05f, 0.036f);
                for (int i = 0; i < 12; i++) // 처마 널과 서까래
                    t["Frame"].Bar(Roof(Mathf.Lerp(-EaveHalf, EaveHalf, i / 12f), 0.012f, true, -0.12f), Roof(Mathf.Lerp(-EaveHalf, EaveHalf, (i + 1) / 12f), 0.012f, true, -0.12f), 0.05f, 0.07f);
                for (int i = 0; i < 20; i++)
                {
                    float x = Mathf.Lerp(-EaveHalf + 0.16f, EaveHalf - 0.16f, i / 19f);
                    Vector3 tip = Roof(x, 0.035f, true, -0.185f);
                    t["Frame"].Bar(tip, Roof(x, 0.2f, true, -0.185f), 0.075f, 0.075f);
                    t.Box("RafterEnd", x - 0.03f, x + 0.03f, tip.y - P.Ground - 0.03f, tip.y - P.Ground + 0.03f, tip.z - 0.012f, tip.z + 0.01f);
                }
            }

            // 용마루: 두 단 + 둥근 기와, 양 끝이 들림
            Vector3[] Along(float y)
            {
                var path = new Vector3[13];
                for (int i = 0; i < path.Length; i++)
                {
                    float x = Mathf.Lerp(-EaveHalf - 0.04f, EaveHalf + 0.04f, i / 12f), e = Mathf.Abs(x) / EaveHalf;
                    path[i] = A(x, H.RidgeHeight + y + 0.13f * e * e * e * e, Mid);
                }
                return path;
            }
            t["Roof"].Ridge(Along(0.02f), 0.46f, 0.11f, Vector3.up, 1f);
            t["RoofEdge"].Ridge(Along(0.15f), 0.36f, 0.05f, Vector3.up, 1f);
            t["Roof"].Ridge(Along(0.22f), 0.3f, 0.1f, Vector3.up, 1f);
            S.Tube(t["Roof"], Along(0.33f), 0.07f, 8, Vector3.up);
            foreach (float s in Sides)
            {
                // 용마루 끝 장식 기와
                float x = s * (EaveHalf + 0.08f), y = H.RidgeHeight + 0.13f;
                t["RoofEdge"].Append(new LowPolyMesh().TaperBox(Vector3.zero, new Vector2(0.09f, 0.42f), new Vector2(0.07f, 0.2f), 0.5f), A(x, y + 0.02f, Mid), new Vector3(0f, 0f, -s * 12f), Vector3.one);
                // 양옆 내림마루와 박공널
                foreach (bool front in new[] { true, false })
                {
                    var edge = new Vector3[8];
                    for (int i = 0; i < edge.Length; i++) edge[i] = Roof(s * (EaveHalf - 0.03f), i / 7f, front, 0.03f);
                    t["Roof"].Ridge(edge, 0.24f, 0.11f, Vector3.up, 1f);
                    S.Tube(t["Roof"], edge, 0.0f + 0.055f, 6, Vector3.right);
                    for (int i = 0; i < 5; i++)
                        t["Frame"].Bar(Roof(s * (EaveHalf - 0.06f), i / 5f, front, -0.19f), Roof(s * (EaveHalf - 0.06f), (i + 1) / 5f, front, -0.19f), 0.05f, 0.2f);
                }
            }

            // 굴뚝과 텔레비전 안테나
            t.Box("Brick", 1.42f, 1.92f, 3.7f, 5.35f, 3.1f, 3.6f);
            t.Box("Stone", 1.36f, 1.98f, 5.35f, 5.45f, 3.04f, 3.66f);
            foreach (float x in new[] { 1.55f, 1.79f }) t.Tube("Clay", x, 5.45f, 5.75f, 3.35f, 0.08f, 0.07f);
            t.Bar("Iron", A(-2.3f, H.RidgeHeight, Mid), A(-2.3f, H.RidgeHeight + 1.55f, Mid), 0.035f);
            for (int i = 0; i < 5; i++)
            {
                float y = H.RidgeHeight + 0.95f + i * 0.13f, half = 0.42f - i * 0.05f;
                t.Bar("Iron", A(-2.3f - half, y, Mid), A(-2.3f + half, y, Mid), 0.022f);
            }
        }

        // ---- 벽 ----
        private static void BuildWalls(P t)
        {
            const float w = H.HalfWidth;
            t.Box("Wall", -w, w, 0f, WallTop, 0f, H.Depth);
            // 박공 벽: 지붕 밑면을 따라감
            const int steps = 8;
            foreach (float s in Sides)
                for (int i = 0; i < steps; i++)
                {
                    float z0 = H.Depth * i / steps, z1 = H.Depth * (i + 1) / steps;
                    float Under(float z) => RoofY(w, (Mathf.Min(z, H.Depth - z) + Over) / (Mid + Over)) - 0.11f;
                    t["Wall"].Quad(A(s * w, WallTop, z0), A(s * w, WallTop, z1), A(s * w, Under(z1), z1), A(s * w, Under(z0), z0), Vector3.right * s);
                }

            // 돌 밑단
            var rng = new System.Random(3);
            t.Box("Mortar", -w - 0.02f, w + 0.02f, 0f, 0.4f, -0.02f, H.Depth + 0.02f);
            for (int row = 0; row < 2; row++)
                for (float x = -w - 0.02f; x < w - 0.05f;)
                {
                    float width = Mathf.Lerp(0.3f, 0.56f, (float)rng.NextDouble());
                    if (w + 0.02f - x - width < 0.24f) width = w + 0.02f - x;
                    Panel(t, rng.Next(3) == 0 ? "StoneLight" : "Stone", x + width * 0.5f, 0.1f + row * 0.2f, -0.015f, width - 0.022f, 0.182f, 0.04f, 0.03f, 0.014f);
                    x += width;
                }
            t.Box("StoneLight", -w - 0.04f, w + 0.04f, 0.4f, 0.45f, -0.066f, H.Depth + 0.04f);
            Bricks(t, -w, w, 0.45f, 5, -0.002f, 11);
            t.Box("Frame", -w - 0.02f, w + 0.02f, 0.95f, 1.01f, -0.055f, 0f);

            // 나무 기둥과 도리
            foreach (float x in new[] { -3.2f, -0.8f, 0.8f, 3.2f }) Panel(t, "Frame", x, WallTop * 0.5f + 0.2f, 0f, Mathf.Abs(x) > 1f ? 0.2f : 0.15f, WallTop - 0.4f, 0.075f);
            t.Box("Frame", -w - 0.05f, w + 0.05f, 2.44f, 2.58f, -0.09f, 0f);
            foreach (float s in Sides) t.Box("Frame", s > 0 ? w : -w - 0.05f, s > 0 ? w + 0.05f : -w, 2.44f, 2.58f, 0f, H.Depth);

            // 전기 계량기: 벽 오른쪽 끝, 관이 처마 밑으로 올라감
            Panel(t, "Metal", 2.94f, 1.72f, 0f, 0.23f, 0.32f, 0.09f, 0.03f);
            t.Disc("Glass", 2.94f, 1.77f, -0.09f, 0.075f, 0.03f);
            t.Box("Paper", 2.88f, 3f, 1.6f, 1.645f, -0.096f, -0.088f);
            t.Bar("Metal", A(2.94f, 1.88f, -0.035f), A(2.94f, 2.44f, -0.035f), 0.035f);
            // 도로명 주소판과 초인종
            Panel(t, "Address", 1.1f, 1.86f, 0f, 0.46f, 0.17f, 0.022f, 0.03f, 0.006f);
            LowPolyHangul.Word(t["Letter"], "붕어빵길", A(1.1f, 1.86f, -0.025f), 0.082f, 0.008f);
            Panel(t, "Metal", 1.1f, 1.45f, 0f, 0.12f, 0.19f, 0.032f, 0.02f, 0.008f);
            t.Disc("Bell", 1.1f, 1.415f, -0.036f, 0.022f, 0.016f, 10);
            for (int i = 0; i < 3; i++) t.Box("Dark", 1.075f, 1.125f, 1.47f + i * 0.018f, 1.478f + i * 0.018f, -0.034f, -0.03f);
            Mailbox(t, -1.1f, 1.46f);
        }

        // 빨간 우편함: 둥근 뚜껑, 편지 한 통
        private static void Mailbox(P t, float x, float y)
        {
            const float w = 0.145f, h = 0.12f, front = -0.17f, back = -0.01f;
            t.Box("Mail", x - w, x + w, y - h, y + h * 0.5f, front, back);
            for (int k = 0; k < 5; k++) // 앞으로 둥글게 넘어오는 뚜껑
            {
                float a = Mathf.PI * 0.5f * k / 5f, b = Mathf.PI * 0.5f * (k + 1) / 5f;
                Vector3 Q(float side, float g) => A(x + side * (w + 0.012f), y + h * 0.5f + Mathf.Sin(g) * 0.1f, back - Mathf.Cos(g) * (back - front + 0.012f));
                t["Mail"].Quad(Q(-1f, a), Q(1f, a), Q(1f, b), Q(-1f, b), new Vector3(0f, Mathf.Sin((a + b) * 0.5f), -Mathf.Cos((a + b) * 0.5f)));
                foreach (float s in Sides) t["Mail"].Tri(A(x + s * (w + 0.012f), y + h * 0.5f, back), Q(s, a), Q(s, b), Vector3.right * s);
            }
            t.Box("Dark", x - 0.1f, x + 0.1f, y + 0.025f, y + 0.045f, front - 0.004f, front);
            t["Paper"].Append(new LowPolyMesh().Box(Vector3.zero, new Vector3(0.15f, 0.085f, 0.008f)), A(x + 0.01f, y + 0.055f, front - 0.004f), new Vector3(-14f, 0f, 5f), Vector3.one);
            t.Disc("Brass", x, y - 0.055f, front - 0.004f, 0.018f, 0.014f, 8);
        }

        // ---- 창문 ----
        private static void Window(P t, float x, int look)
        {
            const float hw = 0.64f, hh = 0.49f, f = 0.075f;
            float y0 = WindowY - hh, y1 = WindowY + hh;
            t.Box("Glow", x - hw, x + hw, y0, y1, -0.012f, 0f);
            // 방 안 그림자
            void Shade(float sx0, float sx1, float sy0, float sy1) => t.Box("Shade", sx0, sx1, y0 + sy0, y0 + sy1, -0.016f, -0.012f);
            if (look == 0) // 갓등과 책
            {
                float lx = x + 0.2f;
                Shade(lx - 0.08f, lx + 0.08f, 0.05f, 0.075f);
                Shade(lx - 0.012f, lx + 0.012f, 0.07f, 0.3f);
                t["Shade"].TaperBox(A(lx, y0 + 0.28f, -0.014f), new Vector2(0.28f, 0.004f), new Vector2(0.15f, 0.004f), 0.17f);
                for (int i = 0; i < 4; i++) Shade(x - 0.24f + i * 0.055f, x - 0.195f + i * 0.055f, 0.05f, 0.2f + (i % 3) * 0.03f);
            }
            else // 주전자와 화분
            {
                t.Disc("Shade", x - 0.14f, y0 + 0.14f, -0.013f, 0.1f, 0.004f);
                Shade(x - 0.2f, x - 0.08f, 0.22f, 0.25f);
                Shade(x - 0.155f, x - 0.125f, 0.24f, 0.28f);
                t["Shade"].Bar(A(x - 0.23f, y0 + 0.13f, -0.014f), A(x - 0.31f, y0 + 0.23f, -0.014f), 0.03f, 0.004f, Vector3.back);
                t["Shade"].TaperBox(A(x + 0.2f, y0 + 0.05f, -0.014f), new Vector2(0.12f, 0.004f), new Vector2(0.17f, 0.004f), 0.13f);
                for (int i = -2; i <= 2; i++) t["Shade"].Bar(A(x + 0.2f, y0 + 0.16f, -0.014f), A(x + 0.2f + i * 0.09f, y0 + 0.44f - Mathf.Abs(i) * 0.06f, -0.014f), 0.05f, 0.004f, Vector3.back);
            }
            t.Box("Shade", x - hw, x + hw, y0, y0 + 0.05f, -0.016f, -0.012f);
            // 양쪽으로 묶은 커튼과 윗단
            foreach (float s in Sides)
                S.Sheet(t["Curtain"], 6, 6, 0.004f, (i, j) =>
                {
                    float v = j / 6f, wide = Mathf.Lerp(0.36f, 0.15f, Mathf.Sin(Mathf.Min(1f, v * 1.45f) * Mathf.PI * 0.5f)) + Mathf.Max(0f, v - 0.7f) * 0.25f, u = s < 0f ? i / 6f : 1f - i / 6f;
                    return A(x + s * (hw - u * wide), Mathf.Lerp(y1, y0, v), -0.022f - (i % 2) * 0.012f);
                });
            S.Sheet(t["Curtain"], 14, 1, 0.004f, (i, j) => A(x - hw + 2f * hw * i / 14f, y1 - j * (0.13f + (i % 2) * 0.025f), -0.03f - (i % 2) * 0.01f));

            // 창틀: 두 짝 미닫이 + 창살
            foreach (float s in Sides)
            {
                t.Box("Frame", s < 0 ? x - hw - f : x + hw, s < 0 ? x - hw : x + hw + f, y0 - 0.02f, y1 + f, -0.1f, 0f);
                float cx = x + s * hw * 0.5f, z = s < 0 ? -0.07f : -0.055f; // 한 짝이 앞에 있음
                t.Box("Sash", cx - hw * 0.5f - 0.02f, cx - hw * 0.5f + 0.03f, y0, y1, z, -0.04f);
                t.Box("Sash", cx + hw * 0.5f - 0.03f, cx + hw * 0.5f + 0.02f, y0, y1, z, -0.04f);
                t.Box("Sash", cx - hw * 0.5f, cx + hw * 0.5f, y0, y0 + 0.05f, z, -0.04f);
                t.Box("Sash", cx - hw * 0.5f, cx + hw * 0.5f, y1 - 0.05f, y1, z, -0.04f);
                foreach (float k in Sides) t.Box("Sash", cx + k * 0.1f - 0.009f, cx + k * 0.1f + 0.009f, y0, y1, z + 0.008f, -0.045f);
                foreach (float k in new[] { 0.2f, 0.5f, 0.8f }) t.Box("Sash", cx - hw * 0.5f, cx + hw * 0.5f, Mathf.Lerp(y0, y1, k) - 0.009f, Mathf.Lerp(y0, y1, k) + 0.009f, z + 0.01f, -0.045f);
            }
            t.Box("Frame", x - hw, x + hw, y1, y1 + f, -0.1f, 0f);
            t.Box("Frame", x - hw - f - 0.05f, x + hw + f + 0.05f, y0 - 0.06f, y0, -0.17f, 0f);
            // 눈썹 처마
            t["Frame"].Append(new LowPolyMesh().Box(Vector3.zero, new Vector3(hw * 2f + 0.34f, 0.035f, 0.27f)), A(x, y1 + 0.15f, -0.12f), new Vector3(-16f, 0f, 0f), Vector3.one);

            FlowerBox(t, x, y0 - 0.06f, look + 21);
        }

        // 창 밑 나무 화분: 잎 덩어리와 꽃
        private static void FlowerBox(P t, float x, float top, int seed)
        {
            var rng = new System.Random(seed);
            float Rand(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            const float half = 0.56f, h = 0.19f, z0 = -0.33f, z1 = -0.09f;
            float y = top - 0.05f; // 화분 윗면
            for (int i = 0; i < 3; i++) t.Box("Planter", x - half, x + half, y - h + i * h / 3f + 0.004f, y - h + (i + 1) * h / 3f - 0.004f, z0 - (i == 2 ? 0.012f : 0f), z1);
            foreach (float s in Sides)
            {
                t.Box("Frame", x + s * half - 0.025f, x + s * half + 0.025f, y - h - 0.01f, y + 0.01f, z0 - 0.02f, z1);
                // 세모 받침쇠
                t.Bar("Iron", A(x + s * 0.36f, y - h - 0.012f, z0 + 0.02f), A(x + s * 0.36f, y - h - 0.19f, -0.05f), 0.022f);
                t.Bar("Iron", A(x + s * 0.36f, y - h, -0.05f), A(x + s * 0.36f, y - h - 0.21f, -0.05f), 0.026f);
            }
            for (int i = 0; i < 7; i++)
                S.Blob(t[i % 3 == 1 ? "LeafLight" : "Leaf"], A(x - half + 0.09f + i * (half * 2f - 0.18f) / 6f, y + Rand(0f, 0.03f), Mathf.Lerp(z0, z1, 0.45f) + Rand(-0.02f, 0.02f)), new Vector3(0.115f, Rand(0.075f, 0.1f), 0.12f), rng, 0.12f);
            string[] petals = { "Pink", "Yellow", "White" };
            for (int i = 0; i < 11; i++)
            {
                float fx = x - half + 0.07f + i * (half * 2f - 0.14f) / 10f, fy = y + Rand(0.05f, 0.12f), fz = Rand(z0 - 0.02f, z0 + 0.09f);
                string petal = petals[(i + seed) % 3];
                for (int k = 0; k < 5; k++)
                {
                    float a = (k * 72f + i * 20f) * Mathf.Deg2Rad;
                    t[petal].Sphere(A(fx + Mathf.Cos(a) * 0.022f, fy + Mathf.Sin(a) * 0.022f, fz), new Vector3(0.017f, 0.017f, 0.009f), 5, 3);
                }
                t.Ball(petal == "Yellow" ? "White" : "Yellow", fx, fy, fz - 0.008f, 0.011f, 5, 3);
            }
        }

        /// <summary>집 한 채 (문 빼고)</summary>
        public static P Shell()
        {
            var t = new P();
            BuildWalls(t);
            BuildRoof(t);
            Window(t, -WindowX, 0);
            Window(t, WindowX, 1);
            // 처마 끝 풍경의 종과 줄 (붕어빵 모양 추는 AlleyBuilder가 닮)
            Vector3 hook = A(Chime.x, Chime.y, Chime.z);
            t.Bar("Iron", hook + Vector3.up * 0.32f, hook + Vector3.up * 0.2f, 0.01f);
            t["Brass"].Lathe(new[] { new Vector2(0.02f, 0.13f), new Vector2(0.056f, 0.1f), new Vector2(0.05f, 0.13f), new Vector2(0.038f, 0.18f), new Vector2(0f, 0.21f) }, 10, hook);
            t.Bar("Iron", hook + Vector3.up * 0.15f, hook + Vector3.up * 0.04f, 0.008f);
            return t;
        }

        /// <summary>풍경에 매단 붕어빵 자리</summary>
        public static readonly Vector3 Chime = new Vector3(1.12f, 2.14f, -0.42f);

        // ---- 문 ----
        /// <summary>문: 문틀·문짝·꺼진 벽등·차양·디딤돌</summary>
        public static P Door()
        {
            var t = new P();
            foreach (float s in Sides) Panel(t, "Frame", s * 0.57f, 1.15f, 0f, 0.13f, 2.14f, 0.15f, 0.015f);
            Panel(t, "Frame", 0f, 2.2f, 0f, 1.36f, 0.14f, 0.17f, 0.015f);
            t.Box("Frame", -0.62f, 0.62f, 0.16f, 0.2f, -0.13f, 0f);
            Panel(t, "Door", 0f, 1.165f, 0f, 1.01f, 1.95f, 0.1f, 0.01f, 0.006f);
            // 유리창: 둘레 틀, 십자 창살
            const float gy = 1.62f, gw = 0.29f, gh = 0.33f, z = -0.1f;
            t.Box("Glow", -gw, gw, gy - gh, gy + gh, z - 0.004f, z + 0.01f);
            foreach (float s in Sides)
            {
                t.Box("Trim", s * gw - 0.025f, s * gw + 0.025f, gy - gh - 0.025f, gy + gh + 0.025f, z - 0.025f, z);
                t.Box("Trim", -gw, gw, gy + s * gh - 0.025f, gy + s * gh + 0.025f, z - 0.025f, z);
                foreach (float k in Sides) t["Trim"].Bar(A(s * (gw - 0.01f), gy + k * (gh - 0.13f), z - 0.01f), A(s * (gw - 0.13f), gy + k * (gh - 0.01f), z - 0.01f), 0.018f, 0.012f, Vector3.back);
            }
            // 아래쪽 판 두 개, 우편 구멍, 발판 쇠
            foreach (float s in Sides)
            {
                Panel(t, "DoorDark", s * 0.2f, 0.7f, z + 0.002f, 0.31f, 0.56f, 0.014f, 0.02f, 0.008f);
                Panel(t, "Door", s * 0.2f, 0.7f, z - 0.01f, 0.22f, 0.46f, 0.016f, 0.02f, 0.01f);
            }
            Panel(t, "Brass", 0f, 1.12f, z + 0.002f, 0.27f, 0.075f, 0.014f, 0.015f, 0.005f);
            t.Box("Dark", -0.1f, 0.1f, 1.112f, 1.128f, z - 0.014f, z - 0.01f);
            Panel(t, "Brass", 0f, 0.275f, z + 0.002f, 0.9f, 0.14f, 0.01f, 0.01f, 0.004f);
            Panel(t, "Brass", 0.41f, 1.08f, z + 0.002f, 0.07f, 0.23f, 0.012f, 0.025f, 0.005f);
            var knob = new LowPolyMesh().Lathe(new[] { new Vector2(0.018f, 0f), new Vector2(0.016f, 0.035f), new Vector2(0.036f, 0.05f), new Vector2(0.042f, 0.068f), new Vector2(0.032f, 0.088f), new Vector2(0f, 0.094f) }, 12);
            t["Brass"].Append(knob, A(0.41f, 1.11f, z - 0.008f), new Vector3(-90f, 0f, 0f), Vector3.one);
            t.Box("Dark", 0.404f, 0.416f, 1.01f, 1.035f, z - 0.013f, z - 0.008f);

            // 디딤돌 두 단과 발판
            Slab(t, "Step", 0f, 0f, 0.085f, -0.37f, 1.66f, 0.74f, 0.05f);
            Slab(t, "Step", 0f, 0.085f, 0.17f, -0.23f, 1.34f, 0.46f, 0.04f);
            Slab(t, "Mat", 0f, 0.17f, 0.19f, -0.28f, 0.78f, 0.3f, 0.03f, 0.006f);
            foreach (float s in Sides) t.Box("MatLine", -0.33f, 0.33f, 0.189f, 0.194f, -0.28f + s * 0.1f - 0.012f, -0.28f + s * 0.1f + 0.012f);

            Awning(t);
            Lantern(t, LampX, LampY);
            return t;
        }

        /// <summary>켜진 벽등 전구 (꺼진 전구를 살짝 크게 덮음)</summary>
        public static P LampBulb()
        {
            var t = new P();
            Bulb(t["Bulb"], LampX, LampY, 0.004f);
            return t;
        }

        // 줄무늬 차양: 물결 단
        private static void Awning(P t)
        {
            const int stripes = 9;
            const float half = 0.86f, drop = 0.09f;
            Vector3 Q(float x, float v) => A(x, Mathf.Lerp(2.43f, 2.3f, v) - 0.025f * Mathf.Sin(v * Mathf.PI), Mathf.Lerp(-0.08f, -0.8f, v));
            for (int k = 0; k < stripes; k++)
            {
                float x0 = Mathf.Lerp(-half, half, k / (float)stripes), x1 = Mathf.Lerp(-half, half, (k + 1f) / stripes);
                LowPolyMesh m = t[k % 2 == 0 ? "Tarp" : "TarpLight"];
                S.Sheet(m, 1, 3, 0.014f, (i, j) => Q(i == 0 ? x0 : x1, j / 3f));
                S.Sheet(m, 4, 1, 0.012f, (i, j) => Q(Mathf.Lerp(x0, x1, i / 4f), 1f) + Vector3.down * (j * (drop - 0.045f * Mathf.Abs(i - 2f) / 2f)) + Vector3.back * 0.004f);
            }
            foreach (float s in Sides)
            {
                t.Bar("Iron", A(s * (half - 0.05f), 2.4f, -0.09f), A(s * (half - 0.05f), 2.27f, -0.77f), 0.02f);
                t.Bar("Iron", A(s * (half - 0.05f), 2.05f, -0.09f), A(s * (half - 0.05f), 2.29f, -0.6f), 0.018f);
            }
        }

        // 벽등: 팔에 매단 네모난 등
        private const float LampX = -0.8f, LampY = 1.9f, LampZ = -0.24f, LampRadius = 0.07f;

        private static void Bulb(LowPolyMesh m, float x, float y, float grow)
        {
            Vector2 Wide(float k) => Vector2.one * (LampRadius * k + grow);
            m.TaperBox(A(x, y - 0.09f, LampZ), Wide(1.35f), Wide(1.9f), 0.2f);
        }

        private static void Lantern(P t, float x, float y)
        {
            const float z = LampZ, r = LampRadius;
            Panel(t, "Iron", x, y + 0.02f, -0.07f, 0.09f, 0.2f, 0.02f, 0.02f, 0.006f);
            S.Tube(t["Iron"], S.Smooth(new[] { A(x, y - 0.02f, -0.08f), A(x, y + 0.12f, -0.12f), A(x, y + 0.23f, -0.2f), A(x, y + 0.2f, z) }, 4), 0.013f, 6, Vector3.right);
            t["Iron"].Append(new LowPolyMesh().TaperBox(Vector3.zero, new Vector2(r * 2.9f, r * 2.9f), new Vector2(0.03f, 0.03f), 0.075f), A(x, y + 0.11f, z), Vector3.zero, Vector3.one);
            Bulb(t["BulbOff"], x, y, 0f);
            foreach (float sx in Sides)
            foreach (float sz in Sides)
                t.Bar("Iron", A(x + sx * r * 0.72f, y - 0.1f, z + sz * r * 0.72f), A(x + sx * r, y + 0.115f, z + sz * r), 0.014f);
            t.Box("Iron", x - r * 0.85f, x + r * 0.85f, y - 0.12f, y - 0.09f, z - r * 0.85f, z + r * 0.85f);
            t.Ball("Iron", x, y - 0.13f, z, 0.018f);
        }
    }
}
