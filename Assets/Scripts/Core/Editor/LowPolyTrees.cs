using System.Collections.Generic;
using UnityEngine;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 가로수 (바닥 y 0): 덩어리진 잎, 가지, 겨울이라 줄기에 감은 짚, 버팀목, 쇠 덮개, 잎 겉면을 따라 감은 전구.
    /// seed마다 모양이 조금씩 다름. 조각은 재질 이름별로 모으고, 놓는 자리와 색은 StreetBuilder
    /// </summary>
    internal static class LowPolyTrees
    {
        // 잎 덩어리: 가운데와 반지름, 재질
        private readonly struct Clump
        {
            public readonly Vector3 center, radius;
            public readonly string key;
            public Clump(Vector3 center, Vector3 radius, string key) { this.center = center; this.radius = radius; this.key = key; }
        }

        private static readonly Vector3 Heart = new Vector3(0f, 1.52f, 0f); // 잎 전체의 가운데

        public static void Build(StreetParts all, Vector3 at, int seed, float size)
        {
            var rng = new System.Random(seed);
            float Rand(float min, float max) => Mathf.Lerp(min, max, (float)rng.NextDouble());
            var t = new StreetParts();

            // 잎
            var clumps = new List<Clump> { new Clump(Heart, new Vector3(0.45f, 0.46f, 0.43f), "Leaf") };
            float turn = Rand(0f, 360f);
            void Around(int count, float distance, float y, float radius, string key)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = (turn + 360f * i / count + Rand(-9f, 9f)) * Mathf.Deg2Rad, r = radius * Rand(0.92f, 1.08f);
                    clumps.Add(new Clump(new Vector3(Mathf.Cos(a) * distance, y + Rand(-0.04f, 0.04f), Mathf.Sin(a) * distance * 0.92f), new Vector3(r, r * 0.9f, r), key));
                }
                turn += 30f;
            }
            Around(6, 0.37f, 1.3f, 0.27f, "LeafDark");
            Around(5, 0.42f, 1.55f, 0.26f, "Leaf");
            Around(4, 0.27f, 1.82f, 0.26f, "LeafLight");
            clumps.Add(new Clump(new Vector3(Rand(-0.04f, 0.04f), 1.99f, 0f), Vector3.one * 0.21f, "LeafLight"));
            foreach (Clump c in clumps) S.Blob(t[c.key], c.center, c.radius, rng, 0.09f);

            // 줄기와 가지
            float bend = Rand(-0.03f, 0.03f);
            S.Tube(t["Bark"], new[] { Vector3.zero, new Vector3(0f, 0.07f, 0f), new Vector3(bend, 0.4f, 0f), new Vector3(-bend, 0.8f, bend), new Vector3(0f, 1.12f, 0f) },
                new[] { 0.135f, 0.088f, 0.07f, 0.064f, 0.055f }, 8);
            for (int i = 0; i < 4; i++)
            {
                float a = (turn + 90f * i) * Mathf.Deg2Rad;
                var out1 = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                S.Tube(t["Bark"], new[] { new Vector3(0f, 0.86f, 0f), out1 * 0.14f + Vector3.up * 1.05f, out1 * 0.34f + Vector3.up * 1.22f }, new[] { 0.045f, 0.034f, 0.02f }, 6);
            }

            // 짚과 새끼줄
            t["Straw"].Lathe(new[] { new Vector2(0.075f, 0.36f), new Vector2(0.125f, 0.33f), new Vector2(0.1f, 0.42f), new Vector2(0.11f, 0.5f), new Vector2(0.098f, 0.58f),
                new Vector2(0.12f, 0.68f), new Vector2(0.06f, 0.66f) }, 10, new Vector3(0f, 0f, 0f));
            foreach (float y in new[] { 0.42f, 0.58f })
                t["Rope"].Lathe(new[] { new Vector2(0.09f, y - 0.014f), new Vector2(0.117f, y - 0.009f), new Vector2(0.117f, y + 0.009f), new Vector2(0.09f, y + 0.014f) }, 10);

            // 버팀목 세 개
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + 120f * i) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                S.Tube(t["Stake"], new[] { dir * 0.29f, dir * 0.055f + Vector3.up * 0.86f }, new[] { 0.021f, 0.018f }, 6);
            }
            t["Rope"].Lathe(new[] { new Vector2(0.06f, 0.775f), new Vector2(0.115f, 0.78f), new Vector2(0.11f, 0.815f), new Vector2(0.06f, 0.82f) }, 8);

            Grate(t);
            Lights(t, clumps, Rand(0f, 6f));

            Matrix4x4 place = Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * size);
            foreach (string key in t.Keys) all[key].Append(t[key], place);
        }

        // 뿌리 둘레 쇠 덮개: 네모 틀 + 바큇살 + 흙
        private static void Grate(StreetParts t)
        {
            const float half = 0.35f, y = 0.014f;
            t["Dark"].Box(new Vector3(0f, 0.008f, 0f), new Vector3(half * 2f, 0.012f, half * 2f));
            foreach (float s in new[] { -1f, 1f })
            {
                t["Iron"].Box(new Vector3(0f, y, s * half), new Vector3(half * 2f + 0.07f, 0.03f, 0.07f));
                t["Iron"].Box(new Vector3(s * half, y, 0f), new Vector3(0.07f, 0.03f, half * 2f));
            }
            for (int i = 0; i < 20; i++)
            {
                float a = 18f * i * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float reach = half / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.z));
                t["Iron"].Bar(dir * 0.17f + Vector3.up * y, dir * reach + Vector3.up * y, 0.024f, 0.02f);
            }
            t["Iron"].Lathe(new[] { new Vector2(0.21f, 0.005f), new Vector2(0.21f, 0.028f), new Vector2(0.16f, 0.028f), new Vector2(0.16f, 0.005f) }, 16);
        }

        // 잎 겉면을 따라 아래에서 위로 감은 전깃줄과 전구
        private static void Lights(StreetParts t, List<Clump> clumps, float phase)
        {
            const int bulbs = 40, steps = 4;
            Vector3 At(float k, float lift)
            {
                float y = Mathf.Lerp(-0.72f, 0.94f, k), a = phase + k * Mathf.PI * 9f, r = Mathf.Sqrt(1f - y * y);
                return Surface(clumps, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), lift);
            }
            for (int i = 0; i < bulbs; i++)
            {
                float k = i / (bulbs - 1f), step = 1f / (bulbs - 1f) / steps;
                t["Light"].Sphere(At(k, 0.02f), Vector3.one * 0.031f, 6, 4);
                if (i == bulbs - 1) break;
                for (int j = 0; j < steps; j++) t["Dark"].Bar(At(k + step * j, 0.012f), At(k + step * (j + 1), 0.012f), 0.01f, 0.01f);
            }
        }

        // 가운데에서 dir 쪽으로 나가다가 마지막으로 만나는 잎 겉면
        private static Vector3 Surface(List<Clump> clumps, Vector3 dir, float lift)
        {
            float far = 0f;
            foreach (Clump c in clumps)
            {
                Vector3 Unit(Vector3 v) => new Vector3(v.x / c.radius.x, v.y / c.radius.y, v.z / c.radius.z);
                Vector3 o = Unit(Heart - c.center), d = Unit(dir);
                float A = Vector3.Dot(d, d), B = Vector3.Dot(o, d), C = Vector3.Dot(o, o) - 1f, D = B * B - A * C;
                if (D > 0f) far = Mathf.Max(far, (-B + Mathf.Sqrt(D)) / A);
            }
            return Heart + dir * (far + lift);
        }
    }
}
