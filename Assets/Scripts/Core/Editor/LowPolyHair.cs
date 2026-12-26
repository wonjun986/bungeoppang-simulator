using System;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>머리카락 메시: 정수리에서 흘러내리는 다발로 만듦 (손님 가운데 기준, 앞이 -Z). 각도 0 = 앞, 90 = +X 쪽</summary>
    internal static class LowPolyHair
    {
        // 머리를 감싸는 둥근 틀. 이보다 아래는 곧게 내려옴
        private static readonly Vector3 Center = new Vector3(0f, 0.625f, 0.012f);
        private const float Rx = 0.213f, Ry = 0.214f, Rz = 0.209f;

        // 꺾인 선 위의 값. points = (각도, 값)
        private static float Line(float x, params Vector2[] points)
        {
            for (int i = 0; i + 1 < points.Length; i++)
                if (x <= points[i + 1].x) return Mathf.Lerp(points[i].y, points[i + 1].y, Mathf.InverseLerp(points[i].x, points[i + 1].x, x));
            return points[points.Length - 1].y;
        }

        private static Vector2 P(float x, float y) => new Vector2(x, y);

        /// <summary>
        /// 머리 전체를 덮는 다발. bottom = 앞에서 몇 도 떨어진 곳마다 머리카락 끝 높이, width = 틀 아래로 내려온 깊이마다 폭 배율.
        /// 다발 가운데가 볼록하고 끝이 뾰족함
        /// </summary>
        private static void Locks(LowPolyMesh m, float from, float to, int locks, Func<float, float> bottom, Func<float, float> width, float point, float swirl)
        {
            const int rows = 7;
            const float puff = 0.015f;
            S.Sheet(m, locks * 2, rows, 0.016f, (i, j) =>
            {
                float a = Mathf.Lerp(from, to, i / (locks * 2f)), t = j / (float)rows, front = Mathf.Abs(Mathf.DeltaAngle(0f, a));
                bool middle = i % 2 == 1;
                float brow = 1f - Mathf.InverseLerp(40f, 64f, front); // 이마 쪽은 골이 얕고 살짝 떠 있음 (머리가 비쳐 나오지 않게)
                float end = bottom(front) + (middle ? 0f : point * Mathf.Lerp(1f, 0.35f, brow)), arc = Mathf.PI * 0.5f * Ry;
                float length = end >= Center.y ? Mathf.Acos((end - Center.y) / Ry) * Ry : arc + Center.y - end, u = length * t;
                float round = u < arc ? Mathf.Sin(u / Ry) : 1f, y = u < arc ? Ry * Mathf.Cos(u / Ry) : arc - u;
                float w = width(Mathf.Max(0f, -y)), lift = middle ? puff * Mathf.Sin(Mathf.Min(1f, t * 1.6f) * Mathf.PI * 0.5f) : 0.014f * brow * Mathf.Sqrt(t);
                float turn = (a + swirl * (1f - t)) * Mathf.Deg2Rad;
                return Center + new Vector3(Mathf.Sin(turn) * round * (Rx * w + lift), y, -Mathf.Cos(turn) * round * (Rz * w + lift));
            });
        }

        // 이마로 넘어오는 다발 하나. a0 → a1 = 시작과 끝의 각도, top → bottom = 높이
        private static void Lock(LowPolyMesh m, float a0, float a1, float top, float bottom, float width, float lift)
        {
            const int rows = 6;
            float from = Mathf.Acos(Mathf.Clamp01((top - Center.y) / Ry)), to = Mathf.Acos(Mathf.Clamp01((bottom - Center.y) / Ry));
            S.Sheet(m, 2, rows, 0.014f, (i, j) =>
            {
                float t = j / (float)rows, e = Mathf.Lerp(from, to, t);
                float w = width * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Lerp(0.28f, 1f, t))), 0.8f);
                float a = (Mathf.Lerp(a0, a1, t * (0.55f + 0.45f * t)) + (i - 1) * w) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Sin(a) * Mathf.Sin(e), Mathf.Cos(e), -Mathf.Cos(a) * Mathf.Sin(e));
                float out1 = (lift + (i == 1 ? 0.013f : 0f)) * Mathf.SmoothStep(0.1f, 1f, t * 2.5f) * Mathf.Lerp(1f, 0.55f, t); // 정수리에서는 머리에 붙음
                return Center + Vector3.Scale(way, new Vector3(Rx, Ry, Rz)) + way * out1;
            });
        }

        private static float Tucked(float depth) => 1f - 2.6f * depth * depth;
        private static float Full(float depth) => 1f + 0.13f * Mathf.Sin(Mathf.Min(1f, depth / 0.18f) * Mathf.PI * 0.5f) - 0.5f * Mathf.Max(0f, depth - 0.19f);

        /// <summary>짧은 머리: 이마와 귀가 보이고 구레나룻이 있음</summary>
        public static Mesh ShortHair => L.Save("OutfitShortHair", m =>
            Locks(m, 0f, 360f, 20, a => Line(a, P(0f, 0.7f), P(36f, 0.69f), P(50f, 0.655f), P(59f, 0.572f), P(70f, 0.56f), P(80f, 0.655f), P(101f, 0.66f), P(111f, 0.55f), P(128f, 0.475f), P(180f, 0.45f)),
                Tucked, 0.026f, 30f));

        /// <summary>긴 단발머리: 귀를 덮고 어깨 위에서 끝남</summary>
        public static Mesh LongHair => L.Save("OutfitLongHair", m =>
            Locks(m, 0f, 360f, 20, a => Line(a, P(0f, 0.705f), P(34f, 0.692f), P(48f, 0.62f), P(60f, 0.385f), P(120f, 0.355f), P(180f, 0.34f)), Full, 0.03f, 14f));

        /// <summary>뒷머리만 (군밤 모자 아래로 보이는 부분)</summary>
        public static Mesh NapeHair => L.Save("OutfitNapeHair", m =>
            Locks(m, 104f, 256f, 9, a => Line(a, P(104f, 0.56f), P(125f, 0.47f), P(180f, 0.445f)), Tucked, 0.024f, 0f));

        /// <summary>앞머리 (비니를 쓰면 모자에 가려지는 부분이라 따로)</summary>
        public static Mesh Bangs => L.Save("OutfitBangs", m =>
        {
            Lock(m, -34f, -54f, 0.822f, 0.672f, 15f, 0.012f);
            Lock(m, 40f, 56f, 0.822f, 0.67f, 15f, 0.012f);
            Lock(m, -22f, -32f, 0.826f, 0.674f, 15f, 0.02f);
            Lock(m, 26f, 38f, 0.826f, 0.676f, 14f, 0.02f);
            Lock(m, -6f, -12f, 0.83f, 0.668f, 15f, 0.027f);
            Lock(m, 8f, 16f, 0.828f, 0.678f, 15f, 0.022f);
        });

        /// <summary>가르마를 타고 옆으로 넘긴 앞머리</summary>
        public static Mesh SweptBangs => L.Save("RegularSweptBangs", m =>
        {
            Lock(m, -34f, -62f, 0.8f, 0.688f, 17f, 0.02f);
            Lock(m, -30f, 66f, 0.795f, 0.68f, 15f, 0.02f);
            Lock(m, -28f, 50f, 0.79f, 0.694f, 17f, 0.032f);
            Lock(m, -28f, 30f, 0.785f, 0.704f, 18f, 0.044f);
        });

        /// <summary>뽀글 파마머리</summary>
        public static Mesh PermHair => L.Save("RegularPermHair", m =>
        {
            var c = new Vector3(0f, 0.645f, 0.03f);
            m.Sphere(c, new Vector3(0.214f, 0.2f, 0.205f), 14, 8);
            var rng = new System.Random(7);
            foreach ((float up, int count, float face) in new[] { (-34f, 9, 100f), (-12f, 14, 74f), (12f, 14, 50f), (36f, 11, 0f), (62f, 7, 0f), (88f, 1, 0f) })
                for (int i = 0; i < count; i++)
                {
                    float az = 360f * (i + (count == 11 || count == 9 ? 0.5f : 0f)) / count;
                    if (Mathf.Abs(Mathf.DeltaAngle(0f, az)) < face) continue; // 얼굴은 비움
                    float a = az * Mathf.Deg2Rad, e = up * Mathf.Deg2Rad, r = Mathf.Lerp(0.05f, 0.066f, (float)rng.NextDouble());
                    var p = c + new Vector3(Mathf.Sin(a) * Mathf.Cos(e) * 0.214f, Mathf.Sin(e) * 0.2f, -Mathf.Cos(a) * Mathf.Cos(e) * 0.205f);
                    S.Blob(m, p, Vector3.one * r, rng, 0.05f);
                }
        });
    }
}
