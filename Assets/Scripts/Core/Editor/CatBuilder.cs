using UnityEditor;
using UnityEngine;
using K = BungeoppangSim.Core.EditorTools.LowPolyCat;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>길고양이 배치 (GameSceneBuilder가 "게임 씬에 적용" 때 부름). 가판대 앞 가장자리, 손님 자리 1과 2 사이 (거스름돈 접시 반대편). 친구가 되면 집에 있는 고양이는 BuildFriend</summary>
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

            Transform model = BuildSitting(root, out Transform head, out Transform tail, out GameObject collar, out GameObject[] fur, out GameObject[] mark);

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
            SetRenderers(GameSceneBuilder.Prop(vso, "furRenderers"), fur);
            SetRenderers(GameSceneBuilder.Prop(vso, "markRenderers"), mark);
            GameSceneBuilder.Prop(vso, "collar").objectReferenceValue = collar;
            // 털 색: 치즈, 고등어(회색), 턱시도(검정), 카오스(갈색)
            SetCoats(GameSceneBuilder.Prop(vso, "coats"),
                (new Color(0.95f, 0.66f, 0.32f), new Color(0.78f, 0.44f, 0.16f)),
                (new Color(0.62f, 0.62f, 0.64f), new Color(0.32f, 0.32f, 0.36f)),
                (new Color(0.2f, 0.2f, 0.23f), new Color(0.97f, 0.95f, 0.9f)),
                (new Color(0.55f, 0.4f, 0.3f), new Color(0.27f, 0.18f, 0.13f)));
            vso.ApplyModifiedPropertiesWithoutUndo();
            return cat;
        }

        // 앉은 모델: 가판대에 오는 고양이와 집에 있는 고양이가 같이 씀
        private static Transform BuildSitting(Transform root, out Transform head, out Transform tail, out GameObject collar, out GameObject[] furParts, out GameObject[] markParts)
        {
            Transform model = GameSceneBuilder.Empty("Model", root, Vector3.zero);
            model.localScale = Vector3.one * ModelScale;
            Material fur = L.Mat("CatFur", Color.white);
            Material mark = L.Mat("CatMark", Color.gray);
            GameObject body = L.Part("Body", model, K.Body, fur);
            L.Part("BodyWhite", model, K.BodyWhite, L.Mat("CatWhite", K.White));

            head = GameSceneBuilder.Empty("Head", model, new Vector3(0f, 0.4f, -0.05f));
            GameObject headFur = BuildHead(head, K.DarkParts, out GameObject stripes);
            tail = GameSceneBuilder.Empty("Tail", model, new Vector3(0.04f, 0.06f, 0.16f));
            GameObject tailFur = L.Part("Fur", tail, K.Tail, fur);
            GameObject tailTip = L.Part("Tip", tail, K.TailTip, mark);

            Transform c = GameSceneBuilder.Empty("Collar", model, Vector3.zero);
            L.Part("Band", c, K.Collar, L.Mat("CatCollar", K.CollarRed));
            L.Part("Bell", c, L.Sphere, L.Mat("Coin", L.Coin, 0.55f), new Vector3(0f, 0.345f, -0.175f), scale: Vector3.one * 0.05f);
            collar = c.gameObject;
            furParts = new[] { body, headFur, tailFur };
            markParts = new[] { stripes, tailTip };
            return model;
        }

        private static GameObject BuildHead(Transform head, Mesh face, out GameObject stripes)
        {
            GameObject fur = L.Part("Fur", head, K.Head, L.Mat("CatFur", Color.white));
            L.Part("White", head, K.HeadWhite, L.Mat("CatWhite", K.White));
            L.Part("Pink", head, K.PinkParts, L.Mat("CatPink", K.Pink, outline: 0f));
            L.Part("Dark", head, face, L.Mat("Dark", L.Dark, outline: 0f));
            stripes = L.Part("Stripes", head, K.Stripes, L.Mat("CatMark", Color.gray));
            return fur;
        }

        /// <summary>데려온 고양이: 집에 가는 길을 앞장서고, 이불 위에서 잠 (집을 만든 뒤에 부름)</summary>
        public static CatFriend BuildFriend(CatSettings settings, StreetCat cat, DayManager day, HomeTrip home, Transform player)
        {
            Transform place = GameSceneBuilder.Empty("CatPlace", home.transform.Find("Room/Bed"), new Vector3(0.2f, 0.255f, -0.52f));
            Transform root = GameSceneBuilder.Empty("CatFriend", home.transform, Vector3.zero);
            ClickSpot spot = HomeBuilder.AddSpot(root, "고양이", "쓰다듬기", new Vector3(0f, 0.28f, 0f), new Vector3(0.66f, 0.56f, 0.56f), new Vector3(0f, 0.7f, 0f));
            var area = root.GetComponent<BoxCollider>();
            area.enabled = false;

            var friend = root.gameObject.AddComponent<CatFriend>();
            var so = new SerializedObject(friend);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "cat").objectReferenceValue = cat;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "home").objectReferenceValue = home;
            GameSceneBuilder.Prop(so, "player").objectReferenceValue = player;
            GameSceneBuilder.Prop(so, "spot").objectReferenceValue = spot;
            GameSceneBuilder.Prop(so, "area").objectReferenceValue = area;
            GameSceneBuilder.Prop(so, "bedPlace").objectReferenceValue = place;
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform sitting = BuildSitting(root, out Transform head, out Transform tail, out _, out GameObject[] fur, out GameObject[] mark);
            Transform curled = GameSceneBuilder.Empty("Curled", root, Vector3.zero);
            curled.localScale = Vector3.one * ModelScale;
            curled.localEulerAngles = new Vector3(0f, 18f, 0f);
            GameObject body = L.Part("Body", curled, K.CurledBody, L.Mat("CatFur", Color.white));
            GameObject tip = L.Part("TailTip", curled, K.CurledTailTip, L.Mat("CatMark", Color.gray));
            Transform sleepHead = GameSceneBuilder.Empty("Head", curled, new Vector3(-0.16f, 0.035f, -0.1f));
            sleepHead.localEulerAngles = new Vector3(6f, 14f, 10f);
            GameObject sleepFur = BuildHead(sleepHead, K.SleepFace, out GameObject sleepStripes);

            var streetView = cat.GetComponent<StreetCatView>();
            var view = root.gameObject.AddComponent<CatFriendView>();
            var vso = new SerializedObject(view);
            GameSceneBuilder.Prop(vso, "friend").objectReferenceValue = friend;
            GameSceneBuilder.Prop(vso, "street").objectReferenceValue = streetView;
            GameSceneBuilder.Prop(vso, "sitting").objectReferenceValue = sitting;
            GameSceneBuilder.Prop(vso, "head").objectReferenceValue = head;
            GameSceneBuilder.Prop(vso, "tail").objectReferenceValue = tail;
            GameSceneBuilder.Prop(vso, "curled").objectReferenceValue = curled;
            SetRenderers(GameSceneBuilder.Prop(vso, "furRenderers"), fur[0], fur[1], fur[2], body, sleepFur);
            SetRenderers(GameSceneBuilder.Prop(vso, "markRenderers"), mark[0], mark[1], tip, sleepStripes);
            vso.ApplyModifiedPropertiesWithoutUndo();
            // Play 전에는 안 보이게
            sitting.gameObject.SetActive(false);
            curled.gameObject.SetActive(false);

            var cso = new SerializedObject(streetView);
            GameSceneBuilder.Prop(cso, "friend").objectReferenceValue = friend;
            cso.ApplyModifiedPropertiesWithoutUndo();
            return friend;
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
