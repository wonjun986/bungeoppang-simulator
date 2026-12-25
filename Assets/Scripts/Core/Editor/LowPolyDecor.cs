using System.Collections.Generic;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>집 꾸미기 물건 로우폴리 메시와 색 (바닥 y 0, 앞이 -Z). HomeDecorBuilder가 사용</summary>
    public static class LowPolyDecor
    {
        public static readonly Color TreeGreen = new Color(0.2f, 0.45f, 0.27f);
        public static readonly Color Red = new Color(0.86f, 0.25f, 0.22f);
        public static readonly Color Gold = new Color(1f, 0.8f, 0.3f);
        public static readonly Color Green = new Color(0.4f, 0.85f, 0.45f);
        public static readonly Color Blue = new Color(0.4f, 0.65f, 1f);
        public static readonly Color TvCase = new Color(0.42f, 0.25f, 0.18f);
        public static readonly Color Water = new Color(0.35f, 0.68f, 0.85f);
        public static readonly Color Sand = new Color(0.9f, 0.8f, 0.58f);
        public static readonly Color Goldfish = new Color(1f, 0.5f, 0.15f);
        public static readonly Color NeonOrange = new Color(1f, 0.55f, 0.18f);
        public static readonly Color NeonPink = new Color(1f, 0.35f, 0.6f);
        public static readonly Color NeonBoard = new Color(0.2f, 0.17f, 0.24f);
        public static readonly Color BearFur = new Color(0.68f, 0.45f, 0.27f);
        public static readonly Color BearCream = new Color(0.95f, 0.85f, 0.68f);

        // ---- 자리 표시: 바닥에 놓인 점선 네모 (벽은 세워서 씀) ----
        public static Mesh Slot(string id, float w, float d) => L.Save($"DecorSlot_{id}", m =>
        {
            void Side(Vector3 a, Vector3 b)
            {
                int n = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(a, b) / 0.16f));
                for (int i = 0; i < n; i++)
                    m.Bar(Vector3.Lerp(a, b, (i + 0.2f) / n), Vector3.Lerp(a, b, (i + 0.8f) / n), 0.025f, 0.012f, Vector3.up);
            }
            float x = w * 0.5f, z = d * 0.5f;
            Side(new Vector3(-x, 0.01f, -z), new Vector3(x, 0.01f, -z));
            Side(new Vector3(x, 0.01f, -z), new Vector3(x, 0.01f, z));
            Side(new Vector3(x, 0.01f, z), new Vector3(-x, 0.01f, z));
            Side(new Vector3(-x, 0.01f, z), new Vector3(-x, 0.01f, -z));
        });

        // ---- 크리스마스 트리 (높이 약 1.85) ----
        private static readonly Vector4[] TreeCones = // 아래 높이, 위 높이, 아래 반지름, 위 반지름
        {
            new Vector4(0.32f, 0.95f, 0.46f, 0.12f), new Vector4(0.74f, 1.32f, 0.37f, 0.08f), new Vector4(1.14f, 1.72f, 0.27f, 0.01f)
        };

        public static Mesh TreeLeaves => L.Save("DecorTreeLeaves", m =>
        {
            foreach (Vector4 c in TreeCones)
                m.Loft(new[] { new Vector3(c.x, c.z * 0.82f, c.z * 0.82f), new Vector3(c.x + 0.05f, c.z, c.z), new Vector3(c.y, c.w, c.w) }, 9, Vector3.zero);
        });

        public static Mesh TreeTrunk => L.Save("DecorTreeTrunk", m => m.Cylinder(new Vector3(0f, 0.25f, 0f), 0.06f, 0.3f, 7));

        public static Mesh TreePot => L.Save("DecorTreePot", m =>
            m.Loft(new[] { new Vector3(0f, 0.16f, 0.16f), new Vector3(0.2f, 0.21f, 0.21f), new Vector3(0.25f, 0.22f, 0.22f), new Vector3(0.25f, 0.18f, 0.18f) },
                10, Vector3.zero));

        /// <summary>트리 장식 공 (set 0~2: 색마다 따로)</summary>
        public static Mesh TreeBalls(int set) => L.Save($"DecorTreeBalls{set}", m =>
        {
            const int perCone = 9;
            for (int c = 0; c < TreeCones.Length; c++)
            for (int i = 0; i < perCone; i++)
            {
                if ((i + c) % 3 != set) continue;
                Vector4 cone = TreeCones[c];
                float t = i % 2 == 0 ? 0.12f : 0.42f;
                float a = (i + c * 0.5f) * Mathf.PI * 2f / perCone;
                float r = Mathf.Lerp(cone.z, cone.w, t) + 0.012f;
                m.Sphere(new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(cone.x + 0.05f, cone.y, t), Mathf.Sin(a) * r), Vector3.one * 0.036f, 7, 5);
            }
        });

        /// <summary>별 (눕혀서 만듦, 세워서 씀)</summary>
        public static Mesh Star => L.Save("DecorStar", m =>
        {
            var points = new List<Vector2>();
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5f, r = i % 2 == 0 ? 0.13f : 0.055f;
                points.Add(new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r));
            }
            m.Slab(points, Vector2.zero, 0f, 0.03f, 0.35f);
        });

        /// <summary>선물 상자 (한 변 1)와 리본</summary>
        public static Mesh GiftRibbon => L.Save("DecorGiftRibbon", m =>
        {
            m.Box(new Vector3(0f, 0.5f, 0f), new Vector3(0.2f, 1.04f, 1.04f));
            m.Box(new Vector3(0f, 0.5f, 0f), new Vector3(1.04f, 1.04f, 0.2f));
            m.Sphere(new Vector3(-0.17f, 1.12f, 0f), new Vector3(0.18f, 0.12f, 0.1f), 6, 4);
            m.Sphere(new Vector3(0.17f, 1.12f, 0f), new Vector3(0.18f, 0.12f, 0.1f), 6, 4);
        });

        // ---- TV (받침장 + 옛날 TV, 폭 1.1 × 높이 약 1) ----
        public static Mesh TvStand => L.Save("DecorTvStand", m =>
        {
            m.Box(new Vector3(0f, 0.36f, 0f), new Vector3(1.1f, 0.05f, 0.42f));
            m.Box(new Vector3(0f, 0.12f, 0f), new Vector3(1.04f, 0.04f, 0.38f));
            foreach (float x in new[] { -0.5f, 0.5f }) m.Box(new Vector3(x, 0.18f, 0f), new Vector3(0.05f, 0.36f, 0.38f));
        });

        public static Mesh TvBody => L.Save("DecorTvBody", m =>
        {
            m.Box(new Vector3(0f, 0.68f, 0.01f), new Vector3(0.84f, 0.54f, 0.32f));
            foreach (float x in new[] { -0.3f, 0.3f }) m.Box(new Vector3(x, 0.4f, 0f), new Vector3(0.08f, 0.04f, 0.2f));
        });

        public static Mesh TvScreen => L.Save("DecorTvScreen", m => m.Box(new Vector3(-0.09f, 0.69f, -0.157f), new Vector3(0.56f, 0.42f, 0.02f)));

        /// <summary>손잡이·스피커·안테나</summary>
        public static Mesh TvKnobs => L.Save("DecorTvKnobs", m =>
        {
            foreach (float y in new[] { 0.84f, 0.73f }) m.Sphere(new Vector3(0.31f, y, -0.16f), new Vector3(0.04f, 0.04f, 0.025f), 8, 4);
            for (int i = 0; i < 4; i++) m.Box(new Vector3(0.31f, 0.6f - i * 0.045f, -0.153f), new Vector3(0.11f, 0.016f, 0.012f));
            foreach (float s in new[] { -1f, 1f })
            {
                m.Bar(new Vector3(0f, 0.95f, 0.02f), new Vector3(s * 0.24f, 1.24f, 0.04f), 0.014f, 0.014f);
                m.Sphere(new Vector3(s * 0.24f, 1.24f, 0.04f), Vector3.one * 0.02f, 6, 4);
            }
        });

        // ---- 금붕어 어항 (폭 0.5 × 높이 0.36 × 깊이 0.28, 유리는 안 그림) ----
        public static Mesh AquariumFrame => L.Save("DecorAquariumFrame", m =>
        {
            const float x = 0.25f, z = 0.14f, h = 0.35f, t = 0.018f;
            m.Box(new Vector3(0f, 0.012f, 0f), new Vector3(x * 2f + t, 0.024f, z * 2f + t));
            foreach (float sx in new[] { -x, x })
            foreach (float sz in new[] { -z, z }) m.Box(new Vector3(sx, h * 0.5f, sz), new Vector3(t, h, t));
            foreach (float sz in new[] { -z, z }) m.Box(new Vector3(0f, h, sz), new Vector3(x * 2f + t, t, t));
            foreach (float sx in new[] { -x, x }) m.Box(new Vector3(sx, h, 0f), new Vector3(t, t, z * 2f));
        });

        public static Mesh AquariumWater => L.Save("DecorAquariumWater", m =>
        {
            // 뒤와 창문 쪽 옆만 물빛 (현관·서랍장 앞에서 보면 속이 보이게)
            m.Box(new Vector3(0f, 0.175f, 0.135f), new Vector3(0.49f, 0.31f, 0.01f));
            m.Box(new Vector3(0.245f, 0.175f, 0f), new Vector3(0.01f, 0.31f, 0.27f));
        });

        public static Mesh AquariumSand => L.Save("DecorAquariumSand", m =>
        {
            m.TaperBox(new Vector3(0f, 0.022f, 0f), new Vector2(0.48f, 0.26f), new Vector2(0.44f, 0.22f), 0.03f);
            m.Sphere(new Vector3(0.13f, 0.05f, 0.05f), new Vector3(0.05f, 0.035f, 0.04f), 6, 4);
        });

        public static Mesh AquariumPlants => L.Save("DecorAquariumPlants", m =>
        {
            foreach (Vector3 p in new[] { new Vector3(-0.18f, 0.2f, 0.09f), new Vector3(-0.14f, 0.13f, 0.06f), new Vector3(0.19f, 0.16f, 0.09f), new Vector3(-0.21f, 0.12f, 0.04f) })
            {
                m.Bar(new Vector3(p.x, 0.04f, p.z), new Vector3(p.x + 0.015f, 0.04f + p.y * 0.5f, p.z), 0.022f, 0.01f);
                m.Bar(new Vector3(p.x + 0.015f, 0.04f + p.y * 0.5f, p.z), new Vector3(p.x - 0.01f, 0.04f + p.y, p.z), 0.016f, 0.01f);
            }
        });

        /// <summary>금붕어 (앞이 +Z)</summary>
        public static Mesh GoldfishMesh => L.Save("DecorGoldfish", m =>
        {
            m.Sphere(Vector3.zero, new Vector3(0.02f, 0.03f, 0.045f), 8, 6);
            m.DoubleQuad(new Vector3(0f, 0.008f, -0.036f), new Vector3(0f, 0.036f, -0.085f), new Vector3(0f, -0.036f, -0.085f), new Vector3(0f, -0.008f, -0.036f), Vector3.right);
            m.DoubleQuad(new Vector3(0f, 0.024f, 0.012f), new Vector3(0f, 0.045f, -0.012f), new Vector3(0f, 0.04f, -0.026f), new Vector3(0f, 0.018f, -0.024f), Vector3.right);
        });

        // ---- 꼬마전구 (북쪽 벽 위, 가운데 기준 폭 5.7) ----
        private const int Spans = 5;
        private const float SpanWidth = 1.14f, Sag = 0.17f;

        private static Vector3 WirePoint(float t) // t: 0 ~ Spans
        {
            float u = t - Mathf.Floor(t);
            return new Vector3((t - Spans * 0.5f) * SpanWidth, -4f * Sag * u * (1f - u), 0f);
        }

        public static Mesh LightsWire => L.Save("DecorLightsWire", m =>
        {
            const int perSpan = 6;
            for (int i = 0; i < Spans * perSpan; i++)
                m.Bar(WirePoint(i / (float)perSpan), WirePoint((i + 1) / (float)perSpan), 0.014f, 0.014f);
        });

        /// <summary>전구 (set 0~3: 색마다 따로)</summary>
        public static Mesh LightsBulbs(int set) => L.Save($"DecorLightsBulbs{set}", m =>
        {
            const int perSpan = 4;
            for (int i = 0; i < Spans * perSpan; i++)
            {
                if (i % 4 != set) continue;
                Vector3 p = WirePoint((i + 0.5f) / perSpan);
                m.Sphere(p + Vector3.down * 0.05f, new Vector3(0.036f, 0.048f, 0.036f), 7, 5);
            }
        });

        // ---- 붕어빵 네온 (벽에 거는 것, 가운데 기준 1 × 0.56) ----
        private static void Tube(LowPolyMesh m, params Vector2[] points)
        {
            for (int i = 0; i + 1 < points.Length; i++)
                m.Bar(new Vector3(points[i].x, points[i].y, -0.035f), new Vector3(points[i + 1].x, points[i + 1].y, -0.035f), 0.024f, 0.024f, Vector3.back);
        }

        private static Vector2[] Arc(Vector2 center, float rx, float ry, float fromDeg, float toDeg, int steps)
        {
            var p = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, i / (float)steps) * Mathf.Deg2Rad;
                p[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            }
            return p;
        }

        public static Mesh NeonBody => L.Save("DecorNeonBody", m =>
        {
            Tube(m, Arc(new Vector2(0.09f, 0f), 0.31f, 0.18f, -162f, 162f, 16));
            var top = new Vector2(-0.205f, 0.056f);
            Tube(m, top, new Vector2(-0.41f, 0.17f), new Vector2(-0.35f, 0f), new Vector2(-0.41f, -0.17f), new Vector2(top.x, -top.y));
        });

        /// <summary>비늘·눈·입</summary>
        public static Mesh NeonDetail => L.Save("DecorNeonDetail", m =>
        {
            foreach (float x in new[] { -0.08f, 0.03f }) Tube(m, Arc(new Vector2(x, 0f), 0.06f, 0.1f, -70f, 70f, 6));
            Tube(m, Arc(new Vector2(0.17f, 0f), 0.05f, 0.14f, 110f, 250f, 6));
            Tube(m, Arc(new Vector2(0.27f, 0.05f), 0.024f, 0.024f, 0f, 360f, 7));
            Tube(m, new Vector2(0.38f, -0.035f), new Vector2(0.3f, -0.055f));
        });

        // ---- 곰인형 (앉은 키 약 0.62) ----
        public static Mesh BearBody => L.Save("DecorBearBody", m =>
        {
            m.Sphere(new Vector3(0f, 0.19f, 0f), new Vector3(0.17f, 0.19f, 0.15f), 10, 6);
            m.Sphere(new Vector3(0f, 0.46f, -0.02f), new Vector3(0.145f, 0.13f, 0.125f), 10, 6);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Sphere(new Vector3(s * 0.11f, 0.57f, 0f), new Vector3(0.052f, 0.052f, 0.03f), 8, 5);
                m.Append(new LowPolyMesh().Sphere(Vector3.zero, new Vector3(0.052f, 0.11f, 0.055f), 7, 5), new Vector3(s * 0.17f, 0.24f, -0.06f), new Vector3(-28f, 0f, s * 24f), Vector3.one);
                m.Sphere(new Vector3(s * 0.11f, 0.07f, -0.15f), new Vector3(0.068f, 0.068f, 0.11f), 8, 5);
            }
        });

        public static Mesh BearCreamParts => L.Save("DecorBearCream", m =>
        {
            m.Sphere(new Vector3(0f, 0.19f, -0.075f), new Vector3(0.115f, 0.13f, 0.09f), 9, 5);
            m.Sphere(new Vector3(0f, 0.43f, -0.125f), new Vector3(0.062f, 0.046f, 0.042f), 8, 5);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Sphere(new Vector3(s * 0.11f, 0.57f, -0.02f), new Vector3(0.03f, 0.03f, 0.02f), 7, 4);
                m.Sphere(new Vector3(s * 0.11f, 0.07f, -0.248f), new Vector3(0.042f, 0.042f, 0.018f), 7, 4);
            }
        });

        public static Mesh BearDark => L.Save("DecorBearDark", m =>
        {
            foreach (float s in new[] { -1f, 1f }) m.Sphere(new Vector3(s * 0.054f, 0.49f, -0.135f), new Vector3(0.015f, 0.018f, 0.01f), 6, 4);
            m.Sphere(new Vector3(0f, 0.45f, -0.166f), new Vector3(0.02f, 0.014f, 0.01f), 6, 4);
        });

        public static Mesh BearScarf => L.Save("DecorBearScarf", m =>
        {
            m.Loft(new[] { new Vector3(0.32f, 0.115f, 0.11f), new Vector3(0.35f, 0.135f, 0.13f), new Vector3(0.385f, 0.115f, 0.11f) }, 10, Vector3.zero);
            m.Box(new Vector3(0.06f, 0.25f, -0.155f), new Vector3(0.055f, 0.16f, 0.025f));
        });
    }
}
