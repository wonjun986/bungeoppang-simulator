using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>거리 꾸미기 로우폴리 메시 (보도블록, 차선, 천막 안쪽 뼈대). StreetBuilder가 사용. 건물은 LowPolyShops·LowPolyFacades, 자동차는 LowPolyVehicles, 가로수는 LowPolyTrees</summary>
    public static class LowPolyStreet
    {
        private const float Ground = -1f;
        /// <summary>길 길이 (x). 양 끝이 안개에 가려질 만큼 길어서 차가 갑자기 나타나 보이지 않음</summary>
        public const float RoadLength = 100f;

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
                foreach (float z in new[] { 4.45f, 10.6f }) m.Box(new Vector3(0f, y, z), new Vector3(RoadLength, 0.01f, 0.08f));
                return;
            }
            for (int i = 0; i < 9; i++) m.Box(new Vector3(-9.2f, y, 4.9f + i * 0.65f), new Vector3(2.2f, 0.012f, 0.34f));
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
