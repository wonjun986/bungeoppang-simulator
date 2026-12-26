using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 로우폴리 메시 조립 도구 (에디터 전용). 면마다 정점을 따로 둬서 평면 셰이딩(각진 면)이 됨.
    /// 삼각형 방향은 "바깥 방향" 벡터로 맞추므로 감기 순서를 신경 쓰지 않아도 됨.
    /// </summary>
    public class LowPolyMesh
    {
        private readonly List<Vector3> verts = new List<Vector3>();
        private readonly List<int> tris = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return; // 넓이 0 (꼭짓점이 모인 곳)
            if (Vector3.Dot(n, outward) < 0f) (b, c) = (c, b);
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Tri(a, b, c, outward);
            Tri(a, c, d, outward);
        }

        /// <summary>양면 사각형 (천막처럼 얇은 면)</summary>
        public void DoubleQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            Quad(a, b, c, d, normal);
            Quad(a, b, c, d, -normal);
        }

        /// <summary>상자</summary>
        public LowPolyMesh Box(Vector3 center, Vector3 size) =>
            TaperBox(center - Vector3.up * size.y * 0.5f, new Vector2(size.x, size.z), new Vector2(size.x, size.z), size.y);

        /// <summary>윗면이 좁아지는 상자. bottomCenter = 바닥 가운데</summary>
        public LowPolyMesh TaperBox(Vector3 bottomCenter, Vector2 bottomSize, Vector2 topSize, float height)
        {
            Vector3 b = bottomCenter, t = bottomCenter + Vector3.up * height;
            Vector3 P(Vector3 o, Vector2 s, float sx, float sz) => o + new Vector3(s.x * 0.5f * sx, 0f, s.y * 0.5f * sz);
            Vector3 b0 = P(b, bottomSize, -1, -1), b1 = P(b, bottomSize, 1, -1), b2 = P(b, bottomSize, 1, 1), b3 = P(b, bottomSize, -1, 1);
            Vector3 t0 = P(t, topSize, -1, -1), t1 = P(t, topSize, 1, -1), t2 = P(t, topSize, 1, 1), t3 = P(t, topSize, -1, 1);
            Vector3 c = bottomCenter + Vector3.up * height * 0.5f;
            void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 s) => Quad(p, q, r, s, (p + q + r + s) * 0.25f - c);
            Face(b0, b1, b2, b3); Face(t0, t1, t2, t3);
            Face(b0, b1, t1, t0); Face(b1, b2, t2, t1); Face(b2, b3, t3, t2); Face(b3, b0, t0, t3);
            return this;
        }

        /// <summary>
        /// 세로(Y) 방향으로 단면(타원)을 이어 붙인 모양: 원기둥, 그릇, 몸통, 구 등.
        /// sections: (높이 y, x 반지름, z 반지름). 반지름 0이면 뾰족하게 모임
        /// </summary>
        public LowPolyMesh Loft(IList<Vector3> sections, int sides, Vector3 offset, bool capBottom = true, bool capTop = true,
            float angleOffsetDeg = 0f, bool doubleSided = false)
        {
            Vector3 Ring(int s, int k)
            {
                float a = (angleOffsetDeg + 360f * k / sides) * Mathf.Deg2Rad;
                return offset + new Vector3(Mathf.Cos(a) * sections[s].y, sections[s].x, Mathf.Sin(a) * sections[s].z);
            }
            for (int s = 0; s < sections.Count - 1; s++)
            {
                Vector3 axis = offset + Vector3.up * (sections[s].x + sections[s + 1].x) * 0.5f;
                for (int k = 0; k < sides; k++)
                {
                    Vector3 a = Ring(s, k), b = Ring(s, k + 1), c = Ring(s + 1, k + 1), d = Ring(s + 1, k);
                    Vector3 outward = (a + b + c + d) * 0.25f - axis;
                    if (doubleSided) Quad(a, b, c, d, -outward);
                    Quad(a, b, c, d, outward);
                }
            }
            void Cap(int s, Vector3 dir)
            {
                if (sections[s].y <= 0f && sections[s].z <= 0f) return;
                Vector3 center = offset + Vector3.up * sections[s].x;
                for (int k = 0; k < sides; k++) Tri(center, Ring(s, k), Ring(s, k + 1), dir);
            }
            if (capBottom) Cap(0, Vector3.down);
            if (capTop) Cap(sections.Count - 1, Vector3.up);
            return this;
        }

        /// <summary>원기둥 (가운데 기준)</summary>
        public LowPolyMesh Cylinder(Vector3 center, float radius, float height, int sides, float angleOffsetDeg = 0f) =>
            Loft(new[] { new Vector3(-height * 0.5f, radius, radius), new Vector3(height * 0.5f, radius, radius) }, sides, center,
                angleOffsetDeg: angleOffsetDeg);

        /// <summary>로우폴리 구 (위도·경도 고리)</summary>
        public LowPolyMesh Sphere(Vector3 center, Vector3 radius, int sides = 8, int rings = 5)
        {
            var sections = new List<Vector3>();
            for (int i = 0; i <= rings; i++)
            {
                float t = Mathf.PI * i / rings;
                sections.Add(new Vector3(-Mathf.Cos(t) * radius.y, Mathf.Sin(t) * radius.x, Mathf.Sin(t) * radius.z));
            }
            return Loft(sections, sides, center, false, false);
        }

        /// <summary>
        /// 두 점 a → b를 잇는 가는 막대(사각 단면). up 방향으로 height, 옆으로 width.
        /// 철망·무늬 선·손잡이 등. a와 b가 같으면 아무것도 안 만듦
        /// </summary>
        public LowPolyMesh Bar(Vector3 a, Vector3 b, float width, float height, Vector3? upHint = null)
        {
            Vector3 dir = b - a;
            if (dir.sqrMagnitude < 1e-10f) return this;
            Vector3 up0 = upHint ?? Vector3.up;
            Vector3 side = Vector3.Cross(up0, dir).normalized;
            if (side.sqrMagnitude < 0.5f) side = Vector3.Cross(Vector3.forward, dir).normalized;
            Vector3 up = Vector3.Cross(dir, side).normalized;
            Vector3 s = side * width * 0.5f, u = up * height * 0.5f;
            Vector3 c = (a + b) * 0.5f;
            Vector3 a0 = a - s - u, a1 = a + s - u, a2 = a + s + u, a3 = a - s + u;
            Vector3 b0 = b - s - u, b1 = b + s - u, b2 = b + s + u, b3 = b - s + u;
            void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 t) => Quad(p, q, r, t, (p + q + r + t) * 0.25f - c);
            Face(a0, a1, a2, a3); Face(b0, b1, b2, b3);
            Face(a0, a1, b1, b0); Face(a1, a2, b2, b1); Face(a2, a3, b3, b2); Face(a3, a0, b0, b3);
            return this;
        }

        /// <summary>
        /// 위에서 본 외곽선(XZ)을 두께 있는 판으로: 가운데 높이(y)에서 외곽선 그대로, 위·아래 면은 bevel 비율만큼 안쪽으로 좁아짐
        /// (가장자리가 깎인 렌즈 모양). center에서 외곽선의 모든 점이 보여야 함 (별 모양까지 가능). 꼬리·지느러미 등
        /// </summary>
        public LowPolyMesh Slab(IList<Vector2> outline, Vector2 center, float y, float halfThickness, float bevel = 0.7f)
        {
            int n = outline.Count;
            Vector3 P(int i, float dy, float t)
            {
                Vector2 p = Vector2.Lerp(center, outline[i % n], t);
                return new Vector3(p.x, y + dy, p.y);
            }
            Vector3 top = new Vector3(center.x, y + halfThickness, center.y);
            Vector3 bottom = new Vector3(center.x, y - halfThickness, center.y);
            for (int i = 0; i < n; i++)
            {
                Vector3 mid0 = P(i, 0f, 1f), mid1 = P(i + 1, 0f, 1f);
                Vector3 up0 = P(i, halfThickness, bevel), up1 = P(i + 1, halfThickness, bevel);
                Vector3 dn0 = P(i, -halfThickness, bevel), dn1 = P(i + 1, -halfThickness, bevel);
                Vector2 e = outline[(i + 1) % n] - outline[i];
                Vector3 outward = new Vector3(e.y, 0f, -e.x);
                // 외곽선 감기 방향을 몰라도 바깥을 향하게: 가운데에서 멀어지는 쪽
                Vector2 m = (outline[i] + outline[(i + 1) % n]) * 0.5f - center;
                if (Vector3.Dot(outward, new Vector3(m.x, 0f, m.y)) < 0f) outward = -outward;
                Quad(mid0, mid1, up1, up0, outward + Vector3.up * 0.3f);
                Quad(mid0, mid1, dn1, dn0, outward - Vector3.up * 0.3f);
                Tri(top, up0, up1, Vector3.up);
                Tri(bottom, dn0, dn1, Vector3.down);
            }
            return this;
        }

        /// <summary>
        /// 돌려 깎은 모양 (그릇·동전·손잡이). profile = (반지름, 높이)를 겉면을 따라 적은 것: 아래 가운데 → 바깥 → 위 순서면 겉이 바깥을 봄.
        /// 테두리를 넘어 안쪽까지 이어 적으면 두께가 있는 그릇이 됨
        /// </summary>
        public LowPolyMesh Lathe(IList<Vector2> profile, int sides, Vector3 offset = default, float angleOffsetDeg = 0f)
        {
            Vector3 P(int s, int k)
            {
                float a = (angleOffsetDeg + 360f * (k % sides) / sides) * Mathf.Deg2Rad;
                return offset + new Vector3(Mathf.Cos(a) * profile[s].x, profile[s].y, Mathf.Sin(a) * profile[s].x);
            }
            for (int s = 0; s < profile.Count - 1; s++)
            {
                Vector2 d = profile[s + 1] - profile[s];
                for (int k = 0; k < sides; k++)
                {
                    float a = (angleOffsetDeg + 360f * (k + 0.5f) / sides) * Mathf.Deg2Rad;
                    Quad(P(s, k), P(s, k + 1), P(s + 1, k + 1), P(s + 1, k), new Vector3(Mathf.Cos(a) * d.y, -d.x, Mathf.Sin(a) * d.y));
                }
            }
            return this;
        }

        /// <summary>위를 보는 동그란 면. 높이는 height(가운데 0 ~ 가장자리 1, 각도 라디안) (그릇 속 내용물)</summary>
        public LowPolyMesh Disc(Vector3 center, float radius, int rings, int sides, System.Func<float, float, float> height)
        {
            Vector3 P(int r, int k)
            {
                float t = r / (float)rings, a = Mathf.PI * 2f * (k % sides) / sides;
                return center + new Vector3(Mathf.Cos(a) * t * radius, height(t, r == 0 ? 0f : a), Mathf.Sin(a) * t * radius);
            }
            for (int r = 0; r < rings; r++)
            for (int k = 0; k < sides; k++)
                Quad(P(r, k), P(r, k + 1), P(r + 1, k + 1), P(r + 1, k), Vector3.up);
            return this;
        }

        /// <summary>
        /// 겉면에 도드라진 선 (비늘 가장자리·아가미·지느러미 줄). Bar를 이어 붙인 것과 달리 꺾인 곳에 틈이 없음.
        /// path는 겉면 위의 점들, up은 겉면이 보는 쪽. tip = 양 끝의 굵기 비율 (작을수록 뾰족)
        /// </summary>
        public LowPolyMesh Ridge(IList<Vector3> path, float width, float height, Vector3 up, float tip = 0.4f, bool closed = false)
        {
            int n = path.Count;
            var lines = new Vector3[n, 4]; // 왼쪽 바닥, 왼쪽 위, 오른쪽 위, 오른쪽 바닥
            for (int i = 0; i < n; i++)
            {
                Vector3 before = path[closed ? (i + n - 1) % n : Mathf.Max(0, i - 1)], after = path[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)];
                Vector3 side = Vector3.Cross(up, after - before).normalized;
                float k = closed || n < 3 ? 1f : Mathf.Lerp(tip, 1f, Mathf.Sin(Mathf.PI * i / (n - 1f)));
                Vector3 w = side * width * 0.5f * k, h = up * height * k, sink = up * height * 0.6f;
                lines[i, 0] = path[i] - w - sink;
                lines[i, 1] = path[i] - w * 0.5f + h;
                lines[i, 2] = path[i] + w * 0.5f + h;
                lines[i, 3] = path[i] + w - sink;
            }
            for (int i = 0; i < (closed ? n : n - 1); i++)
            {
                int j = (i + 1) % n;
                Vector3 side = (lines[i, 3] - lines[i, 0]).normalized;
                Quad(lines[i, 0], lines[j, 0], lines[j, 1], lines[i, 1], up * 0.3f - side);
                Quad(lines[i, 1], lines[j, 1], lines[j, 2], lines[i, 2], up);
                Quad(lines[i, 2], lines[j, 2], lines[j, 3], lines[i, 3], up * 0.3f + side);
            }
            if (closed) return this;
            Quad(lines[0, 0], lines[0, 1], lines[0, 2], lines[0, 3], path[0] - path[1]);
            Quad(lines[n - 1, 0], lines[n - 1, 1], lines[n - 1, 2], lines[n - 1, 3], path[n - 1] - path[n - 2]);
            return this;
        }

        /// <summary>다른 메시를 변환해서 합침</summary>
        public LowPolyMesh Append(LowPolyMesh other, Matrix4x4 m)
        {
            int start = verts.Count;
            foreach (Vector3 v in other.verts) verts.Add(m.MultiplyPoint3x4(v));
            bool flip = m.determinant < 0f; // 거울 변환이면 감기 순서 뒤집기
            for (int i = 0; i < other.tris.Count; i += 3)
            {
                tris.Add(start + other.tris[i]);
                tris.Add(start + other.tris[i + (flip ? 2 : 1)]);
                tris.Add(start + other.tris[i + (flip ? 1 : 2)]);
            }
            return this;
        }

        public LowPolyMesh Append(LowPolyMesh other, Vector3 pos, Vector3 euler, Vector3 scale) =>
            Append(other, Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale));

        public void WriteTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.SetUVs(3, SmoothNormals(mesh.normals));
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// 툰 외곽선용 부드러운 법선 (UV3에 저장). 면마다 법선이 갈라진 로우폴리 메시에서
        /// 같은 위치 꼭짓점들의 법선을 평균내서, 외곽선을 부풀릴 때 모서리가 벌어지지 않게 함.
        /// 앞뒤 양면 메시처럼 평균이 0이 되면 (0,0,0): 셰이더가 원래 법선을 씀.
        /// </summary>
        private List<Vector3> SmoothNormals(Vector3[] normals)
        {
            var sums = new Dictionary<Vector3Int, Vector3>();
            var keys = new Vector3Int[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 p = verts[i] * 10000f;
                keys[i] = new Vector3Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
                sums.TryGetValue(keys[i], out Vector3 s);
                sums[keys[i]] = s + normals[i];
            }
            var result = new List<Vector3>(verts.Count);
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 s = sums[keys[i]];
                result.Add(s.sqrMagnitude > 0.0001f ? s.normalized : Vector3.zero);
            }
            return result;
        }
    }
}
