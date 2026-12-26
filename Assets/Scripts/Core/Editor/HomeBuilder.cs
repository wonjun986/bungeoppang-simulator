using UnityEditor;
using UnityEngine;
using H = BungeoppangSim.Core.EditorTools.LowPolyHome;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 장사 끝나고 돌아가는 집 배치 (GameSceneBuilder가 "게임 씬에 적용" 때 부름).
    /// - 겉모습: 가판대 오른쪽 골목 (x 8~13), 문이 가판대 쪽(-X)을 봄. 문은 장사가 끝나면 나타남 (HomeTrip)
    /// - 방 안: 거리에서 안 보이는 먼 곳 (z -60). 집에 있을 때만 켜짐
    /// 가구 자리를 바꾸면 HomeSettings의 걷는 범위(room.areas)도 같이 고치기
    /// </summary>
    internal static class HomeBuilder
    {
        private const float GroundY = -1f;
        private static readonly Vector3 HousePosition = new Vector3(8f, GroundY, -3.6f); // 문 앞 바닥
        private static readonly Vector3 RoomPosition = new Vector3(0f, GroundY, -60f);   // 방 바닥 가운데

        public static HomeTrip Build(HomeSettings settings, DayManager day, InteractionController input, FirstPersonCamera look, out HomeShop shop)
        {
            Transform root = GameSceneBuilder.Empty("Home", null, Vector3.zero);
            Transform house = BuildHouse(root);
            GameObject doorRoot = BuildDoor(house, out ClickSpot door);
            GameObject room = BuildRoom(root, out ClickSpot bed);

            var trip = root.gameObject.AddComponent<HomeTrip>();
            var so = new SerializedObject(trip);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "input").objectReferenceValue = input;
            GameSceneBuilder.Prop(so, "look").objectReferenceValue = look;
            GameSceneBuilder.Prop(so, "doorRoot").objectReferenceValue = doorRoot;
            GameSceneBuilder.Prop(so, "door").objectReferenceValue = door;
            GameSceneBuilder.Prop(so, "room").objectReferenceValue = room;
            GameSceneBuilder.Prop(so, "bed").objectReferenceValue = bed;
            GameSceneBuilder.Prop(so, "groundY").floatValue = GroundY;
            so.ApplyModifiedPropertiesWithoutUndo();

            shop = HomeDecorBuilder.Build(root, room.transform, settings, day, trip);

            // Play 전에도 장사 중 모습 그대로 보이게
            doorRoot.SetActive(false);
            room.SetActive(false);
            return trip;
        }

        // ---- 겉모습 ----
        private static Transform BuildHouse(Transform root)
        {
            Transform house = GameSceneBuilder.Empty("House", root, HousePosition);
            Material wall = L.Mat("HouseWall", H.Wall);
            Material frame = L.Mat("HouseFrame", H.Frame);
            float w = H.HalfWidth * 2f, mid = H.Depth * 0.5f;
            L.Part("Walls", house, L.Cube, wall, new Vector3(mid, H.WallHeight * 0.5f, 0f), scale: new Vector3(H.Depth, H.WallHeight, w));
            L.Part("Gable", house, H.HouseGable, wall);
            L.Part("Base", house, L.Cube, L.Mat("HouseBase", H.WallBase), new Vector3(mid, 0.18f, 0f),
                scale: new Vector3(H.Depth + 0.08f, 0.36f, w + 0.08f));
            L.Part("Roof", house, H.HouseRoof, L.Mat("HouseRoof", H.RoofTile));

            Material glow = L.Mat("Window", L.Window, emissive: true);
            foreach (float z in new[] { -2.05f, 2.05f })
            {
                L.Part("WindowGlow", house, L.Cube, glow, new Vector3(-0.01f, 1.45f, z), scale: new Vector3(0.04f, 1f, 1.3f));
                L.Part("WindowFrame", house, H.WindowFrameSide, frame, new Vector3(-0.04f, 1.45f, z));
            }
            // 앞마당: 화분, 골목 끝 담
            foreach (float z in new[] { -1.0f, 1.0f })
            {
                L.Part("Pot", house, H.PlantPot, L.Mat("HousePot", H.Pot), new Vector3(-0.28f, 0f, z * 1.05f));
                L.Part("Leaves", house, H.PlantLeaves, L.Mat("HouseLeaf", H.Leaf), new Vector3(-0.28f, 0f, z * 1.05f));
            }
            Material brick = L.Mat("HouseBase", H.WallBase);
            L.Part("AlleyWall", house, L.Cube, brick, new Vector3(-1.6f, 0.8f, -3.2f), scale: new Vector3(3.2f, 1.6f, 0.2f));
            L.Part("AlleyWallCap", house, L.Cube, L.Mat("HouseRoof", H.RoofTile), new Vector3(-1.6f, 1.65f, -3.2f), scale: new Vector3(3.3f, 0.1f, 0.34f));
            return house;
        }

        /// <summary>장사가 끝나면 나타나는 문: 문틀·문짝·손잡이·처마·문등·디딤돌</summary>
        private static GameObject BuildDoor(Transform house, out ClickSpot spot)
        {
            Transform door = GameSceneBuilder.Empty("Door", house, Vector3.zero);
            Material wood = L.Mat("HouseDoor", H.DoorWood);
            L.Part("Frame", door, H.DoorFrame, L.Mat("HouseFrame", H.Frame), new Vector3(-0.05f, 0.08f, 0f));
            L.Part("Panel", door, L.Cube, wood, new Vector3(-0.05f, 1.1f, 0f), scale: new Vector3(0.08f, 2.02f, 0.96f));
            L.Part("Glass", door, L.Cube, L.Mat("Window", L.Window, emissive: true), new Vector3(-0.09f, 1.6f, 0f), scale: new Vector3(0.03f, 0.55f, 0.5f));
            L.Part("GlassBar", door, L.Cube, wood, new Vector3(-0.11f, 1.6f, 0f), scale: new Vector3(0.02f, 0.55f, 0.04f));
            L.Part("LowerPanel", door, L.Cube, L.Mat("HouseFrame", H.Frame), new Vector3(-0.09f, 0.65f, 0f), scale: new Vector3(0.02f, 0.7f, 0.62f));
            L.Part("Knob", door, L.Sphere, L.Mat("Coin", L.Coin, 0.55f), new Vector3(-0.14f, 1.08f, -0.38f), scale: Vector3.one * 0.09f);
            L.Part("Step", door, L.Cube, L.Mat("Sidewalk", L.Sidewalk, outline: 0f), new Vector3(-0.32f, 0.05f, 0f), scale: new Vector3(0.6f, 0.1f, 1.3f));
            L.Part("Awning", door, L.Cube, L.Mat("Tarp", L.Tarp), new Vector3(-0.4f, 2.42f, 0f), new Vector3(0f, 0f, 14f), new Vector3(0.85f, 0.06f, 1.5f));
            L.Part("Lamp", door, L.Sphere, GameSceneBuilder.BulbMat(), new Vector3(-0.16f, 1.95f, 0.75f), scale: Vector3.one * 0.16f);
            SetUpLight(GameSceneBuilder.PointLight("Light", door, new Vector3(-1.1f, 1.9f, 0.45f)), new Color(1f, 0.76f, 0.45f), 2.4f, 6f);

            spot = AddSpot(door, "집", "문 열고 들어가기", new Vector3(-0.1f, 1.15f, 0f), new Vector3(0.3f, 2.3f, 1.2f), new Vector3(-0.1f, 2.75f, 0f));
            return door.gameObject;
        }

        // ---- 방 안 (6 × 5 × 2.5, 문 -Z / 창문 +Z) ----
        private static GameObject BuildRoom(Transform root, out ClickSpot bed)
        {
            Transform room = GameSceneBuilder.Empty("Room", root, RoomPosition);
            Material wall = L.Mat("RoomWall", H.Wallpaper, outline: 0f);
            Material wood = L.Mat("Wood", L.Wood);
            Material frame = L.Mat("HouseFrame", H.Frame);

            L.Part("Floor", room, L.Cube, L.Mat("RoomFloor", H.Floor, outline: 0f), new Vector3(0f, -0.05f, 0f), scale: new Vector3(6.2f, 0.1f, 5.2f));
            L.Part("FloorLines", room, H.FloorLines, L.Mat("RoomFloorLine", H.FloorLine, outline: 0f));
            L.Part("Ceiling", room, L.Cube, L.Mat("RoomCeiling", H.Ceiling, outline: 0f), new Vector3(0f, 2.55f, 0f), scale: new Vector3(6.4f, 0.1f, 5.4f));
            L.Part("WallWest", room, L.Cube, wall, new Vector3(-3.05f, 1.25f, 0f), scale: new Vector3(0.1f, 2.5f, 5.2f));
            L.Part("WallEast", room, L.Cube, wall, new Vector3(3.05f, 1.25f, 0f), scale: new Vector3(0.1f, 2.5f, 5.2f));
            L.Part("WallSouth", room, L.Cube, wall, new Vector3(0f, 1.25f, -2.55f), scale: new Vector3(6.2f, 2.5f, 0.1f));
            // 창문 벽: 창 구멍(가운데 x -0.7 / y 1.35, 1.7 × 1.1)을 비우고 네 조각
            const float wx = -0.7f, wy = 1.35f, ww = 1.7f, wh = 1.1f;
            WallPiece(room, wall, -3.1f, wx - ww * 0.5f, 0f, 2.5f);
            WallPiece(room, wall, wx + ww * 0.5f, 3.1f, 0f, 2.5f);
            WallPiece(room, wall, wx - ww * 0.5f, wx + ww * 0.5f, 0f, wy - wh * 0.5f);
            WallPiece(room, wall, wx - ww * 0.5f, wx + ww * 0.5f, wy + wh * 0.5f, 2.5f);
            // 걸레받이
            foreach (float z in new[] { -2.49f, 2.49f })
                L.Part("Baseboard", room, L.Cube, wood, new Vector3(0f, 0.06f, z), scale: new Vector3(6f, 0.12f, 0.03f));
            foreach (float x in new[] { -2.99f, 2.99f })
                L.Part("Baseboard", room, L.Cube, wood, new Vector3(x, 0.06f, 0f), scale: new Vector3(0.03f, 0.12f, 5f));

            BuildWindow(room, new Vector3(wx, wy, 2.5f), frame);
            bed = BuildBed(room, new Vector3(1.75f, 0f, 1.15f));
            BuildTable(room, new Vector3(-0.65f, 0f, 0.65f), wood);
            BuildDresser(room, new Vector3(-2.68f, 0f, 1.1f), wood, frame);
            BuildEntrance(room, wood, frame);

            // 스탠드 (이불 머리맡) + 천장 등
            Transform lamp = GameSceneBuilder.Empty("Lamp", room, new Vector3(2.7f, 0f, 2.2f));
            L.Part("Stand", lamp, H.LampStand, frame);
            L.Part("Shade", lamp, H.LampShade, L.Mat("RoomLampShade", new Color(1f, 0.8f, 0.5f), emissive: true, emission: 1.1f));
            SetUpLight(GameSceneBuilder.PointLight("Light", lamp, new Vector3(-0.75f, 1.2f, -0.75f)), new Color(1f, 0.72f, 0.42f), 1.3f, 5f);
            L.Part("CeilingLamp", room, L.Cube, L.Mat("RoomCeilingLamp", new Color(1f, 0.93f, 0.78f), emissive: true, emission: 1f),
                new Vector3(0f, 2.47f, 0f), scale: new Vector3(0.9f, 0.07f, 0.9f));
            SetUpLight(GameSceneBuilder.PointLight("CeilingLight", room, new Vector3(0f, 1.7f, 0f)), new Color(1f, 0.88f, 0.7f), 2.2f, 7f);
            return room.gameObject;
        }

        private static void WallPiece(Transform room, Material mat, float x0, float x1, float y0, float y1) =>
            L.Part("WallNorth", room, L.Cube, mat, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 2.55f), scale: new Vector3(x1 - x0, y1 - y0, 0.1f));

        /// <summary>창틀·커튼 + 창밖 밤 풍경 (하늘판·건물 그림자·불빛·달)</summary>
        private static void BuildWindow(Transform room, Vector3 pos, Material frame)
        {
            Transform t = GameSceneBuilder.Empty("Window", room, pos);
            L.Part("Frame", t, H.RoomWindowFrame, frame);
            Material curtain = L.Mat("RoomCurtain", H.Curtain);
            L.Part("CurtainL", t, H.CurtainMesh, curtain, new Vector3(-1.02f, 0.72f, -0.1f));
            L.Part("CurtainR", t, H.CurtainMesh, curtain, new Vector3(1.02f, 0.72f, -0.1f));
            L.Part("Rod", t, L.Rod6, frame, new Vector3(0f, 0.74f, -0.1f), new Vector3(0f, 0f, 90f), new Vector3(0.035f, 2.7f, 0.035f));

            Transform view = GameSceneBuilder.Empty("NightView", t, new Vector3(0f, 0f, 1.6f));
            L.Part("Sky", view, L.Cube, L.Mat("RoomNightSky", H.NightSky, emissive: true, emission: 1f), new Vector3(0f, 0.5f, 0.6f), scale: new Vector3(9f, 6f, 0.05f));
            L.Part("Skyline", view, H.NightSkyline, L.Mat("RoomSkyline", H.NightBuilding, outline: 0f), new Vector3(0f, -1.35f, 0f));
            L.Part("Lights", view, H.NightSkylineWindows, L.Mat("Window", L.Window, emissive: true), new Vector3(0f, -1.35f, 0f));
            L.Part("Moon", view, L.Sphere, L.Mat("RoomMoon", H.Moon, emissive: true, emission: 1f), new Vector3(-0.72f, 0.38f, 0.45f), scale: new Vector3(0.36f, 0.36f, 0.05f));
        }

        /// <summary>바닥에 깐 이불 (누르면 자고 다음 날)</summary>
        private static ClickSpot BuildBed(Transform room, Vector3 pos)
        {
            Transform t = GameSceneBuilder.Empty("Bed", room, pos);
            Material white = L.Mat("RoomMattress", H.Mattress);
            L.Part("Mattress", t, H.MattressMesh, white);
            L.Part("Blanket", t, H.BlanketMesh, L.Mat("RoomBlanket", H.Blanket));
            L.Part("BlanketDots", t, H.BlanketDots, L.Mat("RoomBlanketDot", H.BlanketDot, outline: 0f));
            L.Part("BlanketFold", t, H.BlanketFold, white);
            L.Part("Pillow", t, H.PillowMesh, L.Mat("RoomPillow", H.Pillow), new Vector3(0f, 0.2f, 0.8f), new Vector3(-6f, 0f, 0f));
            return AddSpot(t, "이불", "자고 내일 장사하기", new Vector3(0f, 0.18f, 0f), new Vector3(1.6f, 0.36f, 2.2f), new Vector3(-0.4f, 0.42f, 0.95f)); // 베개 옆 (가운데는 고양이 자리)
        }

        /// <summary>밥상 + 팔고 남은 붕어빵·주전자·컵 + 방석</summary>
        private static void BuildTable(Transform room, Vector3 pos, Material wood)
        {
            L.Part("Rug", room, L.Cylinder10, L.Mat("RoomRug", H.Rug, outline: 0f), pos + new Vector3(0f, 0.006f, 0f), scale: new Vector3(1.9f, 0.006f, 1.9f));
            Transform t = GameSceneBuilder.Empty("Table", room, pos);
            L.Part("Top", t, H.LowTable, wood);
            Transform items = GameSceneBuilder.Empty("Items", t, new Vector3(0f, 0.34f, 0f));
            L.Part("Plate", items, H.Plate, L.Mat("Ceramic", L.Ceramic, 0.45f), new Vector3(-0.12f, 0f, -0.12f));
            Material baked = L.Mat("Bungeoppang", L.Baked, 0.2f);
            L.Part("Bungeoppang", items, L.Fish, baked, new Vector3(-0.17f, 0.055f, -0.12f), new Vector3(0f, 25f, 0f), Vector3.one * 0.36f);
            L.Part("Bungeoppang", items, L.Fish, baked, new Vector3(-0.07f, 0.075f, -0.13f), new Vector3(0f, -20f, 8f), Vector3.one * 0.36f);
            L.Part("Kettle", items, H.KettleMesh, L.Mat("RoomKettle", H.Kettle, 0.5f), new Vector3(0.22f, 0f, 0.18f), new Vector3(0f, 35f, 0f));
            L.Part("Cup", items, H.Cup, L.Mat("BowlBlue", L.BowlBlue, 0.45f, outline: 0f), new Vector3(0.24f, 0f, -0.16f));
            L.Part("Cushion", room, H.Cushion, L.Mat("RoomPillow", H.Pillow), pos + new Vector3(0f, 0f, -0.85f), new Vector3(0f, 8f, 0f));
        }

        /// <summary>서랍장 + 위에 액자·화분 (가운데는 어항 자리)</summary>
        private static void BuildDresser(Transform room, Vector3 pos, Material wood, Material frame)
        {
            Transform t = GameSceneBuilder.Empty("Dresser", room, pos);
            L.Part("Body", t, H.Dresser, frame);
            L.Part("Fronts", t, H.DresserFronts, wood);
            L.Part("Knobs", t, H.DresserKnobs, L.Mat("Coin", L.Coin, 0.55f));
            L.Part("PhotoFrame", t, L.Cube, wood, new Vector3(-0.05f, 1.05f, -0.47f), new Vector3(0f, 0f, 10f), new Vector3(0.03f, 0.34f, 0.28f));
            L.Part("Photo", t, L.Cube, L.Mat("TarpLight", L.TarpLight), new Vector3(-0.03f, 1.052f, -0.47f), new Vector3(0f, 0f, 10f), new Vector3(0.015f, 0.26f, 0.2f));
            L.Part("Pot", t, H.PlantPot, L.Mat("HousePot", H.Pot), new Vector3(0f, 0.875f, 0.48f), scale: Vector3.one * 0.7f);
            L.Part("Leaves", t, H.PlantLeaves, L.Mat("HouseLeaf", H.Leaf), new Vector3(0f, 0.875f, 0.48f), scale: Vector3.one * 0.7f);
        }

        /// <summary>현관: 안쪽 문 + 신발 놓는 곳 + 옷걸이</summary>
        private static void BuildEntrance(Transform room, Material wood, Material frame)
        {
            Transform t = GameSceneBuilder.Empty("Entrance", room, new Vector3(0f, 0f, -2.5f));
            t.localEulerAngles = new Vector3(0f, -90f, 0f); // 여기서는 +X가 방 안쪽(+Z)
            L.Part("Frame", t, H.DoorFrame, frame, new Vector3(0.04f, 0f, 0f));
            L.Part("Panel", t, L.Cube, L.Mat("HouseDoor", H.DoorWood), new Vector3(0.03f, 1.02f, 0f), scale: new Vector3(0.06f, 2.02f, 0.96f));
            L.Part("Knob", t, L.Sphere, L.Mat("Coin", L.Coin, 0.55f), new Vector3(0.09f, 1f, 0.38f), scale: Vector3.one * 0.08f);
            L.Part("Mat", room, L.Cube, L.Mat("RoomRug", H.Rug, outline: 0f), new Vector3(0f, 0.008f, -2.15f), scale: new Vector3(1.2f, 0.016f, 0.6f));
            L.Part("Shoes", room, L.CustomerShoes, L.Mat("Door", L.Door), new Vector3(0.75f, 1f, -2.25f));

            Material scarf = L.Mat("Scarf", L.Scarf);
            L.Part("HookBar", room, L.Cube, wood, new Vector3(1.9f, 1.75f, -2.46f), scale: new Vector3(1.1f, 0.08f, 0.05f));
            L.Part("HangingScarf", room, L.Cube, scarf, new Vector3(1.6f, 1.35f, -2.43f), scale: new Vector3(0.16f, 0.75f, 0.05f));
            L.Part("HangingApron", room, L.Cube, L.Mat("Tarp", L.Tarp), new Vector3(2.1f, 1.32f, -2.43f), scale: new Vector3(0.42f, 0.8f, 0.05f));
        }

        // ---- 도우미 ----
        internal static ClickSpot AddSpot(Transform t, string label, string action, Vector3 center, Vector3 size, Vector3 marker)
        {
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
            var spot = t.gameObject.AddComponent<ClickSpot>();
            var so = new SerializedObject(spot);
            GameSceneBuilder.Prop(so, "label").stringValue = label;
            GameSceneBuilder.Prop(so, "actionText").stringValue = action;
            GameSceneBuilder.Prop(so, "markerOffset").vector3Value = marker;
            so.ApplyModifiedPropertiesWithoutUndo();
            return spot;
        }

        private static void SetUpLight(Light l, Color color, float intensity, float range)
        {
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }
    }
}
