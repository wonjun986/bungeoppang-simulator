using System.Collections.Generic;
using UnityEngine;
using A = BungeoppangSim.Core.EditorTools.LowPolyAlley;
using H = BungeoppangSim.Core.EditorTools.LowPolyHome;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using Paint = BungeoppangSim.Core.EditorTools.StreetBuilder.Paint;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 골목과 집 겉모습 배치·색 (HomeBuilder가 부름). 전부 장식이라 Collider 없음.
    /// 걸어 다니는 곳(HomeSettings.street: x 7.2, z -5.6까지)과 고양이가 가는 길에는 아무것도 안 놓음
    /// </summary>
    internal static class AlleyBuilder
    {
        // 재질 이름 → 색. 재질 파일은 "House이름"
        private static readonly Dictionary<string, Paint> Paints = new Dictionary<string, Paint>
        {
            // 집
            { "Wall", new Paint("Wall", H.Wall, outline: true) }, { "Frame", new Paint("Frame", H.Frame, outline: true) }, { "Sash", new Paint("Sash", new Color(0.46f, 0.31f, 0.21f)) },
            { "Roof", new Paint("Roof", H.RoofTile, outline: true) }, { "RoofEdge", new Paint("RoofEdge", new Color(0.4f, 0.5f, 0.58f)) }, { "RafterEnd", new Paint("RafterEnd", new Color(0.82f, 0.66f, 0.46f)) },
            { "Mortar", new Paint("Mortar", new Color(0.42f, 0.35f, 0.32f)) }, { "Stone", new Paint("Base", new Color(0.54f, 0.5f, 0.49f)) }, { "StoneLight", new Paint("StoneLight", new Color(0.66f, 0.62f, 0.58f)) },
            { "Brick", new Paint("Brick", new Color(0.66f, 0.36f, 0.27f)) }, { "BrickLight", new Paint("BrickLight", new Color(0.76f, 0.47f, 0.34f)) }, { "Clay", new Paint("Clay", new Color(0.72f, 0.42f, 0.28f), outline: true) },
            { "Glow", new Paint("Glow", L.Window, glow: 0.8f) }, { "Shade", new Paint("Shade", new Color(0.5f, 0.34f, 0.2f), glow: 0.55f) }, { "Curtain", new Paint("Curtain", new Color(0.93f, 0.6f, 0.38f), glow: 0.45f) },
            { "Planter", new Paint("Planter", new Color(0.55f, 0.36f, 0.22f), outline: true) }, { "Leaf", new Paint("Leaf", H.Leaf, outline: true) }, { "LeafLight", new Paint("LeafLight", new Color(0.48f, 0.68f, 0.36f), outline: true) },
            { "Pink", new Paint("Pink", new Color(0.96f, 0.5f, 0.6f)) }, { "Yellow", new Paint("Yellow", new Color(1f, 0.82f, 0.32f)) }, { "White", new Paint("White", new Color(0.96f, 0.95f, 0.92f)) },
            { "Metal", new Paint("Metal", new Color(0.66f, 0.68f, 0.72f), smooth: 0.4f) }, { "Iron", new Paint("Iron", new Color(0.24f, 0.22f, 0.25f), smooth: 0.3f) }, { "Brass", new Paint("Brass", new Color(0.93f, 0.72f, 0.3f), smooth: 0.5f) },
            { "Glass", new Paint("Glass", new Color(0.5f, 0.62f, 0.72f), smooth: 0.5f) }, { "Paper", new Paint("Paper", new Color(0.97f, 0.94f, 0.86f)) }, { "Address", new Paint("Address", new Color(0.18f, 0.34f, 0.64f)) },
            { "Letter", new Paint("Letter", new Color(0.97f, 0.97f, 0.95f)) }, { "Bell", new Paint("Bell", new Color(1f, 0.55f, 0.2f), glow: 0.6f) }, { "Mail", new Paint("Mail", new Color(0.84f, 0.24f, 0.2f), outline: true) },
            // 문
            { "Door", new Paint("Door", H.DoorWood, outline: true) }, { "DoorDark", new Paint("DoorDark", new Color(0.48f, 0.21f, 0.14f)) }, { "Trim", new Paint("Trim", new Color(0.93f, 0.84f, 0.68f)) },
            { "Step", new Paint("Step", new Color(0.7f, 0.67f, 0.63f), outline: true) }, { "Mat", new Paint("Mat", new Color(0.56f, 0.4f, 0.26f)) }, { "MatLine", new Paint("MatLine", new Color(0.9f, 0.76f, 0.5f)) },
            { "Tarp", new Paint("Tarp", L.Tarp, outline: true) }, { "TarpLight", new Paint("TarpLight", L.TarpLight, outline: true) }, { "Bulb", new Paint("Bulb", new Color(1f, 0.82f, 0.5f), glow: 1.7f) }, { "BulbOff", new Paint("BulbOff", new Color(0.6f, 0.57f, 0.52f), smooth: 0.4f) },
            // 골목
            { "Plaster", new Paint("Plaster", new Color(0.78f, 0.74f, 0.68f), outline: true) }, { "MuralSky", new Paint("MuralSky", new Color(0.42f, 0.66f, 0.8f)) }, { "MuralWaveA", new Paint("MuralWaveA", new Color(0.3f, 0.52f, 0.74f)) },
            { "MuralWaveB", new Paint("MuralWaveB", new Color(0.22f, 0.4f, 0.64f)) }, { "MuralFoam", new Paint("MuralFoam", new Color(0.88f, 0.95f, 0.97f)) }, { "MuralInk", new Paint("MuralInk", new Color(1f, 0.97f, 0.88f)) },
            { "MuralMoon", new Paint("MuralMoon", new Color(1f, 0.88f, 0.5f)) }, { "MuralFish", new Paint("MuralFish", new Color(0.98f, 0.68f, 0.26f)) }, { "MuralLine", new Paint("MuralLine", new Color(0.72f, 0.4f, 0.14f)) },
            { "Concrete", new Paint("Concrete", new Color(0.62f, 0.61f, 0.6f), outline: true) }, { "Hazard", new Paint("Hazard", new Color(0.98f, 0.78f, 0.2f)) }, { "LampShade", new Paint("LampShade", new Color(0.24f, 0.42f, 0.38f), outline: true) },
            { "Jar", new Paint("Jar", new Color(0.44f, 0.24f, 0.16f), smooth: 0.45f, outline: true) }, { "JarLine", new Paint("JarLine", new Color(0.6f, 0.36f, 0.24f)) },
            { "Coal", new Paint("Coal", new Color(0.17f, 0.16f, 0.18f), outline: true) }, { "CoalAsh", new Paint("CoalAsh", new Color(0.82f, 0.68f, 0.56f), outline: true) },
            { "Bike", new Paint("Bike", new Color(0.36f, 0.68f, 0.62f), smooth: 0.35f, outline: true) }, { "Tire", new Paint("Tire", new Color(0.16f, 0.15f, 0.17f)) }, { "Leather", new Paint("Leather", new Color(0.5f, 0.3f, 0.2f)) },
            { "Wicker", new Paint("Wicker", new Color(0.78f, 0.58f, 0.36f)) }, { "PaperBag", new Paint("PaperBag", new Color(0.93f, 0.82f, 0.62f), outline: true) },
            { "Foam", new Paint("Foam", new Color(0.93f, 0.94f, 0.95f), outline: true) }, { "FoamLine", new Paint("FoamLine", new Color(0.35f, 0.55f, 0.78f)) }, { "Soil", new Paint("Soil", H.Soil) }, { "Onion", new Paint("Onion", new Color(0.4f, 0.64f, 0.36f), outline: true) },
            { "Bag", new Paint("Bag", new Color(0.9f, 0.88f, 0.94f), smooth: 0.3f, outline: true) }, { "Carton", new Paint("Carton", new Color(0.76f, 0.58f, 0.38f), outline: true) }, { "Tape", new Paint("Tape", new Color(0.88f, 0.76f, 0.56f)) },
            { "Broom", new Paint("Broom", new Color(0.8f, 0.64f, 0.36f), outline: true) },
            { "Slab", new Paint("Slab", new Color(0.66f, 0.63f, 0.6f)) }, { "SlabLight", new Paint("SlabLight", new Color(0.73f, 0.7f, 0.65f)) }, { "Manhole", new Paint("Manhole", new Color(0.4f, 0.4f, 0.44f), smooth: 0.3f) }, { "Grass", new Paint("Grass", new Color(0.36f, 0.56f, 0.32f)) },
        };

        private static readonly Vector3 WallAt = new Vector3(6.4f, 0f, -6.7f);  // 담 앞면 가운데 (월드)
        private static readonly Vector3 PoleAt = new Vector3(4.42f, 0f, -6.55f); // 전봇대 (월드)

        // 조각 하나를 옮기고 돌려서 모음에 더함
        private static void Add(StreetParts all, StreetParts t, Vector3 at, Vector3 euler = default)
        {
            // 조각의 높이는 땅바닥 기준이라, 땅을 축으로 돌림
            Matrix4x4 ground = Matrix4x4.Translate(Vector3.up * StreetParts.Ground), place = ground * Matrix4x4.TRS(at, Quaternion.Euler(euler), Vector3.one) * ground.inverse;
            foreach (string key in t.Keys) all[key].Append(t[key], place);
        }

        /// <summary>집 겉모습과 골목. house = 문 앞 바닥 (앞이 -X)</summary>
        public static void Build(Transform root, Transform house)
        {
            Transform shell = Facade(house);
            L.Part("ChimeFish", shell, L.Fish, L.Mat("Baked", L.Baked), StreetParts.At(LowPolyHouse.Chime.x, LowPolyHouse.Chime.y - 0.03f, LowPolyHouse.Chime.z), EquipmentModels.FacingFish, new Vector3(0.17f, 0.1f, 0.17f));

            StreetParts all = LowPolyHouse.Shell(); // 집과 문, 그 앞에 놓인 것을 재질마다 메시 하나로
            Add(all, LowPolyHouse.Door(), Vector3.zero);
            Add(all, A.Jars(), new Vector3(1.42f, 0f, -0.07f));
            Add(all, A.Briquettes(), new Vector3(2.7f, 0f, -0.07f));
            Add(all, A.Bicycle(), new Vector3(-2.2f, 0f, -0.44f), new Vector3(9f, 4f, 0f));
            StreetBuilder.Assemble(all, "House", shell, Paints, prefix: "House");
            // 문 유리창에 비치는 붕어빵
            L.Part("GlassFish", shell, L.Fish, L.Mat("HouseShade", Paints["Shade"].color, emissive: true, emission: Paints["Shade"].glow, outline: 0f), StreetParts.At(0f, 1.62f, -0.106f), EquipmentModels.FacingFish, new Vector3(0.36f, 0.02f, 0.36f));
            foreach (float x in new[] { -1.06f, 1.06f })
            {
                Vector3 at = StreetParts.At(x, 0f, -0.32f);
                L.Part("Pot", shell, H.PlantPot, L.Mat("HousePot", H.Pot), at);
                L.Part("Soil", shell, H.PlantSoil, L.Mat("PlantSoil", H.Soil, outline: 0f), at);
                L.Part("Leaves", shell, H.PlantLeaves, L.Mat("HouseLeaf", H.Leaf), at);
            }

            Transform alley = GameSceneBuilder.Empty("Alley", root, Vector3.zero);
            var around = new Vector3(0f, 180f, 0f); // 담과 전봇대는 돌려서 골목 쪽(+Z)을 보게
            StreetParts t = A.Wall();
            Add(t, A.Planters(), new Vector3(-1.38f, 0f, -0.06f));
            Add(t, A.Rubbish(), new Vector3(1.05f, 0f, -0.08f));
            StreetParts pieces = A.Floor(); // 골목 전체도 재질마다 메시 하나로 (월드 좌표)
            Add(pieces, t, WallAt, around);
            Transform wall = GameSceneBuilder.Empty("Mural", alley, WallAt);
            wall.localEulerAngles = around;
            foreach ((Vector2 at, float tilt, float size) in A.MuralFish)
            {
                Transform fish = GameSceneBuilder.Empty("MuralFish", wall, StreetParts.At(at.x, at.y, -0.013f));
                fish.localEulerAngles = new Vector3(0f, 0f, tilt);
                var flat = new Vector3(size, 0.03f, size);
                L.Part("Body", fish, L.Fish, L.Mat("HouseMuralFish", Paints["MuralFish"].color, outline: 0f), default, EquipmentModels.FacingFish, flat);
                L.Part("Lines", fish, L.FishCrust, L.Mat("HouseMuralLine", Paints["MuralLine"].color, outline: 0f), Vector3.back * 0.002f, EquipmentModels.FacingFish, flat);
                L.Part("Eyes", fish, L.FishEyes, L.Mat("Dark", L.Dark, outline: 0f), Vector3.back * 0.003f, EquipmentModels.FacingFish, flat);
            }

            // 전봇대와 전깃줄
            Add(pieces, A.Pole(), PoleAt, around);
            LowPolyMesh wires = pieces["Dark"];
            for (int i = 0; i < A.PoleHooks.Length; i++)
            {
                Vector3 hook = StreetParts.At(PoleAt.x - A.PoleHooks[i].x, A.PoleHooks[i].y, PoleAt.z);
                A.Wire(wires, hook, new Vector3(-24f, 4.6f + i * 0.12f, -7.6f - i * 0.35f), 1.3f, 20);
                A.Wire(wires, hook, new Vector3(27f, 4.8f + i * 0.12f, -7.4f - i * 0.35f), 1.2f, 16);
            }
            A.Wire(wires, StreetParts.At(PoleAt.x, 4.9f, PoleAt.z + 0.1f), StreetParts.At(7.9f, 2.6f, -6.5f), 0.25f, 10); // 집으로 들어가는 줄
            StreetBuilder.Assemble(pieces, "Alley", alley, Paints, prefix: "House");
            // 빛은 등보다 골목 쪽으로 내려 둠 (등 자리에 두면 전봇대만 하얗게 빛남)
            HomeBuilder.SetUpLight(GameSceneBuilder.PointLight("LampLight", alley, new Vector3(5.75f, 1.15f, -5.5f)), new Color(1f, 0.74f, 0.44f), 1.7f, 5f);
        }

        /// <summary>켜진 벽등 전구 (장사가 끝나면 켜짐). lamp = 문 앞 바닥</summary>
        public static void BuildLamp(Transform lamp)
        {
            StreetBuilder.Assemble(LowPolyHouse.LampBulb(), "DoorLamp", Facade(lamp), Paints, prefix: "House");
        }

        // 앞이 -Z인 모델을 -X(가판대 쪽)를 보게 돌린 자리. StreetParts의 높이는 땅(y -1) 기준이라 1만큼 올림
        private static Transform Facade(Transform parent)
        {
            Transform t = GameSceneBuilder.Empty("Model", parent, Vector3.up * -StreetParts.Ground);
            t.localEulerAngles = new Vector3(0f, 90f, 0f);
            return t;
        }
    }
}
