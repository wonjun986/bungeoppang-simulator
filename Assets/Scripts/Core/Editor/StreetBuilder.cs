using System.Collections.Generic;
using UnityEditor;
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

        private const float RoadY = -1.1f;

        /// <summary>길: 보도블록 줄눈, 차선, 횡단보도, 가로수</summary>
        public static void DressStreet(Transform env)
        {
            Deco("Paving", env, S.PavingLines, L.Mat("StreetPaving", new Color(0.46f, 0.44f, 0.45f), outline: 0f));
            Deco("RoadYellow", env, S.RoadPaint(true), L.Mat("StreetYellow", new Color(0.88f, 0.68f, 0.25f), outline: 0f));
            Deco("RoadWhite", env, S.RoadPaint(false), L.Mat("LaneMark", L.TarpLight, outline: 0f));

            Trees(env);
        }

        /// <summary>길에 지나다니는 자동차. 여기 놓은 자리는 편집 화면용이고, Play 중에는 Traffic이 옮김</summary>
        public static Traffic BuildTraffic(Transform env, TrafficSettings settings)
        {
            Transform root = GameSceneBuilder.Empty("Traffic", env, Vector3.zero);
            LowPolyVehicles.Model hatch = LowPolyVehicles.Hatchback(), sedan = LowPolyVehicles.Sedan(false), taxi = LowPolyVehicles.Sedan(true);
            var cars = new[]
            {
                Car(root, "Blue", "CarHatch", hatch, new Color(0.33f, 0.56f, 0.76f)),
                Car(root, "Taxi", "CarTaxi", taxi, new Color(0.93f, 0.6f, 0.24f)),
                Car(root, "Red", "CarHatch", hatch, new Color(0.8f, 0.3f, 0.26f)),
                Car(root, "White", "CarSedan", sedan, new Color(0.86f, 0.87f, 0.88f)),
                Car(root, "Mint", "CarHatch", hatch, new Color(0.5f, 0.74f, 0.64f)),
                Car(root, "Green", "CarSedan", sedan, new Color(0.3f, 0.46f, 0.4f)),
            };
            for (int i = 0; i < cars.Length; i++)
            {
                bool near = i % 2 == 1;
                cars[i].transform.localPosition = new Vector3(-7f + i * 4.5f, RoadY, near ? settings.nearLaneZ : settings.farLaneZ);
                cars[i].transform.localEulerAngles = new Vector3(0f, near ? 0f : 180f, 0f);
            }
            var traffic = root.gameObject.AddComponent<Traffic>();
            var so = new SerializedObject(traffic);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.SetArray(GameSceneBuilder.Prop(so, "cars"), cars);
            GameSceneBuilder.Prop(so, "roadY").floatValue = RoadY;
            so.ApplyModifiedPropertiesWithoutUndo();
            return traffic;
        }

        // 가로수: 건물 사이에 (가게를 안 가리게). 재질마다 메시 하나로 합침
        private static void Trees(Transform env)
        {
            var t = new StreetParts();
            LowPolyTrees.Build(t, new Vector3(-10.55f, StreetParts.Ground, 11.45f), 3, 1.02f);
            LowPolyTrees.Build(t, new Vector3(1.9f, StreetParts.Ground, 11.45f), 8, 0.98f);
            LowPolyTrees.Build(t, new Vector3(15f, StreetParts.Ground, 11.45f), 14, 1f);
            Assemble(t, "Tree", GameSceneBuilder.Empty("Trees", env, Vector3.zero), TreePaints);
        }

        // 메시는 종류(kind)가 같으면 같이 쓰고, 몸통 색만 차마다 다름
        private static TrafficCar Car(Transform parent, string name, string kind, LowPolyVehicles.Model model, Color color)
        {
            Transform car = GameSceneBuilder.Empty("Car" + name, parent, Vector3.zero);
            Transform body = GameSceneBuilder.Empty("Body", car, Vector3.zero);
            Assemble(model.body, kind, body, CarPaints, L.Mat("StreetCar" + name, color, 0.35f));
            var axles = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                axles[i] = GameSceneBuilder.Empty(i == 0 ? "WheelsFront" : "WheelsRear", car, new Vector3(i == 0 ? model.axle : -model.axle, model.wheelRadius, 0f));
                Assemble(model.wheels, kind + "Wheel", axles[i], CarPaints);
            }
            var view = car.gameObject.AddComponent<TrafficCar>();
            var so = new SerializedObject(view);
            GameSceneBuilder.Prop(so, "body").objectReferenceValue = body;
            GameSceneBuilder.SetArray(GameSceneBuilder.Prop(so, "axles"), axles);
            GameSceneBuilder.Prop(so, "wheelRadius").floatValue = model.wheelRadius;
            GameSceneBuilder.Prop(so, "length").floatValue = model.length;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // 재질마다 메시 하나로 붙임. 외곽선이 있는 것만 그림자를 만듦. body = 차마다 다른 몸통 색, prefix = 재질 파일 이름 앞에 붙는 말
        internal static void Assemble(StreetParts t, string row, Transform parent, Dictionary<string, Paint> paints, Material body = null, string prefix = "Street")
        {
            foreach (string key in t.Keys)
            {
                Mesh mesh = t.Mesh(row, key);
                if (key == "Dark") { Deco(key, parent, mesh, L.Mat("Dark", L.Dark, outline: 0f)); continue; }
                if (key == "Body") { L.Part(key, parent, mesh, body); continue; }
                Paint p = paints[key];
                Material mat = L.Mat(prefix + p.name, p.color, p.smooth, emissive: p.glow > 0f, emission: p.glow, outline: p.outline ? 1f : 0f);
                if (p.outline) L.Part(key, parent, mesh, mat); else Deco(key, parent, mesh, mat);
            }
        }

        internal readonly struct Paint
        {
            public readonly string name;
            public readonly Color color;
            public readonly float glow, smooth;
            public readonly bool outline;
            public Paint(string name, Color color, float glow = 0f, float smooth = 0.15f, bool outline = false)
            {
                this.name = name; this.color = color; this.glow = glow; this.smooth = smooth; this.outline = outline;
            }
        }

        private static readonly Dictionary<string, Paint> CarPaints = new Dictionary<string, Paint>
        {
            { "Roof", new Paint("CarRoof", new Color(0.95f, 0.9f, 0.8f), smooth: 0.3f, outline: true) },
            { "Glass", new Paint("CarGlass", new Color(0.26f, 0.34f, 0.46f)) },
            { "Shine", new Paint("CarShine", new Color(0.5f, 0.62f, 0.76f), glow: 0.25f) },
            { "Chrome", new Paint("CarChrome", new Color(0.8f, 0.82f, 0.86f), smooth: 0.5f) },
            { "Stripe", new Paint("CarStripe", new Color(0.98f, 0.92f, 0.78f)) },
            { "Light", new Paint("CarLight", new Color(1f, 0.93f, 0.75f), glow: 0.7f) },
            { "Tail", new Paint("CarTail", new Color(0.92f, 0.2f, 0.16f), glow: 0.45f) },
            { "Amber", new Paint("CarAmber", new Color(1f, 0.6f, 0.2f), glow: 0.35f) },
            { "Plate", new Paint("CarPlate", new Color(0.93f, 0.93f, 0.9f)) },
            { "PlateYellow", new Paint("CarPlateYellow", new Color(0.98f, 0.8f, 0.25f)) },
            { "Sign", new Paint("CarSign", new Color(1f, 0.9f, 0.62f), glow: 0.75f) },
            { "Letter", new Paint("CarLetter", new Color(0.7f, 0.16f, 0.1f)) },
        };

        private static readonly Dictionary<string, Paint> TreePaints = new Dictionary<string, Paint>
        {
            { "Leaf", new Paint("Leaf", new Color(0.32f, 0.56f, 0.36f), outline: true) },
            { "LeafDark", new Paint("LeafDark", new Color(0.25f, 0.46f, 0.34f), outline: true) },
            { "LeafLight", new Paint("LeafLight", new Color(0.46f, 0.68f, 0.38f), outline: true) },
            { "Bark", new Paint("Bark", new Color(0.44f, 0.31f, 0.23f), outline: true) },
            { "Straw", new Paint("Straw", new Color(0.86f, 0.7f, 0.4f), outline: true) },
            { "Rope", new Paint("Rope", new Color(0.55f, 0.38f, 0.2f)) },
            { "Stake", new Paint("Stake", new Color(0.66f, 0.5f, 0.35f)) },
            { "Iron", new Paint("Iron", new Color(0.4f, 0.4f, 0.45f)) },
            { "Light", new Paint("TreeLight", new Color(1f, 0.73f, 0.42f), glow: 1.35f) },
        };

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
