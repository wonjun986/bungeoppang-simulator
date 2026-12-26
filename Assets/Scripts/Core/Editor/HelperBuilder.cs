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
            Transform model = GameSceneBuilder.Empty("Model", root, Vector3.zero);
            model.localEulerAngles = new Vector3(0f, 50f, 0f); // 사장님 쪽
            Transform body = GameSceneBuilder.Empty("Body", model, new Vector3(0f, Scale, 0f)); // 발(y -1)이 바닥에
            body.localScale = Vector3.one * Scale;
            PersonBuilder.Joints(body, out Transform torso, out Transform torsoParts, out Transform head, out Transform headParts, out Transform eyes);

            Material shirt = L.Mat("HelperShirt", new Color(0.97f, 0.94f, 0.86f));
            Material apron = L.Mat("HelperApron", new Color(0.93f, 0.42f, 0.18f));
            Material trim = L.Mat("HelperTrim", new Color(1f, 0.93f, 0.78f), outline: 0f);
            Material cotton = L.Mat("HelperGlove", Color.white);
            Material palm = L.Mat("HelperPalm", new Color(0.86f, 0.24f, 0.2f));
            Material dark = L.Mat("Dark", L.Dark, outline: 0f);
            Material baked = L.Mat("Baked", L.Baked);
            L.Part("Shirt", torsoParts, H.Sweater, shirt);
            L.Part("Kerchief", torsoParts, H.Kerchief, L.Mat("HelperKerchief", new Color(0.24f, 0.45f, 0.72f)));
            L.Part("Apron", torsoParts, H.Apron, apron);
            L.Part("ApronTrim", torsoParts, H.ApronTrim, trim);
            L.Part("Towel", torsoParts, H.TowelCloth, cotton);
            // 앞치마 가운데 붕어빵 그림 (납작하게 세움)
            L.Part("ApronFish", torsoParts, L.Fish, baked, new Vector3(0f, 0.115f, H.Front(0f, 0.115f, 0.03f)),
                Quaternion.LookRotation(Vector3.right, Vector3.back).eulerAngles, new Vector3(0.25f, 0.14f, 0.25f));

            var arms = new Transform[2];
            var legs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                arms[i] = PersonBuilder.Arm(torsoParts, i);
                L.Part("Sleeve", arms[i], H.Sleeve, shirt);
                L.Part("Glove", arms[i], LowPolyCoats.Mitten(side), cotton);
                L.Part("Palm", arms[i], H.GlovePalm(side), palm);
                legs[i] = PersonBuilder.Leg(body, i);
                L.Part("Pants", legs[i], LowPolyLegs.Pants, L.Mat("Pants", L.Pants));
                L.Part("Shoe", legs[i], LowPolyLegs.Sneaker, apron);
                L.Part("ShoeTrim", legs[i], LowPolyLegs.SneakerTrim, L.Mat("SneakerTrim", new Color(0.97f, 0.96f, 0.94f), outline: 0.6f));
            }

            Material hair = L.Mat("HelperHair", new Color(0.36f, 0.22f, 0.15f));
            PersonBuilder.Face(headParts, eyes, hair, true, out _, out _);
            L.Part("Hair", headParts, LowPolyHair.ShortHair, hair);
            L.Part("Bangs", headParts, LowPolyHair.Bangs, hair);
            L.Part("HeadBand", headParts, H.Cap, apron);
            L.Part("CapTrim", headParts, H.CapTrim, trim);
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
