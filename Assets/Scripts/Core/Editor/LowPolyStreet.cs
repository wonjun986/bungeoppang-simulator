using System;
using System.Collections.Generic;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>거리 꾸미기 로우폴리 메시 (창틀, 1층 가게, 보도블록, 나무, 자동차, 천막 안쪽 뼈대). StreetBuilder가 사용</summary>
    public static class LowPolyStreet
    {
        private const float Ground = -1f;

        private static void EachWindow(Action<Vector3, bool> visit)
        {
            foreach (Vector4 s in L.BuildingSpecs)
            {
                float width = s.z * 1.6f;
                int cols = Mathf.Max(2, Mathf.FloorToInt(width / 1.3f)), rows = Mathf.FloorToInt((s.w - 1.2f) / 1.4f);
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    visit(new Vector3(s.x - width * 0.5f + (c + 0.5f) * width / cols, Ground + 1.6f + r * 1.4f, s.y), L.IsWindowOff(s, r, c));
            }
        }

        /// <summary>불 꺼진 창</summary>
        public static Mesh DarkWindows => L.Save("StreetDarkWindows", m =>
            EachWindow((p, off) => { if (off) m.Box(p + Vector3.back * 0.02f, new Vector3(0.55f, 0.7f, 0.04f)); }));

        /// <summary>창틀·창살·창턱 (모든 창)</summary>
        public static Mesh WindowFrames => L.Save("StreetWindowFrames", m => EachWindow((p, off) =>
        {
            const float w = 0.29f, h = 0.37f, t = 0.05f;
            float z = p.z - 0.045f;
            m.Box(new Vector3(p.x, p.y + h, z), new Vector3(w * 2f + t, t, 0.07f));
            m.Box(new Vector3(p.x, p.y - h, z - 0.03f), new Vector3(w * 2f + t * 3f, t, 0.13f));
            m.Box(new Vector3(p.x - w, p.y, z), new Vector3(t, h * 2f, 0.07f));
            m.Box(new Vector3(p.x + w, p.y, z), new Vector3(t, h * 2f, 0.07f));
            m.Box(new Vector3(p.x, p.y, z), new Vector3(0.03f, h * 2f, 0.05f));
            m.Box(new Vector3(p.x, p.y + 0.08f, z), new Vector3(w * 2f, 0.03f, 0.05f));
        }));

        // ---- 1층 가게 (건물마다 하나, 문 왼쪽) ----
        private static void EachShop(int set, int sets, Action<float, float, float> visit)
        {
            for (int i = 0; i < L.BuildingSpecs.Length; i++)
            {
                if (set >= 0 && i % sets != set) continue;
                Vector4 s = L.BuildingSpecs[i];
                visit(s.x - s.z * 0.2f, s.z * 0.98f, s.y); // 가운데 x, 폭, 앞면 z
            }
        }

        /// <summary>환한 진열창</summary>
        public static Mesh ShopGlass(int set) => L.Save($"StreetShopGlass{set}", m =>
            EachShop(set, 3, (x, w, z) => m.Box(new Vector3(x, Ground + 0.6f, z - 0.02f), new Vector3(w, 0.8f, 0.04f))));

        /// <summary>진열창 틀 + 안에 놓인 물건 그림자</summary>
        public static Mesh ShopFrames => L.Save("StreetShopFrames", m => EachShop(-1, 1, (x, w, z) =>
        {
            float f = z - 0.05f;
            m.Box(new Vector3(x, Ground + 0.12f, f - 0.02f), new Vector3(w + 0.12f, 0.24f, 0.12f));
            m.Box(new Vector3(x, Ground + 1.02f, f), new Vector3(w + 0.12f, 0.06f, 0.08f));
            for (int i = 0; i <= 3; i++) m.Box(new Vector3(x - w * 0.5f + w * i / 3f, Ground + 0.6f, f), new Vector3(0.06f, 0.84f, 0.08f));
            float[] goods = { 0.16f, 0.3f, 0.2f, 0.36f, 0.14f, 0.26f, 0.32f, 0.18f };
            for (int i = 0; i < goods.Length; i++)
            {
                float gx = x - w * 0.5f + w * (i + 0.6f) / (goods.Length + 0.2f);
                m.Box(new Vector3(gx, Ground + 0.24f + goods[i] * 0.5f, z - 0.045f), new Vector3(0.14f + (i % 3) * 0.04f, goods[i], 0.03f));
            }
        }));

        /// <summary>차양: 줄무늬 두 색을 따로</summary>
        public static Mesh ShopAwnings(int set, bool odd) => L.Save($"StreetAwning{set}{(odd ? "B" : "A")}", m => EachShop(set, 3, (x, w, z) =>
        {
            const int stripes = 9;
            float full = w + 0.24f;
            for (int i = odd ? 1 : 0; i < stripes; i += 2)
            {
                float x0 = x - full * 0.5f + full * i / stripes, x1 = x0 + full / stripes;
                Vector3 a = new Vector3(x0, Ground + 1.18f, z - 0.02f), b = new Vector3(x1, Ground + 1.18f, z - 0.02f);
                Vector3 c = new Vector3(x1, Ground + 0.98f, z - 0.62f), d = new Vector3(x0, Ground + 0.98f, z - 0.62f);
                m.DoubleQuad(a, b, c, d, Vector3.up);
                m.DoubleQuad(d, c, c + Vector3.down * 0.12f, d + Vector3.down * 0.12f, Vector3.back);
            }
        }));

        /// <summary>간판 (빛나는 판, 2층 창 밑 띠 위)</summary>
        public static Mesh ShopSigns(int set) => L.Save($"StreetSigns{set}", m =>
        {
            for (int i = 0; i < L.BuildingSpecs.Length; i++)
            {
                if (i % 3 != set) continue;
                Vector4 s = L.BuildingSpecs[i];
                // 옆으로 튀어나온 세로 간판: 문 옆 벽
                float x = s.x + s.z * 0.72f;
                m.Box(new Vector3(x, Ground + 2.25f, s.y - 0.3f), new Vector3(0.12f, 1.15f, 0.42f));
            }
        });

        /// <summary>세로 간판 테두리·글자 대신 네모 무늬·받침</summary>
        public static Mesh SignFrames => L.Save("StreetSignFrames", m =>
        {
            for (int i = 0; i < L.BuildingSpecs.Length; i++)
            {
                Vector4 s = L.BuildingSpecs[i];
                float x = s.x + s.z * 0.72f, z = s.y - 0.3f;
                foreach (float y in new[] { 1.65f, 2.85f }) m.Box(new Vector3(x, Ground + y, z), new Vector3(0.16f, 0.06f, 0.48f));
                foreach (float dz in new[] { -0.23f, 0.23f }) m.Box(new Vector3(x, Ground + 2.25f, z + dz), new Vector3(0.16f, 1.2f, 0.05f));
                m.Bar(new Vector3(x, Ground + 2.7f, s.y), new Vector3(x, Ground + 2.7f, z), 0.04f, 0.04f);
                for (int k = 0; k < 3; k++)
                    m.Box(new Vector3(x, Ground + 1.92f + k * 0.33f, z), new Vector3(0.135f, 0.17f, k % 2 == 0 ? 0.22f : 0.16f));
            }
        });

        /// <summary>건물 벽돌 무늬 (드문드문)과 옥상 물탱크·굴뚝</summary>
        public static Mesh BuildingDetails => L.Save("StreetBuildingDetails", m =>
        {
            var rnd = new System.Random(11);
            foreach (Vector4 s in L.BuildingSpecs)
            {
                float w = s.z * 1.6f;
                for (int i = 0; i < 26; i++)
                {
                    float x = s.x + ((float)rnd.NextDouble() - 0.5f) * (w - 0.5f), y = Ground + 1.4f + (float)rnd.NextDouble() * (s.w - 1.9f);
                    bool nearWindow = false;
                    EachWindow((p, off) => nearWindow |= Mathf.Abs(p.x - x) < 0.5f && Mathf.Abs(p.y - y) < 0.52f && Mathf.Approximately(p.z, s.y));
                    if (!nearWindow) m.Box(new Vector3(x, y, s.y - 0.008f), new Vector3(0.24f, 0.08f, 0.03f));
                }
                m.Box(new Vector3(s.x - w * 0.25f, Ground + s.w + 0.5f, s.y + s.z * 0.5f), new Vector3(0.9f, 0.7f, 0.9f));
            }
        });

        // ---- 길 ----
        /// <summary>보도블록 줄눈 (가판대 쪽 인도, 건너편 인도)</summary>
        public static Mesh PavingLines => L.Save("StreetPaving", m =>
        {
            const float y = Ground + 0.002f, t = 0.02f, h = 0.008f;
            void Area(float x0, float x1, float z0, float z1, float step)
            {
                int row = 0;
                for (float z = z0; z < z1 - 0.01f; z += step, row++)
                {
                    m.Box(new Vector3((x0 + x1) * 0.5f, y, z), new Vector3(x1 - x0, h, t));
                    for (float x = x0 + (row % 2) * step * 0.5f; x < x1; x += step)
                        m.Box(new Vector3(x, y, z + step * 0.5f), new Vector3(t, h, step));
                }
            }
            Area(-21f, 21f, -11.4f, 3.9f, 0.9f);
            Area(-21f, 21f, 11.05f, 12.3f, 0.625f);
        });

        /// <summary>차도 노란 선 + 횡단보도 + 맨홀</summary>
        public static Mesh RoadPaint(bool yellow) => L.Save(yellow ? "StreetRoadYellow" : "StreetRoadWhite", m =>
        {
            const float y = -1.095f;
            if (yellow)
            {
                foreach (float z in new[] { 4.45f, 10.6f }) m.Box(new Vector3(0f, y, z), new Vector3(60f, 0.01f, 0.08f));
                return;
            }
            for (int i = 0; i < 9; i++) m.Box(new Vector3(-9.2f, y, 4.9f + i * 0.65f), new Vector3(2.2f, 0.012f, 0.34f));
        });

        // ---- 가로수 (바닥 y 0) ----
        public static Mesh TreeTrunk => L.Save("StreetTreeTrunk", m =>
        {
            m.Loft(new[] { new Vector3(0f, 0.09f, 0.09f), new Vector3(1.1f, 0.055f, 0.055f) }, 7, Vector3.zero);
            m.Box(new Vector3(0f, 0.05f, 0f), new Vector3(0.7f, 0.1f, 0.7f));
        });

        public static Mesh TreeLeaves => L.Save("StreetTreeLeaves", m =>
        {
            m.Sphere(new Vector3(0f, 1.55f, 0f), new Vector3(0.6f, 0.62f, 0.55f), 9, 6);
            m.Sphere(new Vector3(0.32f, 1.25f, -0.12f), new Vector3(0.36f, 0.34f, 0.34f), 8, 5);
            m.Sphere(new Vector3(-0.34f, 1.32f, -0.05f), new Vector3(0.34f, 0.33f, 0.34f), 8, 5);
        });

        /// <summary>가로수에 감은 전구</summary>
        public static Mesh TreeLights => L.Save("StreetTreeLights", m =>
        {
            for (int i = 0; i < 26; i++)
            {
                float t = i / 25f, a = t * Mathf.PI * 9f, y = Mathf.Lerp(-0.85f, 0.85f, t);
                float r = Mathf.Sqrt(Mathf.Max(0.02f, 1f - y * y));
                m.Sphere(new Vector3(Mathf.Cos(a) * r * 0.64f, 1.52f + y * 0.62f, Mathf.Sin(a) * r * 0.6f), Vector3.one * 0.035f, 5, 3);
            }
        });

        // ---- 자동차 (바닥 y 0, 길이 x 2.6) ----
        public static Mesh CarBody => L.Save("StreetCarBody", m =>
        {
            m.TaperBox(new Vector3(0f, 0.22f, 0f), new Vector2(2.6f, 1.15f), new Vector2(2.5f, 1.08f), 0.42f);
            m.TaperBox(new Vector3(-0.08f, 0.64f, 0f), new Vector2(1.6f, 1.04f), new Vector2(1.15f, 0.9f), 0.46f);
        });

        public static Mesh CarGlass => L.Save("StreetCarGlass", m =>
        {
            foreach (float s in new[] { -1f, 1f })
            {
                m.Quad(new Vector3(-0.76f, 0.7f, s * 0.522f), new Vector3(-0.13f, 0.7f, s * 0.522f), new Vector3(-0.13f, 1.02f, s * 0.475f), new Vector3(-0.6f, 1.02f, s * 0.475f), Vector3.forward * s);
                m.Quad(new Vector3(-0.05f, 0.7f, s * 0.522f), new Vector3(0.6f, 0.7f, s * 0.522f), new Vector3(0.45f, 1.02f, s * 0.475f), new Vector3(-0.05f, 1.02f, s * 0.475f), Vector3.forward * s);
            }
        });

        public static Mesh CarDark => L.Save("StreetCarDark", m =>
        {
            foreach (float x in new[] { -0.8f, 0.8f })
            foreach (float z in new[] { -0.5f, 0.5f })
                m.Append(new LowPolyMesh().Cylinder(Vector3.zero, 0.25f, 0.2f, 12), new Vector3(x, 0.25f, z), new Vector3(90f, 0f, 0f), Vector3.one);
            m.Box(new Vector3(0f, 0.27f, 0f), new Vector3(2.64f, 0.1f, 1.17f));
        });

        public static Mesh CarLights => L.Save("StreetCarLights", m =>
        {
            foreach (float z in new[] { -0.38f, 0.38f }) m.Box(new Vector3(1.28f, 0.47f, z), new Vector3(0.05f, 0.12f, 0.2f));
        });

        // ---- 천막 안쪽 ----
        /// <summary>쇠 뼈대: 용마루·처마·서까래</summary>
        public static Mesh TentFrame => L.Save("TentFrame", m =>
        {
            const float x = 5f, ridgeY = 2.99f, eaveY = 2.4f, back = -2.72f, front = 1.82f, ridge = -0.45f, t = 0.05f;
            m.Bar(new Vector3(-x, ridgeY, ridge), new Vector3(x, ridgeY, ridge), t, t);
            foreach (float z in new[] { back, front }) m.Bar(new Vector3(-x, eaveY, z), new Vector3(x, eaveY, z), t, t);
            for (int i = 0; i < 5; i++)
            {
                float px = -x + i * x * 0.5f;
                m.Bar(new Vector3(px, ridgeY, ridge), new Vector3(px, eaveY, front), t * 0.8f, t * 0.8f);
                m.Bar(new Vector3(px, ridgeY, ridge), new Vector3(px, eaveY, back), t * 0.8f, t * 0.8f);
            }
        });

        // 앞 처마를 따라 늘어진 줄전구
        private const int Spans = 6;
        private static Vector3 GarlandPoint(float t)
        {
            float u = t - Mathf.Floor(t);
            return new Vector3(-4.9f + t * 9.8f / Spans, 2.36f - 0.72f * u * (1f - u), 1.74f);
        }

        public static Mesh GarlandWire => L.Save("TentGarlandWire", m =>
        {
            for (int i = 0; i < Spans * 6; i++) m.Bar(GarlandPoint(i / 6f), GarlandPoint((i + 1) / 6f), 0.012f, 0.012f);
        });

        public static Mesh GarlandBulbs => L.Save("TentGarlandBulbs", m =>
        {
            for (int i = 0; i < Spans * 4; i++)
                m.Sphere(GarlandPoint((i + 0.5f) / 4f) + Vector3.down * 0.045f, new Vector3(0.032f, 0.042f, 0.032f), 6, 4);
        });
    }
}
