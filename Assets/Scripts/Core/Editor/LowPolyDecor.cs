using System.Collections.Generic;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>집 꾸미기 물건 로우폴리 메시와 색 (바닥 y 0, 앞이 -Z). HomeDecorBuilder가 사용</summary>
    internal static class LowPolyDecor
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

        public static readonly Color TreeLight = new Color(0.3f, 0.56f, 0.33f);
        public static readonly Color Pebble = new Color(0.76f, 0.72f, 0.68f);
        public static readonly Color WaterPlant = new Color(0.5f, 0.75f, 0.35f);
        public static readonly Color TvTape = new Color(0.24f, 0.22f, 0.27f);

        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector2 P(float radius, float y) => new Vector2(radius, y);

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
        private const int Tiers = 6, Tips = 11;

        // 층마다: 가지 끝 높이, 꼭대기 높이, 가지 끝까지의 반지름
        private static Vector3 Tier(int i) => V(0.36f + i * 0.215f, 0.36f + i * 0.215f + 0.42f - i * 0.018f, 0.5f - i * 0.075f);

        // 가지 끝 (k), 가지 사이 골 (k + 0.5)
        private static Vector3 Branch(int tier, float k, float reach, float droop)
        {
            Vector3 t = Tier(tier);
            k = Mathf.Repeat(k, Tips); // 한 바퀴 돌면 같은 자리
            float a = (k + tier * 0.5f) * Mathf.PI * 2f / Tips, uneven = 1f + 0.06f * Mathf.Sin(k * 5.3f + tier * 2.1f);
            return V(Mathf.Cos(a) * t.z * reach * uneven, t.x + droop, Mathf.Sin(a) * t.z * reach * uneven);
        }

        /// <summary>끝이 처진 가지가 층층이 겹친 잎. tips = 밝은 가지 끝만</summary>
        public static Mesh TreeLeaves(bool tips) => L.Save(tips ? "DecorTreeTips" : "DecorTreeLeaves", m =>
        {
            for (int i = 0; i < Tiers; i++)
            {
                Vector3 t = Tier(i);
                Vector3 top = Vector3.up * t.y, under = Vector3.up * (t.x + 0.1f);
                for (int k = 0; k < Tips; k++)
                {
                    // 가지 하나: 등줄기를 따라 접힘
                    Vector3 tip = Branch(i, k, 1f, 0f), l = Branch(i, k - 0.5f, 0.76f, 0.075f), r = Branch(i, k + 0.5f, 0.76f, 0.075f), ridge = Vector3.Lerp(tip, top, 0.42f) + Vector3.up * 0.035f;
                    Vector3 o = V(tip.x, 0.4f, tip.z);
                    Vector3 cut = Vector3.Lerp(tip, ridge, 0.34f), cl = Vector3.Lerp(tip, l, 0.42f), cr = Vector3.Lerp(tip, r, 0.42f);
                    if (tips)
                    {
                        m.Tri(tip, cut, cl, o);
                        m.Tri(tip, cut, cr, o);
                        continue;
                    }
                    m.Quad(cl, cut, ridge, l, o);
                    m.Quad(cr, cut, ridge, r, o);
                    m.Tri(l, ridge, top, o);
                    m.Tri(r, ridge, top, o);
                    m.Quad(under, l, tip, r, Vector3.down);
                }
            }
        });

        public static Mesh TreeTrunk => L.Save("DecorTreeTrunk", m => m.Lathe(new[] { P(0.075f, 0.2f), P(0.062f, 0.3f), P(0.055f, 0.6f) }, 8));

        /// <summary>천을 두른 화분</summary>
        public static Mesh TreePot => L.Save("DecorTreePot", m => m.Lathe(new[]
        {
            P(0f, 0f), P(0.155f, 0f), P(0.165f, 0.012f), P(0.2f, 0.18f), P(0.214f, 0.186f), P(0.22f, 0.2f), P(0.22f, 0.246f), P(0.21f, 0.252f), P(0.19f, 0.25f), P(0.185f, 0.225f), P(0f, 0.232f)
        }, 16));

        /// <summary>가지를 따라 늘어뜨린 금색 줄</summary>
        public static Mesh TreeGarland => L.Save("DecorTreeGarland", m =>
        {
            for (int i = 0; i < Tiers; i += 2)
            {
                var path = new List<Vector3>();
                for (int k = 0; k <= Tips * 5; k++) // 가지 등에 걸치고 사이에서 둥글게 처짐
                {
                    float sag = Mathf.Sin(Mathf.PI * (k % 5) / 5f);
                    path.Add(Branch(i, k / 5f, 0.89f, 0.09f - 0.062f * sag));
                }
                S.Tube(m, path, 0.0095f, 5, Vector3.up);
            }
        });

        /// <summary>가지 끝에 매단 공 (set 0~2: 색마다 따로)</summary>
        public static Mesh TreeBalls(int set) => L.Save($"DecorTreeBalls{set}", m =>
        {
            for (int i = 0; i < Tiers - 1; i++)
            for (int k = i % 2; k < Tips; k += 2)
                if ((k / 2 + i) % 3 == set) m.Sphere(Branch(i, k, 0.95f, -0.035f), Vector3.one * (0.038f - i * 0.002f), 9, 6);
        });

        /// <summary>공을 매단 고리</summary>
        public static Mesh TreeHooks => L.Save("DecorTreeHooks", m =>
        {
            for (int i = 0; i < Tiers - 1; i++)
            for (int k = i % 2; k < Tips; k += 2)
                m.Cylinder(Branch(i, k, 0.95f, 0.004f - i * 0.002f), 0.012f, 0.02f, 6);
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
            m.Slab(points, Vector2.zero, 0f, 0.038f, 0.12f);
        });

        /// <summary>선물 상자 (한 변 1): 몸과 살짝 큰 뚜껑</summary>
        public static Mesh GiftBox => L.Save("DecorGiftBox", m =>
        {
            m.TaperBox(Vector3.zero, new Vector2(0.94f, 0.94f), new Vector2(0.96f, 0.96f), 0.76f);
            O.Prism(m, O.Rect(1.04f, 1.04f, 0.03f), 0.72f, 1f, 0.03f);
        });

        /// <summary>선물 리본: 띠 두 줄과 고리 넷, 꼬리 둘</summary>
        public static Mesh GiftRibbon => L.Save("DecorGiftRibbon", m =>
        {
            m.Box(V(0f, 0.51f, 0f), V(0.17f, 1.02f, 1.07f));
            m.Box(V(0f, 0.51f, 0f), V(1.07f, 1.02f, 0.17f));
            foreach (float turn in new[] { 25f, 115f, 205f, 295f })
            {
                var loop = new LowPolyMesh();
                var p = new[] { V(0f, 1.03f, 0f), V(0.2f, 1.13f, 0f), V(0.4f, 1.27f, 0f), V(0.38f, 1.37f, 0f), V(0.2f, 1.3f, 0f), V(0f, 1.07f, 0f) };
                for (int i = 0; i + 1 < p.Length; i++) loop.Bar(p[i], p[i + 1], 0.17f, 0.03f);
                m.Append(loop, Vector3.zero, new Vector3(0f, turn, 0f), Vector3.one);
            }
            foreach (float s in Sides) m.Bar(V(0f, 1.04f, 0f), V(s * 0.3f, 1.035f, 0.38f), 0.12f, 0.025f);
            m.Sphere(V(0f, 1.1f, 0f), V(0.09f, 0.075f, 0.09f), 8, 5);
        });

        // ---- TV (받침장 + 옛날 TV, 폭 1.1 × 높이 약 1) ----
        public static Mesh TvStand => L.Save("DecorTvStand", m =>
        {
            O.Prism(m, O.Rect(1.12f, 0.44f, 0.03f), 0.335f, 0.385f, 0.014f);
            m.Box(V(0f, 0.13f, 0.005f), V(1f, 0.03f, 0.37f));
            m.Box(V(0f, 0.23f, 0.18f), V(1f, 0.21f, 0.015f)); // 뒤판
            foreach (float s in Sides)
            {
                m.Box(V(s * 0.5f, 0.225f, 0f), V(0.04f, 0.24f, 0.38f));
                foreach (float z in new[] { -0.15f, 0.15f }) m.TaperBox(V(s * 0.5f, 0f, z), new Vector2(0.036f, 0.036f), new Vector2(0.056f, 0.056f), 0.12f);
            }
        });

        /// <summary>받침장에 꽂힌 비디오테이프</summary>
        public static Mesh TvTapes => L.Save("DecorTvTapes", m =>
        {
            for (int i = 0; i < 5; i++) m.Box(V(0.26f + i * 0.034f, 0.215f, -0.03f - (i * 3 % 4) * 0.01f), V(0.03f, 0.14f, 0.2f));
            m.Append(new LowPolyMesh().Box(Vector3.zero, V(0.03f, 0.14f, 0.2f)), V(0.222f, 0.214f, -0.03f), new Vector3(0f, 0f, 14f), Vector3.one);
            m.Box(V(-0.2f, 0.18f, -0.02f), V(0.46f, 0.07f, 0.26f)); // 비디오 재생기
        });

        public static Mesh TvTapeLabels => L.Save("DecorTvTapeLabels", m =>
        {
            for (int i = 0; i < 5; i++) m.Box(V(0.26f + i * 0.034f, 0.225f, -0.131f - (i * 3 % 4) * 0.01f), V(0.02f, 0.085f, 0.002f));
            m.Box(V(-0.26f, 0.19f, -0.151f), V(0.2f, 0.02f, 0.003f));
            for (int i = 0; i < 3; i++) m.Box(V(-0.08f + i * 0.035f, 0.17f, -0.151f), V(0.022f, 0.012f, 0.004f));
        });

        /// <summary>브라운관 TV: 둥근 앞판, 뒤로 갈수록 좁아지는 몸</summary>
        public static Mesh TvBody => L.Save("DecorTvBody", m =>
        {
            S.Panel(m, 0f, 0.685f, 0.06f, 0.86f, 0.55f, 0.215f, 0.035f, 0.018f);
            m.Append(new LowPolyMesh().TaperBox(Vector3.zero, new Vector2(0.8f, 0.49f), new Vector2(0.5f, 0.34f), 0.13f), V(0f, 0.685f, 0.055f), new Vector3(90f, 0f, 0f), Vector3.one);
            foreach (float s in Sides) m.TaperBox(V(s * 0.3f, 0.383f, -0.02f), new Vector2(0.06f, 0.16f), new Vector2(0.09f, 0.2f), 0.035f);
        });

        /// <summary>화면 둘레 검은 틀·스피커·숫자판</summary>
        public static Mesh TvBezel => L.Save("DecorTvBezel", m =>
        {
            S.Panel(m, -0.09f, 0.69f, -0.15f, 0.62f, 0.47f, 0.014f, 0.05f, 0.006f);
            S.Panel(m, 0.325f, 0.69f, -0.15f, 0.155f, 0.47f, 0.009f, 0.015f, 0.004f);
        });

        /// <summary>가운데가 볼록한 화면</summary>
        public static Mesh TvScreen => L.Save("DecorTvScreen", m =>
        {
            const int nx = 10, ny = 8;
            Vector3 At(int i, int j)
            {
                float u = Mathf.Lerp(-1f, 1f, i / (float)nx), v = Mathf.Lerp(-1f, 1f, j / (float)ny);
                return V(-0.09f + u * Mathf.Sqrt(1f - v * v * 0.09f) * 0.285f, 0.69f + v * Mathf.Sqrt(1f - u * u * 0.09f) * 0.212f, -0.1655f - 0.014f * (1f - u * u) * (1f - v * v));
            }
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < ny; j++) m.Quad(At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1), Vector3.back);
        });

        /// <summary>채널 손잡이·스피커 살·안테나</summary>
        public static Mesh TvKnobs => L.Save("DecorTvKnobs", m =>
        {
            foreach (float y in new[] { 0.845f, 0.735f })
            {
                m.Append(new LowPolyMesh().Lathe(new[] { P(0.043f, 0f), P(0.043f, 0.008f), P(0.034f, 0.012f), P(0.031f, 0.034f), P(0f, 0.036f) }, 14), V(0.325f, y, -0.158f), new Vector3(-90f, 0f, 0f), Vector3.one);
                m.Bar(V(0.325f, y, -0.195f), V(0.325f + (y > 0.8f ? 0.018f : -0.014f), y + 0.022f, -0.195f), 0.008f, 0.006f, Vector3.back);
            }
            for (int i = 0; i < 6; i++) S.Panel(m, 0.325f, 0.63f - i * 0.026f, -0.158f, 0.115f, 0.011f, 0.007f, 0.003f, 0.002f);
            m.Lathe(new[] { P(0.055f, 0.955f), P(0.05f, 0.975f), P(0.03f, 0.985f), P(0f, 0.988f) }, 10, V(0f, 0f, -0.02f));
            foreach (float s in Sides)
            {
                Vector3 a = V(s * 0.015f, 0.98f, -0.02f), b = V(s * 0.25f, 1.27f, 0.02f);
                S.Tube(m, new[] { a, Vector3.Lerp(a, b, 0.48f), Vector3.Lerp(a, b, 0.5f), b }, new[] { 0.0085f, 0.0085f, 0.0052f, 0.0052f }, 6);
                m.Sphere(b, Vector3.one * 0.013f, 7, 5);
            }
        });

        // ---- 꼬마전구 (북쪽 벽 위, 가운데 기준 폭 5.7) ----
        private const int Spans = 5, BulbsPerSpan = 5;
        private const float SpanWidth = 1.14f, Sag = 0.17f;

        private static Vector3 WirePoint(float t) // t: 0 ~ Spans
        {
            float u = t - Mathf.Floor(t);
            return V((t - Spans * 0.5f) * SpanWidth, -4f * Sag * u * (1f - u), 0f);
        }

        private static Vector3 BulbAt(int i) => WirePoint((i + 0.5f) / BulbsPerSpan);
        // 전구마다 조금씩 다른 쪽으로 기욺
        private static Vector3 BulbTilt(int i) => new Vector3((i * 7 % 5 - 2) * 6f, 0f, (i * 3 % 5 - 2) * 9f);

        /// <summary>전깃줄·소켓·벽 못</summary>
        public static Mesh LightsWire => L.Save("DecorLightsWire", m =>
        {
            const int perSpan = 8;
            var path = new List<Vector3>();
            for (int i = 0; i <= Spans * perSpan; i++) path.Add(WirePoint(i / (float)perSpan));
            S.Tube(m, path, 0.0065f, 5);
            var socket = new LowPolyMesh().Lathe(new[] { P(0f, 0.012f), P(0.014f, 0.01f), P(0.0165f, -0.012f), P(0.018f, -0.03f), P(0f, -0.03f) }, 8);
            for (int i = 0; i < Spans * BulbsPerSpan; i++) m.Append(socket, BulbAt(i), BulbTilt(i), Vector3.one);
            for (int i = 0; i <= Spans; i++) m.Bar(WirePoint(i) + V(0f, 0.004f, -0.018f), WirePoint(i) + V(0f, 0.004f, 0.05f), 0.016f, 0.016f);
        });

        /// <summary>끝이 뾰족한 전구 (set 0~3: 색마다 따로)</summary>
        public static Mesh LightsBulbs(int set) => L.Save($"DecorLightsBulbs{set}", m =>
        {
            var bulb = new LowPolyMesh().Lathe(new[] { P(0.012f, -0.026f), P(0.026f, -0.04f), P(0.031f, -0.056f), P(0.026f, -0.078f), P(0.013f, -0.1f), P(0f, -0.112f) }, 9);
            for (int i = 0; i < Spans * BulbsPerSpan; i++)
                if (i % 4 == set) m.Append(bulb, BulbAt(i), BulbTilt(i), Vector3.one);
        });

        // ---- 붕어빵 네온 (벽에 거는 것, 가운데 기준 1 × 0.56) ----
        private static void Neon(LowPolyMesh m, params Vector2[] points)
        {
            var path = new List<Vector3>();
            foreach (Vector2 p in points) path.Add(V(p.x, p.y, -0.04f));
            S.Tube(m, path, 0.0125f, 7);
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
            Neon(m, Arc(new Vector2(0.09f, 0f), 0.31f, 0.18f, -162f, 162f, 28));
            var top = new Vector2(-0.205f, 0.056f);
            Neon(m, top, new Vector2(-0.3f, 0.115f), new Vector2(-0.4f, 0.17f), new Vector2(-0.412f, 0.155f), new Vector2(-0.355f, 0.02f), new Vector2(-0.35f, 0f),
                new Vector2(-0.355f, -0.02f), new Vector2(-0.412f, -0.155f), new Vector2(-0.4f, -0.17f), new Vector2(-0.3f, -0.115f), new Vector2(top.x, -top.y));
        });

        /// <summary>비늘·눈·입</summary>
        public static Mesh NeonDetail => L.Save("DecorNeonDetail", m =>
        {
            foreach (float x in new[] { -0.08f, 0.03f }) Neon(m, Arc(new Vector2(x, 0f), 0.06f, 0.1f, -70f, 70f, 10));
            Neon(m, Arc(new Vector2(0.17f, 0f), 0.05f, 0.14f, 110f, 250f, 10));
            Neon(m, Arc(new Vector2(0.27f, 0.05f), 0.024f, 0.024f, 0f, 360f, 12));
            Neon(m, new Vector2(0.38f, -0.035f), new Vector2(0.3f, -0.055f));
        });

        /// <summary>네온 판: 모서리를 둥글린 판과 뒤로 나온 받침</summary>
        public static Mesh NeonPanel => L.Save("DecorNeonBoard", m => S.Panel(m, 0f, 0f, 0.015f, 1f, 0.52f, 0.03f, 0.05f, 0.008f));

        /// <summary>관을 잡은 쇠고리·판 나사·전선과 스위치</summary>
        public static Mesh NeonClips => L.Save("DecorNeonClips", m =>
        {
            foreach (Vector2 p in new[] { new Vector2(0.09f, 0.18f), new Vector2(0.09f, -0.18f), new Vector2(0.4f, 0f), new Vector2(-0.3f, 0.115f), new Vector2(-0.3f, -0.115f) })
                m.Box(V(p.x, p.y, -0.03f), V(0.022f, 0.022f, 0.034f));
            foreach (float x in Sides)
            foreach (float y in Sides) m.Sphere(V(x * 0.455f, y * 0.215f, -0.017f), V(0.012f, 0.012f, 0.006f), 7, 4);
            S.Tube(m, S.Smooth(new[] { V(-0.44f, -0.25f, 0.004f), V(-0.45f, -0.34f, 0f), V(-0.42f, -0.46f, 0.004f), V(-0.44f, -0.66f, 0.008f), V(-0.43f, -0.85f, 0.012f), V(-0.44f, -1f, 0.012f) }, 4), 0.0065f, 5);
            m.Box(V(-0.428f, -0.42f, -0.004f), V(0.026f, 0.05f, 0.02f));
        });
    }
}
