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
