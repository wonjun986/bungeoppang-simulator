using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using R = BungeoppangSim.Core.EditorTools.LowPolyRegulars;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>단골손님: 손님 프리팹에 단골 모습 붙이기, 하루 진행(Game)에 Regulars 붙이기, 선물 모델 (GameSceneBuilder가 부름)</summary>
    internal static class RegularBuilder
    {
        /// <summary>손님 프리팹에 단골 전용 머리·안경·옷을 꺼 둔 채로 붙이고 CustomerView에 연결 (RegularLook 순서)</summary>
        public static void AddLooks(SerializedObject view, Transform torso, Transform head, Transform[] legs, GameObject shortHair, GameObject bangs, GameObject scarf, CoatParts coat)
        {
            Material glasses = L.Mat("RegularGlasses", new Color(0.2f, 0.17f, 0.2f), outline: 0f);
            GameObject Off(GameObject go)
            {
                go.SetActive(false);
                return go;
            }

            GameObject perm = Off(L.Part("PermHair", head, LowPolyHair.PermHair, L.Mat("RegularPerm", new Color(0.74f, 0.72f, 0.74f))));
            GameObject round = Off(L.Part("RoundGlasses", head, R.RoundGlasses, glasses));
            GameObject vest = Off(L.Part("Vest", torso, R.Vest, L.Mat("RegularVest", new Color(0.98f, 0.7f, 0.76f))));
            GameObject trim = Off(L.Part("VestTrim", torso, R.VestTrim, L.Mat("RegularVestTrim", new Color(0.97f, 0.93f, 0.86f))));
            GameObject flowers = Off(L.Part("VestFlowers", torso, R.VestFlowers, L.Mat("RegularFlower", new Color(0.86f, 0.3f, 0.45f), outline: 0f)));

            var flowerPants = new GameObject[2];
            for (int i = 0; i < 2; i++) flowerPants[i] = Off(L.Part("Flowers", legs[i], LowPolyLegs.PantsFlowers, L.Mat("RegularPantsFlower", new Color(0.93f, 0.72f, 0.8f), outline: 0f)));

            GameObject bag = Off(L.Part("Backpack", torso, R.Backpack, L.Mat("RegularBag", new Color(0.98f, 0.74f, 0.2f))));
            L.Part("Trim", bag.transform, R.BackpackTrim, L.Mat("RegularBagTrim", new Color(0.45f, 0.3f, 0.2f), outline: 0.6f));
            L.Part("KeyRing", bag.transform, L.Fish, L.Mat("Baked", L.Baked), R.KeyRing, new Vector3(0f, 90f, 90f), new Vector3(0.1f, 0.1f, 0.1f));
            GameObject tag = Off(L.Part("NameTag", torso, R.NameTag, L.Mat("RegularNameTag", new Color(1f, 0.97f, 0.85f), outline: 0f)));

            GameObject swept = Off(L.Part("SweptBangs", head, LowPolyHair.SweptBangs, L.Mat("RegularBlackHair", new Color(0.14f, 0.12f, 0.13f))));
            GameObject square = Off(L.Part("SquareGlasses", head, R.SquareGlasses, glasses));
            GameObject shirt = Off(L.Part("Shirt", torso, R.Shirt, L.Mat("RegularShirt", new Color(0.97f, 0.97f, 0.96f), outline: 0f)));
            GameObject tie = Off(L.Part("Necktie", torso, R.Necktie, L.Mat("RegularTie", new Color(0.2f, 0.36f, 0.66f), outline: 0f)));
            GameObject lapels = Off(L.Part("Lapels", torso, R.Lapels, L.Mat("RegularLapels", new Color(0.3f, 0.33f, 0.4f), outline: 0f)));

            GameObject lanyard = Off(L.Part("Lanyard", torso, R.Lanyard, L.Mat("RegularLanyard", new Color(0.92f, 0.45f, 0.25f), outline: 0f)));
            L.Part("Card", lanyard.transform, R.IdCard, L.Mat("RegularNameTag", new Color(1f, 0.97f, 0.85f), outline: 0f));

            var black = new Color(0.14f, 0.12f, 0.13f);
            SerializedProperty looks = GameSceneBuilder.Prop(view, "regularLooks");
            looks.arraySize = 3;
            // 색 순서: 모자·장갑, 목도리, 머리, 바지
            Set(looks.GetArrayElementAtIndex((int)RegularLook.Grandma), new[] { perm, round, vest, trim, flowers, flowerPants[0], flowerPants[1], coat.snowBoots[0], coat.snowBoots[1] }, new[] { coat.buttons, coat.placket, coat.pockets, coat.boots[0], coat.boots[1] },
                new Color(0.93f, 0.91f, 0.86f), new Color(0.95f, 0.8f, 0.45f), new Color(0.74f, 0.72f, 0.74f), new Color(0.45f, 0.34f, 0.42f));
            Set(looks.GetArrayElementAtIndex((int)RegularLook.Student), new[] { shortHair, bangs, bag, tag, coat.collar, coat.sneakers[0], coat.sneakers[1] }, new[] { scarf, coat.boots[0], coat.boots[1] },
                new Color(0.98f, 0.74f, 0.2f), Color.white, black, new Color(0.38f, 0.4f, 0.45f));
            Set(looks.GetArrayElementAtIndex((int)RegularLook.Worker), new[] { shortHair, swept, square, shirt, tie, lapels, lanyard }, new[] { scarf, coat.buttons, coat.placket },
                new Color(0.22f, 0.2f, 0.22f), Color.white, black, new Color(0.24f, 0.26f, 0.32f));
        }

        private static void Set(SerializedProperty look, GameObject[] parts, GameObject[] hide, params Color[] tints)
        {
            SetObjects(look.FindPropertyRelative("parts"), parts);
            SetObjects(look.FindPropertyRelative("hide"), hide);
            SerializedProperty t = look.FindPropertyRelative("tints");
            t.arraySize = tints.Length;
            for (int i = 0; i < tints.Length; i++) t.GetArrayElementAtIndex(i).colorValue = tints[i];
        }

        internal static void SetObjects(SerializedProperty p, IReadOnlyList<GameObject> list)
        {
            p.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }

        /// <summary>단골손님: 하루 진행(Game)에 붙이고, 선물을 보여주는 오브젝트를 만듦</summary>
        public static Regulars Build(RegularSettings settings, DayManager day, CustomerSpawner spawner)
        {
            var regulars = day.gameObject.AddComponent<Regulars>();
            var so = new SerializedObject(regulars);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "spawner").objectReferenceValue = spawner;
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform root = GameSceneBuilder.Empty("RegularGifts", day.transform, Vector3.zero);
            var view = root.gameObject.AddComponent<RegularGiftView>();
            var vso = new SerializedObject(view);
            GameSceneBuilder.Prop(vso, "regulars").objectReferenceValue = regulars;
            SetObjects(GameSceneBuilder.Prop(vso, "gifts"), BuildGifts(root));
            vso.ApplyModifiedPropertiesWithoutUndo();
            return regulars;
        }

        /// <summary>선물 모델 셋 (꺼 둔 채로, RegularSettings.regulars 순서: 목도리, 가게 그림, 텀블러)</summary>
        public static GameObject[] BuildGifts(Transform parent)
        {
            Transform scarf = GameSceneBuilder.Empty("Scarf", parent, Vector3.zero);
            L.Part("Knit", scarf, R.GiftScarf, L.Mat("GiftScarf", new Color(0.82f, 0.24f, 0.22f)));
            L.Part("Stripes", scarf, R.GiftScarfStripes, L.Mat("GiftScarfStripe", new Color(0.98f, 0.94f, 0.85f)));

            Transform picture = GameSceneBuilder.Empty("Picture", parent, Vector3.zero);
            L.Part("Frame", picture, R.GiftFrame, L.Mat("Wood", L.Wood));
            L.Part("Paper", picture, R.GiftPaper, L.Mat("GiftPaper", new Color(0.99f, 0.97f, 0.9f), outline: 0f));
            L.Part("Roof", picture, R.DrawingRoof, L.Mat("GiftDrawRoof", new Color(0.88f, 0.28f, 0.22f), outline: 0f));
            L.Part("Stall", picture, R.DrawingStall, L.Mat("GiftDrawStall", new Color(0.66f, 0.44f, 0.27f), outline: 0f));
            L.Part("Face", picture, R.DrawingFace, L.Mat("GiftDrawFace", new Color(1f, 0.82f, 0.66f), outline: 0f));
            L.Part("Fish", picture, L.Fish, L.Mat("Baked", L.Baked), new Vector3(0f, 0.16f, -0.02f), Quaternion.LookRotation(Vector3.right, Vector3.back).eulerAngles, new Vector3(0.14f, 0.05f, 0.14f));

            Transform tumbler = GameSceneBuilder.Empty("Tumbler", parent, Vector3.zero);
            L.Part("Body", tumbler, R.GiftTumbler, L.Mat("GiftTumbler", new Color(0.3f, 0.62f, 0.6f), 0.4f));
            L.Part("Lid", tumbler, R.GiftTumblerLid, L.Mat("GiftTumblerLid", new Color(0.97f, 0.95f, 0.9f), 0.3f));
            L.Part("Heart", tumbler, R.GiftTumblerHeart, L.Mat("Cheek", L.Cheek, outline: 0f));

            var gifts = new[] { scarf.gameObject, picture.gameObject, tumbler.gameObject };
            foreach (GameObject g in gifts) g.SetActive(false);
            return gifts;
        }
    }
}
