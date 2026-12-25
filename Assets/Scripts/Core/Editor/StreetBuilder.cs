using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using S = BungeoppangSim.Core.EditorTools.LowPolyStreet;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>거리·천막 꾸미기 배치 (GameSceneBuilder가 부름). 전부 장식이라 Collider 없음. 그림자는 큰 것만 만듦</summary>
    internal static class StreetBuilder
    {
        // 재질 이름 → 색, 발광 세기 (0 = 안 빛남). 이름은 LowPolyShops·LowPolyFacades에서 쓰는 것
        private static readonly Dictionary<string, (Color color, float glow)> Paints = new Dictionary<string, (Color, float)>
        {
            // 벽 (외곽선 있음)
            { "WallBrick", (new Color(0.56f, 0.33f, 0.29f), 0f) }, { "WallCream", (new Color(0.72f, 0.62f, 0.44f), 0f) },
            { "WallSlate", (new Color(0.4f, 0.46f, 0.58f), 0f) }, { "WallPink", (new Color(0.7f, 0.5f, 0.5f), 0f) },
            { "WallTeal", (new Color(0.36f, 0.5f, 0.52f), 0f) }, { "WallOchre", (new Color(0.66f, 0.48f, 0.34f), 0f) },
            { "WallGrey", (new Color(0.44f, 0.42f, 0.5f), 0f) },
            // 지붕
            { "RoofTile", (new Color(0.24f, 0.38f, 0.44f), 0f) }, { "RoofSlate", (new Color(0.33f, 0.3f, 0.42f), 0f) }, { "RoofGreen", (new Color(0.3f, 0.52f, 0.4f), 0f) },
            { "Tank", (new Color(0.86f, 0.68f, 0.26f), 0f) },
            // 칠·장식
            { "Trim", (new Color(0.86f, 0.8f, 0.72f), 0f) }, { "Dark", (new Color(0.2f, 0.17f, 0.18f), 0f) }, { "Metal", (new Color(0.5f, 0.52f, 0.57f), 0f) },
            { "Wood", (new Color(0.52f, 0.34f, 0.21f), 0f) }, { "BrickLight", (new Color(0.62f, 0.42f, 0.36f), 0f) }, { "Shutters", (new Color(0.26f, 0.46f, 0.42f), 0f) },
            { "Shutter", (new Color(0.42f, 0.44f, 0.5f), 0f) }, { "Terracotta", (new Color(0.72f, 0.4f, 0.28f), 0f) }, { "Leaf", (new Color(0.3f, 0.52f, 0.34f), 0.1f) },
            { "PaintGreen", (new Color(0.2f, 0.36f, 0.31f), 0f) }, { "PaintRed", (new Color(0.66f, 0.24f, 0.2f), 0f) }, { "PaintBrown", (new Color(0.4f, 0.26f, 0.2f), 0f) },
            { "PaintSage", (new Color(0.5f, 0.6f, 0.5f), 0f) }, { "PaintWhite", (new Color(0.84f, 0.86f, 0.88f), 0f) }, { "PaintBlue", (new Color(0.27f, 0.42f, 0.62f), 0f) },
            { "AwningGreen", (new Color(0.2f, 0.5f, 0.42f), 0f) }, { "AwningRed", (new Color(0.78f, 0.27f, 0.22f), 0f) }, { "AwningNavy", (new Color(0.25f, 0.35f, 0.58f), 0f) },
            { "AwningPink", (new Color(0.86f, 0.5f, 0.56f), 0f) }, { "Stripe", (new Color(0.95f, 0.9f, 0.82f), 0f) },
            // 물건 (가게 불빛을 받은 것처럼 조금 빛남)
            { "Red", (new Color(0.85f, 0.26f, 0.2f), 0.22f) }, { "Yellow", (new Color(0.98f, 0.76f, 0.3f), 0.22f) }, { "Green", (new Color(0.36f, 0.6f, 0.4f), 0.22f) },
            { "Blue", (new Color(0.34f, 0.5f, 0.78f), 0.22f) }, { "Pink", (new Color(0.96f, 0.58f, 0.64f), 0.22f) }, { "White", (new Color(0.94f, 0.92f, 0.88f), 0.2f) },
            { "Violet", (new Color(0.62f, 0.48f, 0.82f), 0.22f) }, { "Skewer", (new Color(0.85f, 0.6f, 0.34f), 0.22f) },
            // 불빛
            { "GlowWarm", (new Color(1f, 0.78f, 0.46f), 0.6f) }, { "GlowCool", (new Color(0.76f, 0.9f, 1f), 0.55f) }, { "GlowPink", (new Color(1f, 0.76f, 0.66f), 0.55f) },
            { "Bulb", (new Color(1f, 0.88f, 0.6f), 1.5f) }, { "Lantern", (new Color(0.95f, 0.26f, 0.16f), 0.4f) },
            { "Lit", (L.Window, 0.7f) }, { "LitCool", (new Color(0.72f, 0.82f, 0.92f), 0.45f) }, { "Off", (new Color(0.16f, 0.2f, 0.3f), 0f) },
            { "Curtain", (new Color(0.9f, 0.6f, 0.42f), 0.35f) }, { "Shade", (new Color(0.3f, 0.2f, 0.2f), 0f) },
            // 간판
            { "SignWood", (new Color(0.34f, 0.22f, 0.16f), 0.15f) }, { "SignRed", (new Color(0.74f, 0.16f, 0.13f), 0.25f) }, { "SignBrown", (new Color(0.36f, 0.22f, 0.17f), 0.2f) },
            { "SignGreen", (new Color(0.2f, 0.44f, 0.33f), 0.35f) }, { "SignWhite", (new Color(0.94f, 0.97f, 0.95f), 0.5f) }, { "SignBlue", (new Color(0.2f, 0.4f, 0.72f), 0.5f) },
            { "SignNavy", (new Color(0.2f, 0.24f, 0.46f), 0.4f) }, { "SignOff", (new Color(0.3f, 0.33f, 0.38f), 0f) },
            { "Letter", (new Color(1f, 0.94f, 0.8f), 0.9f) }, { "LetterPink", (new Color(1f, 0.78f, 0.8f), 0.9f) }, { "LetterGreen", (new Color(0.16f, 0.62f, 0.4f), 0.6f) },
        };

        private delegate void Draw(StreetParts t, Block b, string wall);

        private static void Build(StreetParts t, string wall, float x, float width, float front, int floors, Draw shop, Draw upper)
        {
            var b = new Block(x, width, front, 3.8f, floors);
            shop(t, b, wall);
            upper(t, b, wall);
        }

        private static Draw Closed(string word) => (t, b, wall) => LowPolyShops.Closed(t, b, wall, word);
        private static Draw Plain(int seed) => (t, b, wall) => LowPolyFacades.Plain(t, b, wall, seed);

        /// <summary>길 건너편: 장사하는 내내 보이는 줄이라 불 켠 가게들 (parent 기준 앞면 z 12~12.5)</summary>
        public static void BuildAcross(Transform parent)
        {
            var t = new StreetParts();
            Build(t, "WallGrey", -20.6f, 5.8f, 12.4f, 2, Closed("철물"), Plain(2));
            Build(t, "WallBrick", -14f, 6.4f, 12f, 3, (p, b, w) => LowPolyShops.Books(p, b, w, "책방"), LowPolyFacades.Brick);
            Build(t, "WallCream", -7.5f, 5.6f, 12.5f, 1, LowPolyShops.Snacks, LowPolyFacades.Tiled);
            Build(t, "WallSlate", -1.5f, 6.4f, 12f, 4, LowPolyShops.Cafe, LowPolyFacades.Balconies);
            Build(t, "WallPink", 5f, 5.76f, 12.5f, 2, LowPolyShops.Flowers, LowPolyFacades.FlowerBoxes);
            Build(t, "WallTeal", 11.5f, 6.72f, 12f, 4, LowPolyShops.Pharmacy, LowPolyFacades.Strips);
            Build(t, "WallOchre", 18f, 5.6f, 12.5f, 2, (p, b, w) => LowPolyShops.Laundry(p, b, w, "빨래방"), LowPolyFacades.Rooftop);
            Build(t, "WallGrey", 24.1f, 5.8f, 12.2f, 3, Closed("문구"), Plain(7));
            Place(t, "Town", parent);
        }

        /// <summary>가판대 뒤쪽: 집에 가는 길에만 보이는 줄. 거의 문을 닫았고 두 집만 불을 켬</summary>
        public static void BuildBehind(Transform parent)
        {
            var t = new StreetParts();
            Build(t, "WallGrey", -20.6f, 5.8f, 12.4f, 2, Closed("시계"), Plain(5));
            Build(t, "WallOchre", -14f, 5.9f, 12.3f, 2, Closed("국수"), LowPolyFacades.Rooftop);
            Build(t, "WallTeal", -8f, 5.6f, 12f, 3, (p, b, w) => LowPolyShops.Books(p, b, w, "비디오"), LowPolyFacades.Brick);
            Build(t, "WallCream", -2f, 5.8f, 12.4f, 1, Closed("미용실"), LowPolyFacades.Tiled);
            Build(t, "WallPink", 4.2f, 6.2f, 12f, 4, (p, b, w) => LowPolyShops.Laundry(p, b, w, "세탁소"), LowPolyFacades.Balconies);
            Build(t, "WallSlate", 10.6f, 6f, 12.5f, 2, Closed("구두"), LowPolyFacades.FlowerBoxes);
            Build(t, "WallBrick", 16.9f, 5.8f, 12.2f, 3, Closed("사진"), Plain(11));
            Build(t, "WallGrey", 23f, 5.6f, 12.4f, 2, Closed("가구"), LowPolyFacades.Rooftop);
            Place(t, "TownBack", parent);
        }

        // 재질마다 메시 하나로 놓음. 벽과 지붕만 외곽선과 그림자가 있음
        private static void Place(StreetParts t, string row, Transform parent)
        {
            foreach (string key in t.Keys)
            {
                (Color color, float glow) = Paints[key];
                bool big = key.StartsWith("Wall") || key.StartsWith("Roof");
                Material mat = key == "Lit" ? L.Mat("Window", L.Window, emissive: true)
                    : L.Mat("Town" + key, color, emissive: glow > 0f, emission: glow, outline: big ? 1f : 0f);
                if (big) L.Part(key, parent, t.Mesh(row, key), mat);
                else Deco(key, parent, t.Mesh(row, key), mat);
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
            foreach (float x in new[] { -10.55f, 1.9f, 15f }) // 건물 사이 (가게를 안 가리게)
            {
                Transform tree = GameSceneBuilder.Empty("Tree", env, new Vector3(x, -1f, 11.45f));
                tree.localEulerAngles = new Vector3(0f, x * 40f, 0f);
                L.Part("Trunk", tree, S.TreeTrunk, bark);
                L.Part("Leaves", tree, S.TreeLeaves, leaf);
                Deco("Lights", tree, S.TreeLights, bulbs);
            }
            Car(env, new Vector3(-4.6f, -1.1f, 9.85f), 0f, new Color(0.36f, 0.56f, 0.72f));
            Car(env, new Vector3(8.9f, -1.1f, 9.85f), 180f, new Color(0.88f, 0.72f, 0.4f));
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
