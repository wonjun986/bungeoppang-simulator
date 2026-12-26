using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 위에서 본 외곽선(X, Z)으로 면과 벽을 만드는 도구 (에디터 전용). 물고기처럼 오목한 모양이나 구멍 뚫린 판도 됨.
    /// 외곽선은 점을 어느 방향으로 적어도 되지만, 선끼리 엇갈리면 안 됨
    /// </summary>
    internal static class LowPolyOutline
    {
        /// <summary>모서리를 깎은 네모 (가운데 0, 0)</summary>
        public static List<Vector2> Rect(float width, float depth, float corner)
        {
            float x = width * 0.5f, z = depth * 0.5f, c = corner;
            return new List<Vector2>
            {
                new Vector2(x, -z + c), new Vector2(x, z - c), new Vector2(x - c, z), new Vector2(-x + c, z),
                new Vector2(-x, z - c), new Vector2(-x, -z + c), new Vector2(-x + c, -z), new Vector2(x - c, -z),
            };
        }

        /// <summary>외곽선을 바깥으로 distance만큼 넓힘 (음수면 좁힘). 점 개수와 순서는 그대로라 Wall로 이을 수 있음</summary>
        public static List<Vector2> Offset(IList<Vector2> outline, float distance)
        {
            int n = outline.Count;
            float sign = Area(outline) > 0f ? 1f : -1f;
            var result = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 e0 = (outline[i] - outline[(i + n - 1) % n]).normalized, e1 = (outline[(i + 1) % n] - outline[i]).normalized;
                Vector2 n0 = new Vector2(e0.y, -e0.x) * sign, n1 = new Vector2(e1.y, -e1.x) * sign;
                Vector2 mid = (n0 + n1).normalized;
                result.Add(outline[i] + mid * distance / Mathf.Max(0.5f, Vector2.Dot(mid, n0)));
            }
            return result;
        }

        /// <summary>외곽선 안쪽을 채운 면. up이면 위를 봄</summary>
        public static void Fill(LowPolyMesh m, IList<Vector2> outline, float y, bool up = true)
        {
            var poly = new List<Vector2>(outline);
            if (Area(poly) < 0f) poly.Reverse();
            Clip(m, poly, y, up);
        }

        /// <summary>구멍 뚫린 면. 구멍은 outer 안에 있어야 하고, outer는 볼록해야 함</summary>
        public static void FillWithHole(LowPolyMesh m, IList<Vector2> outer, IList<Vector2> hole, float y, bool up = true)
        {
            var o = new List<Vector2>(outer);
            var h = new List<Vector2>(hole);
            if (Area(o) < 0f) o.Reverse();
            if (Area(h) > 0f) h.Reverse(); // 구멍은 반대로 돌아야 한 줄로 이어짐
            // 구멍의 맨 오른쪽 점과 그보다 오른쪽에 있는 가장 가까운 바깥 점을 이어서 외곽선 하나로 만듦
            int from = 0, to = -1;
            for (int i = 1; i < h.Count; i++) if (h[i].x > h[from].x) from = i;
            for (int i = 0; i < o.Count; i++)
                if (o[i].x >= h[from].x && (to < 0 || (o[i] - h[from]).sqrMagnitude < (o[to] - h[from]).sqrMagnitude)) to = i;
            var poly = new List<Vector2>();
            for (int i = 0; i <= to; i++) poly.Add(o[i]);
            for (int i = 0; i <= h.Count; i++) poly.Add(h[(from + i) % h.Count]);
            for (int i = to; i < o.Count; i++) poly.Add(o[i]);
            Clip(m, poly, y, up);
        }

        /// <summary>두 외곽선(점 개수가 같음)을 잇는 벽. inward면 안쪽을 봄 (홈의 벽)</summary>
        public static void Wall(LowPolyMesh m, IList<Vector2> a, float yA, IList<Vector2> b, float yB, bool inward = false)
        {
            int n = a.Count;
            float sign = Area(a) > 0f ? 1f : -1f;
            if (inward) sign = -sign;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 e = (a[j] - a[i]).normalized;
                Vector2 side = new Vector2(e.y, -e.x) * sign;
                // 벽이 기운 만큼 겉쪽도 위아래로 기욺
                float run = Vector2.Dot(b[i] - a[i], side), rise = yB - yA;
                Vector3 outward = new Vector3(side.x * rise, -run, side.y * rise);
                if (rise < 0f || (Mathf.Approximately(rise, 0f) && run > 0f)) outward = -outward;
                m.Quad(P(a[i], yA), P(a[j], yA), P(b[j], yB), P(b[i], yB), outward);
            }
        }

        /// <summary>옆면과 윗면이 있는 기둥 (바닥은 없음). 위쪽 모서리를 bevel만큼 깎음</summary>
        public static void Prism(LowPolyMesh m, IList<Vector2> outline, float bottom, float top, float bevel)
        {
            List<Vector2> inner = Offset(outline, -bevel);
            Wall(m, outline, bottom, outline, top - bevel);
            Wall(m, outline, top - bevel, inner, top);
            Fill(m, inner, top);
        }

        public static float Area(IList<Vector2> p)
        {
            float sum = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count];
                sum += a.x * b.y - b.x * a.y;
            }
            return sum * 0.5f;
        }

        private static Vector3 P(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        // 귀 자르기: 볼록한 꼭짓점에서 안에 다른 점이 없는 삼각형을 하나씩 떼어 냄
        private static void Clip(LowPolyMesh m, List<Vector2> poly, float y, bool up)
        {
            Vector3 dir = up ? Vector3.up : Vector3.down;
            while (poly.Count > 3)
            {
                int ear = -1;
                for (int i = 0; i < poly.Count && ear < 0; i++)
                {
                    Vector2 a = poly[(i + poly.Count - 1) % poly.Count], b = poly[i], c = poly[(i + 1) % poly.Count];
                    if (Cross(a, b, c) <= 1e-9f) continue;
                    bool empty = true;
                    foreach (Vector2 p in poly)
                    {
                        if (p == a || p == b || p == c) continue;
                        if (Cross(a, b, p) >= 0f && Cross(b, c, p) >= 0f && Cross(c, a, p) >= 0f) { empty = false; break; }
                    }
                    if (empty) ear = i;
                }
                if (ear < 0)
                {
                    // 남은 점이 한 줄로 늘어섰으면 넓이가 없으니 그만. 아니면 외곽선이 엇갈린 것
                    if (Mathf.Abs(Area(poly)) > 1e-6f) throw new System.InvalidOperationException("[로우폴리] 외곽선이 엇갈려서 면을 채울 수 없어요.");
                    return;
                }
                m.Tri(P(poly[(ear + poly.Count - 1) % poly.Count], y), P(poly[ear], y), P(poly[(ear + 1) % poly.Count], y), dir);
                poly.RemoveAt(ear);
            }
            m.Tri(P(poly[0], y), P(poly[1], y), P(poly[2], y), dir);
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}
