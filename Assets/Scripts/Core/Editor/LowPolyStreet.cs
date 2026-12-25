using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>거리 꾸미기 로우폴리 메시 (보도블록, 나무, 자동차, 천막 안쪽 뼈대). StreetBuilder가 사용. 건물은 LowPolyShops·LowPolyFacades</summary>
    public static class LowPolyStreet
    {
        private const float Ground = -1f;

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
