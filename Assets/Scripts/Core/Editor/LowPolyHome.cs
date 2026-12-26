using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>집 색과 크기, 문틀·화분 메시. 겉모습은 LowPolyHouse, 방 안 물건은 LowPolyRoom과 LowPolyFurniture</summary>
    public static class LowPolyHome
    {
        // ---- 색 ----
        public static readonly Color Wall = new Color(0.86f, 0.76f, 0.62f);
        public static readonly Color RoofTile = new Color(0.27f, 0.36f, 0.45f);
        public static readonly Color DoorWood = new Color(0.62f, 0.3f, 0.2f);
        public static readonly Color Frame = new Color(0.36f, 0.24f, 0.17f);
        public static readonly Color Leaf = new Color(0.33f, 0.55f, 0.32f);
        public static readonly Color Pot = new Color(0.72f, 0.42f, 0.28f);

        public static readonly Color Floor = new Color(0.82f, 0.63f, 0.38f);       // 노란 장판
        public static readonly Color FloorLine = new Color(0.68f, 0.5f, 0.29f);
        public static readonly Color Wallpaper = new Color(0.93f, 0.86f, 0.72f);
        public static readonly Color Ceiling = new Color(0.94f, 0.92f, 0.87f);
        public static readonly Color Curtain = new Color(0.55f, 0.68f, 0.6f);
        public static readonly Color Mattress = new Color(0.95f, 0.93f, 0.88f);
        public static readonly Color Blanket = new Color(0.83f, 0.32f, 0.35f);
        public static readonly Color BlanketDot = new Color(1f, 0.86f, 0.55f);
        public static readonly Color BlanketPetal = new Color(1f, 0.74f, 0.72f);
        public static readonly Color BlanketLeaf = new Color(0.42f, 0.6f, 0.38f);
        public static readonly Color Pillow = new Color(0.6f, 0.75f, 0.9f);
        public static readonly Color Rug = new Color(0.45f, 0.52f, 0.68f);
        public static readonly Color RugLight = new Color(0.62f, 0.7f, 0.82f);
        public static readonly Color RugCream = new Color(0.93f, 0.87f, 0.74f);
        public static readonly Color Tea = new Color(0.62f, 0.36f, 0.14f);
        public static readonly Color Soil = new Color(0.27f, 0.19f, 0.15f);
        public static readonly Color RoomLeaf = new Color(0.38f, 0.62f, 0.36f);
        public static readonly Color PhotoSky = new Color(0.36f, 0.48f, 0.72f);
        public static readonly Color Kettle = new Color(0.95f, 0.75f, 0.25f);
        public static readonly Color NightSky = new Color(0.05f, 0.07f, 0.18f);
        public static readonly Color NightBuilding = new Color(0.05f, 0.06f, 0.13f);
        public static readonly Color Moon = new Color(1f, 0.95f, 0.75f);

        // ---- 겉모습 (집 크기. 모양은 LowPolyHouse) ----
        public const float Depth = 5f, HalfWidth = 3.3f, WallHeight = 2.95f, RidgeHeight = 4.55f;

        /// <summary>방 안 문틀 (폭 1.0 × 높이 2.1, 바닥 가운데 기준, 앞면이 -X)</summary>
        public static Mesh DoorFrame => L.Save("HouseDoorFrame", m =>
        {
            const float w = 0.52f, h = 2.1f, t = 0.1f;
            m.Box(new Vector3(0f, h * 0.5f, -w), new Vector3(0.16f, h, t));
            m.Box(new Vector3(0f, h * 0.5f, w), new Vector3(0.16f, h, t));
            m.Box(new Vector3(0f, h, 0f), new Vector3(0.18f, t * 1.2f, w * 2f + t));
        });

        // ---- 화분 (문 앞, 서랍장 위) ----
        /// <summary>둥글게 다듬은 나무 (문 앞 화분)</summary>
        public static Mesh PlantLeaves => L.Save("PlantLeaves", m =>
        {
            var rng = new System.Random(4);
            S.Blob(m, new Vector3(0f, 0.5f, 0f), new Vector3(0.19f, 0.2f, 0.19f), rng, 0.07f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51.4f * Mathf.Deg2Rad, y = i % 2 == 0 ? 0.4f : 0.53f;
                S.Blob(m, new Vector3(Mathf.Cos(a) * 0.125f, y, Mathf.Sin(a) * 0.125f), Vector3.one * (i % 2 == 0 ? 0.115f : 0.1f), rng, 0.08f);
            }
            S.Blob(m, new Vector3(0.01f, 0.67f, 0f), Vector3.one * 0.095f, rng, 0.08f);
        });

        /// <summary>토분 (바닥 y 0): 받침 접시, 두꺼운 테두리</summary>
        public static Mesh PlantPot => L.Save("PlantPot", m =>
        {
            Vector2 P(float r, float y) => new Vector2(r, y);
            m.Lathe(new[] { P(0f, 0f), P(0.15f, 0f), P(0.178f, 0.03f), P(0.172f, 0.034f), P(0.145f, 0.012f), P(0.11f, 0.012f) }, 14);
            m.Lathe(new[] { P(0.112f, 0.012f), P(0.12f, 0.02f), P(0.165f, 0.2f), P(0.182f, 0.205f), P(0.188f, 0.215f), P(0.19f, 0.262f), P(0.183f, 0.27f), P(0.17f, 0.27f), P(0.164f, 0.24f) }, 14);
        });

        /// <summary>화분 속 흙</summary>
        public static Mesh PlantSoil => L.Save("PlantSoil", m => m.Lathe(new[] { new Vector2(0.168f, 0.246f), new Vector2(0.09f, 0.253f), new Vector2(0f, 0.257f) }, 14));
    }
}
