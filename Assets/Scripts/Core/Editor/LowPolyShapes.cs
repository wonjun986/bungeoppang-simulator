using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>여러 모델이 같이 쓰는 모양 도구 (에디터 전용): 구부러진 관, 울퉁불퉁한 공, 천, 끈, 니트, 푹신한 방석</summary>
    internal static class LowPolyShapes
    {
        /// <summary>점들을 지나는 부드러운 길 (점 사이를 steps로 나눔)</summary>
        public static List<Vector3> Smooth(IList<Vector3> points, int steps)
        {
            var path = new List<Vector3>();
            for (int i = 0; i + 1 < points.Count; i++)
            {
                Vector3 a = points[Mathf.Max(0, i - 1)], b = points[i], c = points[i + 1], d = points[Mathf.Min(points.Count - 1, i + 2)];
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    path.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3));
                }
            }
            path.Add(points[points.Count - 1]);
            return path;
        }

        /// <summary>
        /// 길을 따라가는 관 (줄기·꼬리·손잡이). 끝은 막고, 시작은 capStart일 때만 막음.
        /// reference = 길과 나란해지지 않는 방향 (기본 +Z. 바닥에 누운 길이면 위쪽)
        /// </summary>
        public static void Tube(LowPolyMesh m, IList<Vector3> path, IList<float> radii, int sides, Vector3? reference = null, bool capStart = false)
        {
            Vector3 r = reference ?? Vector3.forward;
            Vector3 P(int i, int k)
            {
                Vector3 dir = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 x = Vector3.Cross(dir, r).normalized, z = Vector3.Cross(x, dir);
                float a = Mathf.PI * 2f * (k % sides) / sides;
                return path[i] + (x * Mathf.Cos(a) + z * Mathf.Sin(a)) * radii[i];
            }
            for (int i = 0; i < path.Count - 1; i++)
            for (int k = 0; k < sides; k++)
            {
                Vector3 a = P(i, k), b = P(i, k + 1), c = P(i + 1, k + 1), d = P(i + 1, k);
                m.Quad(a, b, c, d, (a + b + c + d) * 0.25f - (path[i] + path[i + 1]) * 0.5f);
            }
            int last = path.Count - 1;
            for (int k = 0; k < sides; k++) m.Tri(path[last], P(last, k), P(last, k + 1), path[last] - path[last - 1]);
            if (!capStart) return;
            for (int k = 0; k < sides; k++) m.Tri(path[0], P(0, k), P(0, k + 1), path[0] - path[1]);
        }

        /// <summary>굵기가 같은 관 (양 끝을 막음)</summary>
        public static void Tube(LowPolyMesh m, IList<Vector3> path, float radius, int sides, Vector3? reference = null)
        {
            var radii = new float[path.Count];
            for (int i = 0; i < radii.Length; i++) radii[i] = radius;
            Tube(m, path, radii, sides, reference, true);
        }

        /// <summary>
        /// 푹신한 네모 (방석·베개). 가운데 기준, 두께는 위아래로 height씩. corner 0 = 네모, 1 = 동그라미.
        /// from~to(-1~1)로 가로 일부만 만들고 lift만큼 띄우면 겉에 두른 줄무늬가 됨. dent = 가운데 눌린 깊이
        /// </summary>
        public static void Puff(LowPolyMesh m, Vector2 size, float height, float corner, int steps, float dent = 0f, float from = -1f, float to = 1f, float lift = 0f)
        {
            int columns = Mathf.Max(1, Mathf.RoundToInt(steps * (to - from) * 0.5f));
            Vector3 P(int i, int j, float side)
            {
                float u = Mathf.Lerp(from, to, i / (float)columns), v = Mathf.Lerp(-1f, 1f, j / (float)steps);
                float h = height * Mathf.Sqrt(Mathf.Max(0f, (1f - u * u * u * u) * (1f - v * v * v * v))) - dent * Mathf.Exp(-(u * u + v * v) * 14f);
                float grow = 1f + lift * 0.6f / size.y;
                return new Vector3(u * Mathf.Sqrt(1f - corner * v * v * 0.5f) * size.x * 0.5f, side * (h + lift), v * Mathf.Sqrt(1f - corner * u * u * 0.5f) * size.y * 0.5f * grow);
            }
            for (int i = 0; i < columns; i++)
            for (int j = 0; j < steps; j++)
            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 a = P(i, j, side), b = P(i + 1, j, side), c = P(i + 1, j + 1, side), d = P(i, j + 1, side), o = Vector3.up * side + (a + c) * 0.4f;
                // 볼록한 쪽으로 접히게 나눔
                if ((i * 2 < columns) == (j * 2 < steps)) { m.Tri(a, b, d, o); m.Tri(b, c, d, o); }
                else { m.Tri(a, b, c, o); m.Tri(a, c, d, o); }
            }
        }

        /// <summary>
        /// 앞(-Z)을 보는 판: 모서리를 둥글리고 앞쪽을 깎음 (서랍·액자·화면). from = 뒷면의 z. backward면 뒤를 보고 from에서 +Z로 나옴.
        /// 뒷면은 안 만듦 (벽이나 다른 면에 붙이는 것)
        /// </summary>
        public static void Panel(LowPolyMesh m, float x, float y, float from, float width, float height, float depth, float corner = 0.01f, float bevel = 0.008f, bool backward = false)
        {
            var p = new LowPolyMesh();
            LowPolyOutline.Prism(p, LowPolyOutline.Rect(width, height, Mathf.Max(corner, bevel * 0.8f)), 0f, depth, bevel); // 모서리보다 많이 깎으면 외곽선이 엇갈림
            m.Append(p, new Vector3(x, y, from), new Vector3(backward ? 90f : -90f, 0f, 0f), Vector3.one);
        }

        /// <summary>얇은 천·반죽: 앞면 격자 P(가로 i, 세로 j)에 두께를 줘서 닫힌 모양으로 (닫혀 있어야 외곽선이 깨끗함)</summary>
        public static void Sheet(LowPolyMesh m, int columns, int rows, float thickness, System.Func<int, int, Vector3> P)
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

        /// <summary>길을 따라 눕힌 납작한 끈 (어깨끈·목걸이 줄). normals = 점마다 겉쪽</summary>
        public static void Ribbon(LowPolyMesh m, IList<Vector3> path, IList<Vector3> normals, float width, float thickness)
        {
            Sheet(m, 1, path.Count - 1, thickness, (i, j) =>
            {
                Vector3 along = path[Mathf.Min(j + 1, path.Count - 1)] - path[Mathf.Max(j - 1, 0)];
                return path[j] + Vector3.Cross(along * 100f, normals[j]).normalized * ((i - 0.5f) * width);
            });
        }

        /// <summary>세로 골이 있는 니트 통 (털모자·소매 단). rows = (높이, 가로 반지름, 앞뒤 반지름), depth = 골 깊이 비율</summary>
        public static void Ribbed(LowPolyMesh m, Vector3 center, int ribs, float depth, bool capTop, params Vector3[] rows)
        {
            Vector3 P(int r, int k)
            {
                float a = Mathf.PI * k / ribs, s = k % 2 == 0 ? 1f : 1f - depth;
                return center + new Vector3(Mathf.Sin(a) * rows[r].y * s, rows[r].x, -Mathf.Cos(a) * rows[r].z * s);
            }
            for (int r = 0; r + 1 < rows.Length; r++)
            for (int k = 0; k < ribs * 2; k++)
            {
                float a = Mathf.PI * (k + 0.5f) / ribs;
                Vector2 slope = new Vector2(rows[r + 1].x - rows[r].x, rows[r].y - rows[r + 1].y); // 위로 갈수록 좁아지면 위쪽을 봄
                m.Quad(P(r, k), P(r, k + 1), P(r + 1, k + 1), P(r + 1, k), new Vector3(Mathf.Sin(a) * slope.x, slope.y, -Mathf.Cos(a) * slope.x));
            }
            int last = rows.Length - 1;
            if (!capTop) return;
            for (int k = 0; k < ribs * 2; k++) m.Tri(center + Vector3.up * rows[last].x, P(last, k), P(last, k + 1), Vector3.up);
        }

        /// <summary>눕힌 고리 (목에 두른 것). tilt = 앞이 내려오는 정도, ribs = 마디마다 가늘어지는 비율</summary>
        public static void Hoop(LowPolyMesh m, Vector3 center, float rx, float rz, float radius, float tilt, int steps, int sides, float ribs = 0f)
        {
            Vector3 Middle(int i)
            {
                float a = Mathf.PI * 2f * i / steps;
                return center + new Vector3(Mathf.Sin(a) * rx, -Mathf.Cos(a) * tilt, -Mathf.Cos(a) * rz);
            }
            Vector3 P(int i, int k)
            {
                i %= steps;
                float a = Mathf.PI * 2f * i / steps, b = Mathf.PI * 2f * k / sides, r = radius * (i % 2 == 0 ? 1f : 1f - ribs);
                return Middle(i) + new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), -Mathf.Cos(a) * Mathf.Cos(b)) * r;
            }
            for (int i = 0; i < steps; i++)
            for (int k = 0; k < sides; k++)
            {
                Vector3 a = P(i, k), b = P(i + 1, k), c = P(i + 1, k + 1), d = P(i, k + 1);
                m.Quad(a, b, c, d, (a + b + c + d) * 0.25f - (Middle(i) + Middle((i + 1) % steps)) * 0.5f);
            }
        }

        /// <summary>울퉁불퉁한 공 (이십면체를 한 번 나눔): 줄무늬가 안 보여서 잎 덩어리처럼 보임</summary>
        public static void Blob(LowPolyMesh m, Vector3 center, Vector3 radius, System.Random rng, float rough)
        {
            var p = new Vector3[Ball.points.Count];
            for (int i = 0; i < p.Length; i++)
                p[i] = center + Vector3.Scale(Ball.points[i], radius) * (1f + rough * ((float)rng.NextDouble() * 2f - 1f));
            foreach (Vector3Int f in Ball.faces) m.Tri(p[f.x], p[f.y], p[f.z], (p[f.x] + p[f.y] + p[f.z]) / 3f - center);
        }

        private static readonly (List<Vector3> points, List<Vector3Int> faces) Ball = MakeBall();

        private static (List<Vector3>, List<Vector3Int>) MakeBall()
        {
            const float g = 1.618034f;
            var points = new List<Vector3>();
            foreach (float a in new[] { -1f, 1f })
            foreach (float b in new[] { -g, g })
            {
                points.Add(new Vector3(0f, a, b).normalized);
                points.Add(new Vector3(a, b, 0f).normalized);
                points.Add(new Vector3(b, 0f, a).normalized);
            }
            // 서로 이웃한 (가장 가까운) 점 셋이 면 하나
            float edge = 2f / Mathf.Sqrt(1f + g * g) * 1.01f;
            var faces = new List<Vector3Int>();
            bool Near(int i, int j) => Vector3.Distance(points[i], points[j]) < edge;
            for (int i = 0; i < 12; i++)
            for (int j = i + 1; j < 12; j++)
            for (int k = j + 1; k < 12; k++)
                if (Near(i, j) && Near(j, k) && Near(i, k)) faces.Add(new Vector3Int(i, j, k));

            var middle = new Dictionary<Vector2Int, int>();
            int Mid(int i, int j)
            {
                var key = new Vector2Int(Mathf.Min(i, j), Mathf.Max(i, j));
                if (middle.TryGetValue(key, out int n)) return n;
                points.Add(((points[i] + points[j]) * 0.5f).normalized);
                return middle[key] = points.Count - 1;
            }
            var small = new List<Vector3Int>();
            foreach (Vector3Int f in faces)
            {
                int a = Mid(f.x, f.y), b = Mid(f.y, f.z), c = Mid(f.z, f.x);
                small.Add(new Vector3Int(f.x, a, c)); small.Add(new Vector3Int(a, f.y, b)); small.Add(new Vector3Int(c, b, f.z)); small.Add(new Vector3Int(a, b, c));
            }
            return (points, small);
        }
    }
}
