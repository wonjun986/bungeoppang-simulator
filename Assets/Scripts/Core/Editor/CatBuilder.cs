using UnityEditor;
using UnityEngine;
using K = BungeoppangSim.Core.EditorTools.LowPolyCat;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>길고양이 배치 (GameSceneBuilder가 "게임 씬에 적용" 때 부름). 가판대 앞 가장자리, 손님 자리 1과 2 사이 (거스름돈 접시 반대편)</summary>
    internal static class CatBuilder
    {
        private static readonly Vector3 SeatPosition = new Vector3(-1.25f, 0f, 0.95f);
        private const float ModelScale = 1.2f;

        public static StreetCat Build(CatSettings settings, DayManager day)
        {
            Transform root = GameSceneBuilder.Empty("Cat", null, SeatPosition);
            var area = root.gameObject.AddComponent<BoxCollider>();
            area.center = new Vector3(0f, 0.36f, 0f);
            area.size = new Vector3(0.6f, 0.76f, 0.5f);
            area.enabled = false;

            var cat = root.gameObject.AddComponent<StreetCat>();
            var so = new SerializedObject(cat);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "dropArea").objectReferenceValue = area;
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform model = GameSceneBuilder.Empty("Model", root, Vector3.zero);
            model.localScale = Vector3.one * ModelScale;
            Material fur = L.Mat("CatFur", Color.white);
            Material mark = L.Mat("CatMark", Color.gray);
            Material white = L.Mat("CatWhite", K.White);
            GameObject body = L.Part("Body", model, K.Body, fur);
            L.Part("BodyWhite", model, K.BodyWhite, white);

            Transform head = GameSceneBuilder.Empty("Head", model, new Vector3(0f, 0.4f, -0.05f));
            GameObject headFur = L.Part("Fur", head, K.Head, fur);
            L.Part("White", head, K.HeadWhite, white);
            L.Part("Pink", head, K.PinkParts, L.Mat("CatPink", K.Pink, outline: 0f));
            L.Part("Dark", head, K.DarkParts, L.Mat("Dark", L.Dark, outline: 0f));
            GameObject stripes = L.Part("Stripes", head, K.Stripes, mark);

            Transform tail = GameSceneBuilder.Empty("Tail", model, new Vector3(0.04f, 0.06f, 0.16f));
            GameObject tailFur = L.Part("Fur", tail, K.Tail, fur);
            GameObject tailTip = L.Part("Tip", tail, K.TailTip, mark);

            // 앞발로 들고 먹음: 붕어빵을 세워서 넓은 쪽이 플레이어를 보게
            Transform snack = GameSceneBuilder.Empty("Snack", model, new Vector3(0f, 0.2f, -0.27f));
            snack.localEulerAngles = new Vector3(-72f, 0f, 0f);
            L.Part("Fish", snack, L.Fish, L.Mat("Baked", L.Baked), scale: new Vector3(0.42f, 0.42f, 0.42f));
            snack.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<StreetCatView>();
            var vso = new SerializedObject(view);
            GameSceneBuilder.Prop(vso, "cat").objectReferenceValue = cat;
            GameSceneBuilder.Prop(vso, "model").objectReferenceValue = model;
            GameSceneBuilder.Prop(vso, "head").objectReferenceValue = head;
            GameSceneBuilder.Prop(vso, "tail").objectReferenceValue = tail;
            GameSceneBuilder.Prop(vso, "snack").objectReferenceValue = snack;
            SetRenderers(GameSceneBuilder.Prop(vso, "furRenderers"), body, headFur, tailFur);
            SetRenderers(GameSceneBuilder.Prop(vso, "markRenderers"), stripes, tailTip);
            // 털 색: 치즈, 고등어(회색), 턱시도(검정), 카오스(갈색)
            SetCoats(GameSceneBuilder.Prop(vso, "coats"),
                (new Color(0.95f, 0.66f, 0.32f), new Color(0.78f, 0.44f, 0.16f)),
                (new Color(0.62f, 0.62f, 0.64f), new Color(0.32f, 0.32f, 0.36f)),
                (new Color(0.2f, 0.2f, 0.23f), new Color(0.97f, 0.95f, 0.9f)),
                (new Color(0.55f, 0.4f, 0.3f), new Color(0.27f, 0.18f, 0.13f)));
            vso.ApplyModifiedPropertiesWithoutUndo();
            return cat;
        }

        private static void SetRenderers(SerializedProperty p, params GameObject[] parts)
        {
            p.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = parts[i].GetComponent<Renderer>();
        }

        private static void SetCoats(SerializedProperty p, params (Color fur, Color mark)[] coats)
        {
            p.arraySize = coats.Length;
            for (int i = 0; i < coats.Length; i++)
            {
                p.GetArrayElementAtIndex(i).FindPropertyRelative("fur").colorValue = coats[i].fur;
                p.GetArrayElementAtIndex(i).FindPropertyRelative("mark").colorValue = coats[i].mark;
            }
        }
    }
}
