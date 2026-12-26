using UnityEditor;
using UnityEngine;
using H = BungeoppangSim.Core.EditorTools.LowPolyHome;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 장사 끝나고 돌아가는 집 배치 (GameSceneBuilder가 "게임 씬에 적용" 때 부름).
    /// - 겉모습: 가판대 오른쪽 골목 (x 8~13), 문이 가판대 쪽(-X)을 봄. 문은 장사가 끝나면 나타남 (HomeTrip)
    /// - 방 안: 거리에서 안 보이는 먼 곳 (z -60). 집에 있을 때만 켜짐. 가구는 RoomBuilder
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
            GameObject room = RoomBuilder.Build(root, RoomPosition, out ClickSpot bed);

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
                L.Part("Soil", house, H.PlantSoil, L.Mat("PlantSoil", H.Soil, outline: 0f), new Vector3(-0.28f, 0f, z * 1.05f));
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

        internal static void SetUpLight(Light l, Color color, float intensity, float range)
        {
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }
    }
}
