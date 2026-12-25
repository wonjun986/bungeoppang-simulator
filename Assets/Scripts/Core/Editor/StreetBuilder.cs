using UnityEngine;
using UnityEngine.Rendering;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using S = BungeoppangSim.Core.EditorTools.LowPolyStreet;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>거리·천막 꾸미기 배치 (GameSceneBuilder가 부름). 전부 장식이라 Collider 없음. 그림자는 큰 것만 만듦</summary>
    internal static class StreetBuilder
    {
        /// <summary>건물 꾸미기: 창틀, 불 꺼진 창, 1층 가게, 간판 (parent = 건물과 같은 기준)</summary>
        public static void DressBuildings(Transform parent)
        {
            Material frame = L.Mat("StreetFrame", new Color(0.86f, 0.8f, 0.72f), outline: 0f);
            Material dark = L.Mat("StreetFrameDark", new Color(0.2f, 0.17f, 0.18f), outline: 0f);
            Deco("DarkWindows", parent, S.DarkWindows, L.Mat("StreetWindowOff", new Color(0.16f, 0.2f, 0.3f), outline: 0f));
            Deco("WindowFrames", parent, S.WindowFrames, frame);
            Deco("Details", parent, S.BuildingDetails, L.Mat("StreetBrick", new Color(0.5f, 0.38f, 0.36f), outline: 0f));
            Deco("ShopFrames", parent, S.ShopFrames, dark);
            Deco("SignFrames", parent, S.SignFrames, dark);

            Color[] glass = { new Color(1f, 0.8f, 0.46f), new Color(0.72f, 0.88f, 1f), new Color(1f, 0.7f, 0.62f) };
            Color[] awning = { new Color(0.2f, 0.5f, 0.45f), new Color(0.75f, 0.27f, 0.25f), new Color(0.27f, 0.38f, 0.62f) };
            Color[] sign = { new Color(0.35f, 0.9f, 0.75f), new Color(1f, 0.45f, 0.4f), new Color(0.55f, 0.65f, 1f) };
            Material cream = L.Mat("TarpLight", L.TarpLight);
            for (int i = 0; i < 3; i++)
            {
                Deco("ShopGlass", parent, S.ShopGlass(i), L.Mat($"StreetShopGlass{i}", glass[i], emissive: true, emission: 0.75f));
                Deco("AwningA", parent, S.ShopAwnings(i, false), L.Mat($"StreetAwning{i}", awning[i], outline: 0f));
                Deco("AwningB", parent, S.ShopAwnings(i, true), cream);
                Deco("Sign", parent, S.ShopSigns(i), L.Mat($"StreetSign{i}", sign[i], emissive: true, emission: 0.8f));
            }
        }

        /// <summary>길: 보도블록 줄눈, 차선, 횡단보도, 가로수, 세워 둔 자동차</summary>
        public static void DressStreet(Transform env)
        {
            Deco("Paving", env, S.PavingLines, L.Mat("StreetPaving", new Color(0.46f, 0.44f, 0.45f), outline: 0f));
            Deco("RoadYellow", env, S.RoadPaint(true), L.Mat("StreetYellow", new Color(0.88f, 0.68f, 0.25f), outline: 0f));
            Deco("RoadWhite", env, S.RoadPaint(false), L.Mat("LaneMark", L.TarpLight, outline: 0f));

            Material bark = L.Mat("Wood", L.Wood), leaf = L.Mat("StreetLeaf", new Color(0.25f, 0.45f, 0.34f));
            Material bulbs = L.Mat("StreetTreeLight", new Color(1f, 0.85f, 0.5f), emissive: true, emission: 1.6f);
            foreach (float x in new[] { -7.4f, -1.1f, 7.6f })
            {
                Transform tree = GameSceneBuilder.Empty("Tree", env, new Vector3(x, -1f, 11.45f));
                tree.localEulerAngles = new Vector3(0f, x * 40f, 0f);
                L.Part("Trunk", tree, S.TreeTrunk, bark);
                L.Part("Leaves", tree, S.TreeLeaves, leaf);
                Deco("Lights", tree, S.TreeLights, bulbs);
            }
            Car(env, new Vector3(-4.6f, -1.1f, 9.85f), 0f, new Color(0.36f, 0.56f, 0.72f));
            Car(env, new Vector3(4.9f, -1.1f, 9.85f), 180f, new Color(0.88f, 0.72f, 0.4f));
        }

        private static void Car(Transform env, Vector3 pos, float yaw, Color color)
        {
            Transform car = GameSceneBuilder.Empty("Car", env, pos);
            car.localEulerAngles = new Vector3(0f, yaw, 0f);
            L.Part("Body", car, S.CarBody, L.Mat($"StreetCar{ColorUtility.ToHtmlStringRGB(color)}", color, 0.5f));
            Deco("Glass", car, S.CarGlass, L.Mat("StreetCarGlass", new Color(0.24f, 0.32f, 0.42f), 0.6f, outline: 0f));
            L.Part("Dark", car, S.CarDark, L.Mat("Dark", L.Dark, outline: 0f));
            Deco("Lights", car, S.CarLights, L.Mat("StreetCarLight", new Color(1f, 0.93f, 0.75f), emissive: true, emission: 0.7f));
        }

        /// <summary>천막 안쪽 뼈대 + 앞 처마 줄전구</summary>
        public static void DressTent(Transform tent)
        {
            Deco("Frame", tent, S.TentFrame, L.Mat("TentFrame", new Color(0.62f, 0.6f, 0.62f), 0.4f));
            Deco("GarlandWire", tent, S.GarlandWire, L.Mat("Dark", L.Dark, outline: 0f));
            Deco("GarlandBulbs", tent, S.GarlandBulbs, L.Mat("TentGarland", new Color(1f, 0.82f, 0.48f), emissive: true, emission: 1.8f));
        }

        // 그림자를 안 만드는 장식
        private static GameObject Deco(string name, Transform parent, Mesh mesh, Material mat)
        {
            GameObject go = L.Part(name, parent, mesh, mat);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }
    }
}
