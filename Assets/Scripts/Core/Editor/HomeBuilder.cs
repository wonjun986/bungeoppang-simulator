using UnityEditor;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 장사 끝나고 돌아가는 집 배치 (GameSceneBuilder가 "게임 씬에 적용" 때 부름).
    /// - 겉모습: 가판대 오른쪽 골목 (x 8~13), 문이 가판대 쪽(-X)을 봄. 문은 장사가 끝나면 나타남 (HomeTrip). 모양은 AlleyBuilder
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
            Transform house = GameSceneBuilder.Empty("House", root, HousePosition);
            AlleyBuilder.Build(root, house);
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

        /// <summary>장사가 끝나면 나타나는 문 (모양은 AlleyBuilder): 문등 빛과 누르는 곳</summary>
        private static GameObject BuildDoor(Transform house, out ClickSpot spot)
        {
            Transform door = GameSceneBuilder.Empty("Door", house, Vector3.zero);
            AlleyBuilder.BuildDoor(door);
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
