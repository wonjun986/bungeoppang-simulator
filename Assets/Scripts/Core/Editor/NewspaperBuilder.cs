using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 신문 엔딩 배치 (GameSceneBuilder가 집·강화·고양이를 만든 뒤에 부름).
    /// 사진 카메라(손님 쪽에서 가판대를 봄, 늘 꺼짐)와 사진에만 나오는 조수(손 흔들기, 폐업 팻말)·고양이 모델 (게임에 있는 모델을 복사, 평소에는 꺼짐)
    /// </summary>
    internal static class NewspaperBuilder
    {
        private static readonly Vector3 Eye = new Vector3(0f, 1.05f, 4.9f);
        private static readonly Vector3 LookAt = new Vector3(0f, 0.66f, 0f);
        private const float FieldOfView = 31f;
        private static readonly Vector3[] GiftPlaces = { new Vector3(0.12f, 0f, 0.95f), new Vector3(0.62f, 0f, 0.8f), new Vector3(-1.15f, 0f, 0.9f) };

        public static NewsReporter Build(NewspaperSettings settings, MoldSettings mold, StallUpgradeSettings workshopSettings, DayManager day, CustomerSpawner spawner,
            Reputation reputation, FlipCombo combo, CatFriend friend, StreetCat cat, StallHelper helper, StallWorkshop workshop, HomeShop shop, ReviewBook reviews, Regulars regulars)
        {
            Transform root = GameSceneBuilder.Empty("NewsPhoto", null, Vector3.zero);
            var cam = GameSceneBuilder.Empty("PhotoCamera", root, Eye).gameObject.AddComponent<Camera>();
            cam.transform.LookAt(LookAt);
            cam.fieldOfView = FieldOfView;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.clearFlags = Camera.main.clearFlags;
            cam.backgroundColor = Camera.main.backgroundColor;
            cam.enabled = false;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;

            Transform poses = GameSceneBuilder.Empty("Poses", root, Vector3.zero);
            Transform wave = Copy(helper.transform.Find("Model"), poses, new Vector3(0.12f, -1f, -1.25f), 1.62f);
            wave.Find("Body/Torso/Parts/ArmL").localEulerAngles = new Vector3(0f, 0f, -150f); // 손 흔들기
            Transform closing = Copy(helper.transform.Find("Model"), poses, new Vector3(0.12f, -0.86f, -1.1f), 1.62f);
            closing.name = "HelperClosing";
            HoldSign(closing.Find("Body/Torso/Parts"));
            Transform c = Copy(cat.transform.Find("Model"), poses, new Vector3(-0.62f, 0f, 0.85f), 1.35f);
            c.Find("Head").localEulerAngles = new Vector3(0f, 0f, 8f);
            // 단골 선물: 가판대 앞쪽에 나란히 (받은 것만 켬)
            GameObject[] gifts = RegularBuilder.BuildGifts(poses);
            for (int i = 0; i < gifts.Length; i++)
            {
                gifts[i].transform.localPosition = GiftPlaces[i];
                gifts[i].transform.localEulerAngles = new Vector3(0f, 180f, 0f);
                gifts[i].transform.localScale = Vector3.one * 0.62f;
            }
            poses.gameObject.SetActive(false);

            var photographer = root.gameObject.AddComponent<NewsPhotographer>();
            var pso = new SerializedObject(photographer);
            GameSceneBuilder.Prop(pso, "photoCamera").objectReferenceValue = cam;
            GameSceneBuilder.Prop(pso, "poses").objectReferenceValue = poses.gameObject;
            GameSceneBuilder.Prop(pso, "wavePose").objectReferenceValue = wave.gameObject;
            GameSceneBuilder.Prop(pso, "closingPose").objectReferenceValue = closing.gameObject;
            GameSceneBuilder.Prop(pso, "catPose").objectReferenceValue = c.gameObject;
            RegularBuilder.SetObjects(GameSceneBuilder.Prop(pso, "giftPoses"), gifts);
            GameSceneBuilder.Prop(pso, "streetCat").objectReferenceValue = cat.GetComponent<StreetCatView>();
            GameSceneBuilder.Prop(pso, "helper").objectReferenceValue = helper;
            SetRenderers(GameSceneBuilder.Prop(pso, "catFur"), c, "Body", "Head/Fur", "Tail/Fur");
            SetRenderers(GameSceneBuilder.Prop(pso, "catMark"), c, "Head/Stripes", "Tail/Tip", "Marks");
            pso.ApplyModifiedPropertiesWithoutUndo();

            var reporter = day.gameObject.AddComponent<NewsReporter>();
            var so = new SerializedObject(reporter);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "moldSettings").objectReferenceValue = mold;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "spawner").objectReferenceValue = spawner;
            GameSceneBuilder.Prop(so, "reputation").objectReferenceValue = reputation;
            GameSceneBuilder.Prop(so, "combo").objectReferenceValue = combo;
            GameSceneBuilder.Prop(so, "streetCat").objectReferenceValue = cat;
            GameSceneBuilder.Prop(so, "cat").objectReferenceValue = friend;
            GameSceneBuilder.Prop(so, "workshop").objectReferenceValue = workshop;
            GameSceneBuilder.Prop(so, "workshopSettings").objectReferenceValue = workshopSettings;
            GameSceneBuilder.Prop(so, "shop").objectReferenceValue = shop;
            GameSceneBuilder.Prop(so, "reviews").objectReferenceValue = reviews;
            GameSceneBuilder.Prop(so, "regulars").objectReferenceValue = regulars;
            GameSceneBuilder.Prop(so, "photographer").objectReferenceValue = photographer;
            so.ApplyModifiedPropertiesWithoutUndo();
            return reporter;
        }

        // 폐업 사진: 가슴 앞에 "그동안 감사합니다" 팻말을 두 손으로 들고 고개를 조금 숙임
        private static void HoldSign(Transform parts)
        {
            parts.Find("ArmL").localEulerAngles = new Vector3(48f, 0f, -26f);
            parts.Find("ArmR").localEulerAngles = new Vector3(48f, 0f, 26f);
            parts.Find("Head").localEulerAngles = new Vector3(-9f, 0f, 7f);
            Transform sign = GameSceneBuilder.Empty("Sign", parts, new Vector3(0f, 0.02f, -0.44f));
            L.Part("Frame", sign, L.Save("NewsSignFrame", m => m.Box(Vector3.zero, new Vector3(0.98f, 0.52f, 0.035f))), L.Mat("Wood", L.Wood));
            L.Part("Paper", sign, L.Save("NewsSignPaper", m => m.Box(new Vector3(0f, 0f, -0.02f), new Vector3(0.92f, 0.46f, 0.01f))), L.Mat("GiftPaper", new Color(0.99f, 0.97f, 0.9f), outline: 0f));
            L.Part("Text", sign, L.Save("NewsSignText", m =>
            {
                LowPolyHangul.Word(m, "그동안", new Vector3(0f, 0.105f, -0.03f), 0.13f, 0.01f);
                LowPolyHangul.Word(m, "감사합니다", new Vector3(0f, -0.09f, -0.03f), 0.13f, 0.01f);
            }), L.Mat("Dark", L.Dark, outline: 0f));
        }

        // 게임에 있는 모델을 복사해서 손님 쪽(+Z)을 보게
        private static Transform Copy(Transform model, Transform parent, Vector3 at, float scale)
        {
            Transform t = Object.Instantiate(model.gameObject, parent).transform;
            t.name = model.parent.name;
            t.localPosition = at;
            t.localEulerAngles = new Vector3(0f, 180f, 0f);
            t.localScale = Vector3.one * scale;
            t.gameObject.SetActive(true);
            return t;
        }

        private static void SetRenderers(SerializedProperty p, Transform root, params string[] paths)
        {
            p.arraySize = paths.Length;
            for (int i = 0; i < paths.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = root.Find(paths[i]).GetComponent<Renderer>();
        }
    }
}
