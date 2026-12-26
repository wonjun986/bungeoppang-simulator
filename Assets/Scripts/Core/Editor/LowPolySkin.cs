using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 층층이 쌓은 고리로 만든 몸 (고양이·곰인형·금붕어). 겉면 위의 자리를 (각도, 높이)로 찾을 수 있어서
    /// 줄무늬·눈·배처럼 겉에 붙는 무늬를 면이 꺾인 대로 입힐 수 있음. 각도 0 = 앞(-Z), 90 = +X 쪽
    /// </summary>
    internal class LowPolySkin
    {
        /// <summary>고리 하나: 높이와 반지름, 가운데가 옮겨진 정도</summary>
        public readonly struct Ring
        {
            public readonly float y, rx, rz, x, z;
            public Ring(float y, float rx, float rz, float z = 0f, float x = 0f) { this.y = y; this.rx = rx; this.rz = rz; this.x = x; this.z = z; }
        }

        private readonly Ring[] rings; // 아래에서 위로
        private readonly int sides;
        private readonly Matrix4x4 place;

        /// <summary>place = 만든 몸을 눕히거나 옮기는 변환</summary>
        public LowPolySkin(int sides, Matrix4x4 place, params Ring[] rings)
        {
            this.sides = sides;
            this.place = place;
            this.rings = rings;
        }

        public LowPolySkin(int sides, params Ring[] rings) : this(sides, Matrix4x4.identity, rings) { }

        private Vector3 Local(int r, int k)
        {
            float a = 360f * k / sides * Mathf.Deg2Rad;
            Ring s = rings[r];
            return new Vector3(s.x + Mathf.Sin(a) * s.rx, s.y, s.z - Mathf.Cos(a) * s.rz);
        }

        private Vector3 Corner(int r, int k) => place.MultiplyPoint3x4(Local(r, k));
        private Vector3 Middle(int r) => place.MultiplyPoint3x4(new Vector3(rings[r].x, rings[r].y, rings[r].z));

        /// <summary>몸 전체 (위아래는 막음)</summary>
        public void Build(LowPolyMesh m)
        {
            int last = rings.Length - 1;
            for (int r = 0; r < last; r++)
            for (int k = 0; k < sides; k++)
            {
                Vector3 a = Corner(r, k), b = Corner(r, k + 1), c = Corner(r + 1, k + 1), d = Corner(r + 1, k);
                m.Quad(a, b, c, d, (a + b + c + d) * 0.25f - (Middle(r) + Middle(r + 1)) * 0.5f);
            }
            for (int k = 0; k < sides; k++)
            {
                m.Tri(Middle(0), Corner(0, k), Corner(0, k + 1), Middle(0) - Middle(1));
                m.Tri(Middle(last), Corner(last, k), Corner(last, k + 1), Middle(last) - Middle(last - 1));
            }
        }

        private Vector3 LocalAt(float angle, float y)
        {
            int r = 0;
            while (r < rings.Length - 2 && y > rings[r + 1].y) r++;
            float t = Mathf.Clamp01((y - rings[r].y) / (rings[r + 1].y - rings[r].y)), k = Mathf.Repeat(angle, 360f) / 360f * sides;
            int k0 = Mathf.FloorToInt(k);
            return Vector3.Lerp(Vector3.Lerp(Local(r, k0), Local(r, k0 + 1), k - k0), Vector3.Lerp(Local(r + 1, k0), Local(r + 1, k0 + 1), k - k0), t);
        }

        /// <summary>겉면 위의 자리를 lift만큼 띄운 점</summary>
        public Vector3 At(float angle, float y, float lift = 0f) => place.MultiplyPoint3x4(LocalAt(angle, y)) + Normal(angle, y) * lift;

        /// <summary>겉면이 보는 쪽</summary>
        public Vector3 Normal(float angle, float y)
        {
            float top = rings[rings.Length - 1].y, step = (top - rings[0].y) * 0.04f, a = angle * Mathf.Deg2Rad;
            Vector3 around = LocalAt(angle + 9f, y) - LocalAt(angle - 9f, y), along = LocalAt(angle, Mathf.Min(top, y + step)) - LocalAt(angle, Mathf.Max(rings[0].y, y - step));
            Vector3 n = Vector3.Cross(around * 100f, along * 100f).normalized;
            if (Vector3.Dot(n, new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a))) < 0f) n = -n;
            return place.MultiplyVector(n).normalized;
        }

        /// <summary>겉면을 따라 그은 줄. path = (각도, 높이). 양 끝은 tip 비율로 가늘어짐</summary>
        public void Stripe(LowPolyMesh m, float width, float lift, float tip, params Vector2[] path)
        {
            const int steps = 5;
            var line = new List<Vector2>();
            for (int i = 0; i + 1 < path.Length; i++)
            for (int s = i == 0 ? 0 : 1; s <= steps; s++) line.Add(Vector2.Lerp(path[i], path[i + 1], s / (float)steps));
            int n = line.Count;
            var left = new Vector3[n];
            var right = new Vector3[n];
            var up = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 before = line[Mathf.Max(0, i - 1)], after = line[Mathf.Min(n - 1, i + 1)];
                Vector3 p = At(line[i].x, line[i].y, lift);
                up[i] = Normal(line[i].x, line[i].y);
                float w = width * 0.5f * Mathf.Lerp(tip, 1f, Mathf.Sin(Mathf.PI * i / (n - 1f)));
                Vector3 side = Vector3.Cross(up[i], (At(after.x, after.y) - At(before.x, before.y)) * 100f).normalized * w;
                left[i] = p - side;
                right[i] = p + side;
            }
            for (int i = 0; i + 1 < n; i++) m.Quad(left[i], right[i], right[i + 1], left[i + 1], up[i] + up[i + 1]);
        }

        /// <summary>겉면에 붙인 타원 (눈·코·발바닥). 크기는 실제 길이, shift = 가운데에서 옮긴 거리 (옆, 위)</summary>
        public void Spot(LowPolyMesh m, float angle, float y, Vector2 radius, float lift, Vector2 shift = default, int points = 12)
        {
            float around = (LocalAt(angle + 5f, y) - LocalAt(angle - 5f, y)).magnitude / 10f; // 1도에 몇 m
            Vector3 P(float dx, float dy) => At(angle + (shift.x + dx) / around, y + shift.y + dy, lift);
            Vector3 center = P(0f, 0f), n = Normal(angle, y);
            for (int i = 0; i < points; i++)
            {
                float a = Mathf.PI * 2f * i / points, b = Mathf.PI * 2f * (i + 1) / points;
                m.Tri(center, P(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y), P(Mathf.Cos(b) * radius.x, Mathf.Sin(b) * radius.y), n);
            }
        }

        /// <summary>겉면을 덮는 넓은 무늬 (배·가슴 털). half = 높이(0~1)마다 양옆으로 몇 도, 가운데는 bulge만큼 볼록</summary>
        public void Patch(LowPolyMesh m, float angle, float y0, float y1, Func<float, float> half, float lift, float bulge = 0f, int columns = 8, int rows = 7)
        {
            Vector3 P(int i, int j)
            {
                float v = j / (float)rows, u = Mathf.Lerp(-1f, 1f, i / (float)columns);
                return At(angle + u * half(v), Mathf.Lerp(y0, y1, v), lift + bulge * (1f - u * u) * Mathf.Sin(v * Mathf.PI));
            }
            for (int i = 0; i < columns; i++)
            for (int j = 0; j < rows; j++)
                m.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), Normal(angle, Mathf.Lerp(y0, y1, (j + 0.5f) / rows)));
        }
    }
}
