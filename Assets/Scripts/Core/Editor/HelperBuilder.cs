using UnityEditor;
using UnityEngine;
using H = BungeoppangSim.Core.EditorTools.LowPolyHelper;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>조수 배치 (GameSceneBuilder가 "게임 씬에 적용" 때 부름). 가판대 오른쪽 옆, 사장님 쪽 모서리 (돈통·그릇에 안 가리는 곳). Collider 없음</summary>
    internal static class HelperBuilder
    {
        private static readonly Vector3 StandPosition = new Vector3(4.9f, -1f, -1.3f);
        private static readonly Vector3 CornerPosition = new Vector3(4.95f, -1f, 1.6f); // 가판대 앞, 손님과 가판대 사이
        private const float Scale = 0.76f; // 손님보다 작게: 앞을 지나갈 때 손님 얼굴을 안 가림

        public static StallHelper Build(HelperSettings settings, DayManager day, CustomerSpawner spawner, MoneyDropper dropper, StreetCat cat, out HelperAdvice advice)
        {
            Transform root = GameSceneBuilder.Empty("Helper", null, StandPosition);
            var helper = root.gameObject.AddComponent<StallHelper>();
            var so = new SerializedObject(helper);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "moneyDropper").objectReferenceValue = dropper;
            GameSceneBuilder.Prop(so, "corner").vector3Value = CornerPosition;
            so.ApplyModifiedPropertiesWithoutUndo();

            advice = root.gameObject.AddComponent<HelperAdvice>();
            var aso = new SerializedObject(advice);
            GameSceneBuilder.Prop(aso, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(aso, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(aso, "spawner").objectReferenceValue = spawner;
            GameSceneBuilder.Prop(aso, "moneyDropper").objectReferenceValue = dropper;
            GameSceneBuilder.Prop(aso, "cat").objectReferenceValue = cat;
            aso.ApplyModifiedPropertiesWithoutUndo();

            BuildModel(root, helper, advice);
            return helper;
        }

        private static void BuildModel(Transform root, StallHelper helper, HelperAdvice advice)
        {
            const float waist = -0.42f, neck = 0.42f, eyeLine = 0.592f; // 손님과 같은 관절 자리
            Transform model = GameSceneBuilder.Empty("Model", root, Vector3.zero);
            model.localEulerAngles = new Vector3(0f, 50f, 0f); // 사장님 쪽
            Transform body = GameSceneBuilder.Empty("Body", model, new Vector3(0f, Scale, 0f)); // 발(y -1)이 바닥에
            body.localScale = Vector3.one * Scale;
            Transform torso = GameSceneBuilder.Empty("Torso", body, new Vector3(0f, waist, 0f));
            Transform torsoParts = GameSceneBuilder.Empty("Parts", torso, new Vector3(0f, -waist, 0f));
            Transform head = GameSceneBuilder.Empty("Head", torsoParts, new Vector3(0f, neck, 0f));
            Transform headParts = GameSceneBuilder.Empty("Parts", head, new Vector3(0f, -neck, 0f));
            Transform eyes = GameSceneBuilder.Empty("Eyes", headParts, new Vector3(0f, eyeLine, 0f));

            Material shirt = L.Mat("HelperShirt", new Color(0.97f, 0.94f, 0.86f));
            Material apron = L.Mat("HelperApron", new Color(0.93f, 0.42f, 0.18f));
            Material glove = L.Mat("HelperGlove", Color.white);
            Material dark = L.Mat("Dark", L.Dark, outline: 0f);
            Material baked = L.Mat("Baked", L.Baked);
            L.Part("Shirt", torsoParts, LowPolyCoats.CoatBody, shirt);
            L.Part("Collar", torsoParts, LowPolyCoats.CoatCollar, shirt);
            L.Part("Apron", torsoParts, H.Apron, apron);
            // 앞치마 가운데 붕어빵 그림 (납작하게 세움)
            L.Part("ApronFish", torsoParts, L.Fish, baked, new Vector3(0f, 0.12f, LowPolyCoats.Front(0f, 0.12f, 0.03f)),
                Quaternion.LookRotation(Vector3.right, Vector3.back).eulerAngles, new Vector3(0.27f, 0.16f, 0.27f));

            var arms = new Transform[2];
            var legs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                string lr = i == 0 ? "L" : "R";
                arms[i] = GameSceneBuilder.Empty($"Arm{lr}", torsoParts, new Vector3(side * LowPolyCoats.ShoulderX, LowPolyCoats.ShoulderY, 0f));
                arms[i].localEulerAngles = new Vector3(0f, 0f, side * 10f);
                L.Part("Sleeve", arms[i], LowPolyCoats.CoatSleeve, shirt);
                L.Part("Glove", arms[i], LowPolyCoats.Mitten(side), glove);
                legs[i] = GameSceneBuilder.Empty($"Leg{lr}", body, new Vector3(side * 0.12f, -0.4f, 0f));
                L.Part("Pants", legs[i], L.CustomerLeg, L.Mat("Pants", L.Pants));
                L.Part("Shoe", legs[i], L.CustomerShoe, apron);
            }

            L.Part("Face", headParts, L.CustomerHead, L.Mat("Skin", L.Skin));
            L.Part("Nose", headParts, L.CustomerNose, L.Mat("Nose", new Color(1f, 0.74f, 0.62f), outline: 0f));
            L.Part("Cheeks", headParts, L.CustomerCheeks, L.Mat("Cheek", L.Cheek, outline: 0f));
            L.Part("Smile", headParts, L.CustomerSmile, dark);
            L.Part("Shine", eyes, L.CustomerEyeShine, L.Mat("EyeShine", Color.white, emissive: true, outline: 0f, emission: 0.6f), new Vector3(0f, -eyeLine, 0f));
            L.Part("Mesh", eyes, L.CustomerEyes, dark, new Vector3(0f, -eyeLine, 0f));
            Material hair = L.Mat("HelperHair", new Color(0.36f, 0.22f, 0.15f));
            L.Part("Hair", headParts, LowPolyOutfits.ShortHair, hair);
            L.Part("Bangs", headParts, LowPolyOutfits.Bangs, hair);
            L.Part("HeadBand", headParts, H.HeadBand, apron);
            // 붕어빵 모자: 옆으로 눕힌 붕어빵을 앞으로 기울여서 앞에서도 물고기 모양이 보이게
            Transform hat = GameSceneBuilder.Empty("FishHat", headParts, new Vector3(0f, 0.915f, -0.02f));
            hat.localRotation = Quaternion.Euler(-42f, 0f, 0f) * Quaternion.Euler(0f, 82f, 0f);
            hat.localScale = new Vector3(0.68f, 0.8f, 0.68f);
            L.Part("Fish", hat, L.Fish, baked);
            L.Part("FishCrust", hat, L.FishCrust, L.Mat("BakedCrust", DonenessColors.Crust(L.Baked, 1f), outline: 0f));
            L.Part("FishEyes", hat, L.FishEyes, dark);

            var view = root.gameObject.AddComponent<StallHelperView>();
            var so = new SerializedObject(view);
            GameSceneBuilder.Prop(so, "helper").objectReferenceValue = helper;
            GameSceneBuilder.Prop(so, "advice").objectReferenceValue = advice;
            GameSceneBuilder.Prop(so, "model").objectReferenceValue = model;
            GameSceneBuilder.Prop(so, "torso").objectReferenceValue = torso;
            GameSceneBuilder.Prop(so, "head").objectReferenceValue = head;
            GameSceneBuilder.Prop(so, "eyes").objectReferenceValue = eyes;
            GameSceneBuilder.Prop(so, "armL").objectReferenceValue = arms[0];
            GameSceneBuilder.Prop(so, "armR").objectReferenceValue = arms[1];
            GameSceneBuilder.Prop(so, "legL").objectReferenceValue = legs[0];
            GameSceneBuilder.Prop(so, "legR").objectReferenceValue = legs[1];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
