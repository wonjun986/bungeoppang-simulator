using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using A = BungeoppangSim.Core.EditorTools.LowPolyAquarium;
using B = BungeoppangSim.Core.EditorTools.LowPolyBear;
using D = BungeoppangSim.Core.EditorTools.LowPolyDecor;
using H = BungeoppangSim.Core.EditorTools.LowPolyHome;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 집 꾸미기 자리와 물건 배치 (HomeBuilder가 부름). 사기 전 자리 표시(점선)와 산 뒤 모델을 같이 만들고, 모델은 꺼 둠.
    /// 이름·값은 HomeSettings.decorItems에서 id로 찾음. 자리를 옮기면 HomeSettings의 걷는 범위(room.areas)도 확인
    /// </summary>
    internal static class HomeDecorBuilder
    {
        public static HomeShop Build(Transform home, Transform room, HomeSettings settings, DayManager day, HomeTrip trip)
        {
            var items = new List<HomeDecor>();
            void Add(HomeDecor item) { if (item != null) items.Add(item); }

            // 왼쪽 벽 앞 / 오른쪽 벽 앞 / 이불 발치 옆 / 서랍장 위 / 창문 벽 위 / 서랍장 위쪽 벽
            Add(Slot(room, settings, "tree", new Vector3(-2.52f, 0f, -0.65f), 0f, new Vector3(0f, 0.9f, 0f), new Vector3(0.9f, 1.8f, 0.9f), 0f, BuildTree));
            Add(Slot(room, settings, "tv", new Vector3(2.72f, 0f, -1.25f), 90f, new Vector3(0f, 0.6f, 0f), new Vector3(1.15f, 1.2f, 0.46f), 0f, BuildTv));
            Add(Slot(room, settings, "bear", new Vector3(2.7f, 0f, -0.25f), 50f, new Vector3(0f, 0.38f, 0f), new Vector3(0.5f, 0.76f, 0.5f), 0f, BuildBear));
            Add(Slot(room, settings, "aquarium", new Vector3(-2.66f, 0.875f, 1.06f), -90f, new Vector3(0f, 0.2f, 0f), new Vector3(0.54f, 0.4f, 0.34f), 0f, BuildAquarium));
            Add(Slot(room, settings, "lights", new Vector3(0f, 2.36f, 2.44f), 0f, new Vector3(0f, -0.08f, 0f), new Vector3(5.8f, 0.34f, 0.12f), 90f, BuildLights));
            Add(Slot(room, settings, "neon", new Vector3(-2.97f, 1.85f, 1.06f), -90f, Vector3.zero, new Vector3(1.04f, 0.6f, 0.12f), 90f, BuildNeon));

            var shop = home.gameObject.AddComponent<HomeShop>();
            var so = new SerializedObject(shop);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "home").objectReferenceValue = trip;
            SetArray(GameSceneBuilder.Prop(so, "items"), items.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            return shop;
        }

        // 한 자리: 누르는 영역(center, size) + 점선 + 모델. slotTilt 90이면 점선을 벽에 세움
        private static HomeDecor Slot(Transform room, HomeSettings settings, string id, Vector3 pos, float yaw, Vector3 center, Vector3 size,
            float slotTilt, Action<Transform, HomeDecorView> build)
        {
            DecorItem info = settings.FindDecor(id);
            if (info == null) return null; // 목록에서 뺀 물건

            Transform root = GameSceneBuilder.Empty($"Decor_{id}", room, pos);
            root.localEulerAngles = new Vector3(0f, yaw, 0f);
            ClickSpot spot = HomeBuilder.AddSpot(root, info.label, "사서 놓기", center, size, center);

            bool wall = slotTilt > 0f;
            GameObject dashes = L.Part("Placeholder", root, D.Slot(id, size.x, wall ? size.y : size.z),
                L.Mat("DecorSlot", new Color(0.95f, 0.55f, 0.15f), outline: 0f), wall ? center : Vector3.zero, new Vector3(-slotTilt, 0f, 0f));
            Transform model = GameSceneBuilder.Empty("Model", root, Vector3.zero);

            var decor = root.gameObject.AddComponent<HomeDecor>();
            var so = new SerializedObject(decor);
            GameSceneBuilder.Prop(so, "id").stringValue = id;
            GameSceneBuilder.Prop(so, "spot").objectReferenceValue = spot;
            GameSceneBuilder.Prop(so, "area").objectReferenceValue = root.GetComponent<Collider>();
            GameSceneBuilder.Prop(so, "model").objectReferenceValue = model.gameObject;
            GameSceneBuilder.Prop(so, "placeholder").objectReferenceValue = dashes;
            so.ApplyModifiedPropertiesWithoutUndo();

            var view = root.gameObject.AddComponent<HomeDecorView>();
            var vso = new SerializedObject(view);
            GameSceneBuilder.Prop(vso, "decor").objectReferenceValue = decor;
            GameSceneBuilder.Prop(vso, "model").objectReferenceValue = model;
            vso.ApplyModifiedPropertiesWithoutUndo();
            build(model, view);
            model.gameObject.SetActive(false);
            return decor;
        }

        // ---- 물건들 ----
        private static void BuildTree(Transform t, HomeDecorView view)
        {
            L.Part("Pot", t, D.TreePot, L.Mat("HousePot", H.Pot));
            L.Part("Trunk", t, D.TreeTrunk, L.Mat("HouseFrame", H.Frame));
            L.Part("Leaves", t, D.TreeLeaves(false), L.Mat("DecorTree", D.TreeGreen));
            L.Part("Tips", t, D.TreeLeaves(true), L.Mat("DecorTreeLight", D.TreeLight, outline: 0f));
            L.Part("Garland", t, D.TreeGarland, L.Mat("DecorRibbon", D.Gold));
            L.Part("Hooks", t, D.TreeHooks, L.Mat("Coin", L.Coin, 0.55f));
            Color[] colors = { D.Red, D.Gold, D.Blue };
            var balls = new Renderer[3];
            for (int i = 0; i < 3; i++) balls[i] = Glow($"Balls{i}", t, D.TreeBalls(i), $"DecorBulb{i}", colors[i]);
            L.Part("Star", t, D.Star, L.Mat("DecorStar", D.Gold, emissive: true, emission: 1.2f), new Vector3(0f, 1.8f, 0f), new Vector3(90f, -65f, 0f)); // 현관 쪽을 봄

            Gift(t, new Vector3(0.24f, 0f, -0.27f), 18f, 0.19f, L.Mat("DecorGiftRed", D.Red), L.Mat("RoomMattress", H.Mattress));
            Gift(t, new Vector3(0.36f, 0f, -0.04f), -12f, 0.14f, L.Mat("RoomPillow", H.Pillow), L.Mat("DecorRibbon", D.Gold));
            SetMotion(view, HomeDecorView.Motion.Twinkle, balls);
        }

        private static void Gift(Transform t, Vector3 pos, float yaw, float size, Material box, Material ribbon)
        {
            Transform g = GameSceneBuilder.Empty("Gift", t, pos);
            g.localEulerAngles = new Vector3(0f, yaw, 0f);
            g.localScale = Vector3.one * size;
            L.Part("Box", g, D.GiftBox, box);
            L.Part("Ribbon", g, D.GiftRibbon, ribbon);
        }

        private static readonly Vector3 PictureAt = new Vector3(-0.09f, 0.69f, -0.179f);

        private static void BuildTv(Transform t, HomeDecorView view)
        {
            L.Part("Stand", t, D.TvStand, L.Mat("Wood", L.Wood));
            L.Part("Tapes", t, D.TvTapes, L.Mat("DecorTvTape", D.TvTape));
            L.Part("TapeLabels", t, D.TvTapeLabels, L.Mat("TarpLight", L.TarpLight));
            L.Part("Body", t, D.TvBody, L.Mat("DecorTvCase", D.TvCase));
            L.Part("Bezel", t, D.TvBezel, L.Mat("Dark", L.Dark, outline: 0f));
            L.Part("Knobs", t, D.TvKnobs, L.Mat("Coin", L.Coin, 0.55f));
            Renderer screen = Glow("Screen", t, D.TvScreen, "DecorTvScreen", new Color(0.45f, 0.75f, 1f));
            // 화면 속 붕어빵: 납작하게 눌러 화면에 붙임 (윗면이 앞을 보고 머리가 오른쪽)
            Vector3 flat = (Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f)).eulerAngles;
            L.Part("Picture", t, L.Fish, L.Mat("DecorTvPicture", new Color(0.85f, 0.5f, 0.2f), emissive: true, emission: 0.6f),
                PictureAt, flat, new Vector3(0.4f, 0.03f, 0.4f));
            Material line = L.Mat("DecorTvPictureLine", new Color(0.5f, 0.24f, 0.08f), emissive: true, emission: 0.4f);
            L.Part("PictureCrust", t, L.FishCrust, line, PictureAt, flat, new Vector3(0.4f, 0.03f, 0.4f));
            L.Part("PictureEye", t, L.FishEyes, line, PictureAt, flat, new Vector3(0.4f, 0.03f, 0.4f));
            SetMotion(view, HomeDecorView.Motion.Screen, new[] { screen });
        }

        private static void BuildBear(Transform t, HomeDecorView view)
        {
            Transform b = GameSceneBuilder.Empty("Bear", t, Vector3.zero);
            b.localScale = Vector3.one * 1.15f;
            L.Part("Body", b, B.BearBody, L.Mat("DecorBearFur", D.BearFur));
            L.Part("Cream", b, B.BearCreamParts, L.Mat("DecorBearCream", D.BearCream, outline: 0f));
            L.Part("Dark", b, B.BearDark, L.Mat("Dark", L.Dark, outline: 0f));
            L.Part("Shine", b, B.BearShine, L.Mat("CatEyeShine", Color.white, emissive: true, emission: 0.6f));
            L.Part("Scarf", b, B.BearScarf(false), L.Mat("DecorGiftRed", D.Red));
            L.Part("ScarfStripe", b, B.BearScarf(true), L.Mat("BearScarfStripe", L.TarpLight, outline: 0f));
        }

        private static void BuildAquarium(Transform t, HomeDecorView view)
        {
            L.Part("Frame", t, A.AquariumFrame, L.Mat("Dark", L.Dark, outline: 0f));
            L.Part("Water", t, A.AquariumWater, L.Mat("DecorWater", D.Water, emissive: true, emission: 0.55f));
            L.Part("Sand", t, A.AquariumSand, L.Mat("DecorSand", D.Sand, outline: 0f));
            L.Part("Rocks", t, A.AquariumRocks, L.Mat("DecorPebble", D.Pebble));
            L.Part("Plants", t, A.AquariumPlants(0), L.Mat("RoomLeaf", H.RoomLeaf));
            L.Part("Grass", t, A.AquariumPlants(1), L.Mat("DecorWaterPlant", D.WaterPlant, outline: 0f));
            L.Part("Bubbles", t, A.AquariumBubbles, L.Mat("DecorBubble", new Color(0.85f, 0.95f, 1f), emissive: true, emission: 0.6f));
            var fish = new Transform[2];
            for (int i = 0; i < fish.Length; i++)
            {
                fish[i] = GameSceneBuilder.Empty($"Goldfish{i}", t, new Vector3(0f, 0.15f + i * 0.09f, 0f));
                L.Part("Body", fish[i], A.GoldfishMesh, i == 0 ? L.Mat("DecorGoldfish", D.Goldfish) : L.Mat("DecorGiftRed", D.Red));
                L.Part("Eyes", fish[i], A.GoldfishEyes, L.Mat("Dark", L.Dark, outline: 0f));
            }
            SetMotion(view, HomeDecorView.Motion.Swim, null, fish);
        }

        private static void BuildLights(Transform t, HomeDecorView view)
        {
            L.Part("Wire", t, D.LightsWire, L.Mat("Dark", L.Dark, outline: 0f));
            Color[] colors = { D.Red, D.Gold, D.Blue, D.Green };
            var bulbs = new Renderer[4];
            for (int i = 0; i < 4; i++) bulbs[i] = Glow($"Bulbs{i}", t, D.LightsBulbs(i), $"DecorBulb{i}", colors[i]);
            SetMotion(view, HomeDecorView.Motion.Twinkle, bulbs);
        }

        private static void BuildNeon(Transform t, HomeDecorView view)
        {
            L.Part("Board", t, D.NeonPanel, L.Mat("DecorNeonBoard", D.NeonBoard));
            L.Part("Clips", t, D.NeonClips, L.Mat("Dark", L.Dark, outline: 0f));
            L.Part("Body", t, D.NeonBody, L.Mat("DecorNeonOrange", D.NeonOrange, emissive: true, emission: 0.85f));
            L.Part("Detail", t, D.NeonDetail, L.Mat("DecorNeonPink", D.NeonPink, emissive: true, emission: 0.85f));
        }

        // ---- 도우미 ----
        private static Renderer Glow(string name, Transform parent, Mesh mesh, string mat, Color color) =>
            L.Part(name, parent, mesh, L.Mat(mat, color, emissive: true, emission: 1f)).GetComponent<Renderer>();

        private static void SetMotion(HomeDecorView view, HomeDecorView.Motion motion, Renderer[] glow, Transform[] swimmers = null)
        {
            var so = new SerializedObject(view);
            GameSceneBuilder.Prop(so, "motion").enumValueIndex = (int)motion;
            if (glow != null) SetArray(GameSceneBuilder.Prop(so, "glow"), glow);
            if (swimmers != null) SetArray(GameSceneBuilder.Prop(so, "swimmers"), swimmers);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedProperty p, UnityEngine.Object[] values)
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
