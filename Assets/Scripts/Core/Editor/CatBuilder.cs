using System.Collections.Generic;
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
            // 털 색과 무늬 색: 치즈, 고등어(회색), 턱시도(검정, 무늬는 비칠 만큼만), 갈색 줄무늬
            SetCoats(GameSceneBuilder.Prop(vso, "coats"),
                (new Color(0.95f, 0.66f, 0.32f), new Color(0.78f, 0.44f, 0.16f)),
                (new Color(0.62f, 0.62f, 0.64f), new Color(0.32f, 0.32f, 0.36f)),
                (new Color(0.2f, 0.2f, 0.23f), new Color(0.13f, 0.13f, 0.16f)),
                (new Color(0.55f, 0.4f, 0.3f), new Color(0.27f, 0.18f, 0.13f)));
            vso.ApplyModifiedPropertiesWithoutUndo();
            return cat;
        }

        // 앉은 모델: 가판대에 오는 고양이와 집에 있는 고양이가 같이 씀
        private static Transform BuildSitting(Transform root, out Transform head, out Transform tail, out GameObject collar, out GameObject[] furParts, out GameObject[] markParts)
        {
            Transform model = GameSceneBuilder.Empty("Model", root, Vector3.zero);
            model.localScale = Vector3.one * ModelScale;
            GameObject body = L.Part("Body", model, K.Body, Fur);
            GameObject marks = L.Part("Marks", model, K.BodyStripes, Mark);
            L.Part("BodyWhite", model, K.BodyWhite, White);

            head = GameSceneBuilder.Empty("Head", model, new Vector3(0f, 0.4f, -0.05f));
            GameObject headFur = BuildHead(head, false, out GameObject stripes);
            tail = GameSceneBuilder.Empty("Tail", model, new Vector3(0.04f, 0.06f, 0.16f));
            GameObject tailFur = L.Part("Fur", tail, K.Tail, Fur);
            GameObject tailTip = L.Part("Tip", tail, K.TailTip, Mark);

            Transform c = GameSceneBuilder.Empty("Collar", model, Vector3.zero);
            L.Part("Band", c, K.Collar, Collar);
            BuildBell(c, new Vector3(0f, 0.336f, -0.158f));
            collar = c.gameObject;
            furParts = new[] { body, headFur, tailFur };
            markParts = new[] { stripes, tailTip, marks };
            return model;
        }

        private static Material Fur => L.Mat("CatFur", Color.white);
        private static Material Mark => L.Mat("CatMark", Color.gray, outline: 0.6f);
        private static Material White => L.Mat("CatWhite", K.White);
        private static Material Collar => L.Mat("CatCollar", K.CollarRed);

        private static void BuildBell(Transform collar, Vector3 at)
        {
            L.Part("Bell", collar, K.Bell, L.Mat("Coin", L.Coin, 0.55f), at);
            L.Part("BellSlit", collar, K.BellSlit, L.Mat("Dark", L.Dark, outline: 0f), at);
        }

        private static GameObject BuildHead(Transform head, bool asleep, out GameObject stripes)
        {
            GameObject fur = L.Part("Fur", head, K.Head, Fur);
            L.Part("White", head, K.HeadWhite, White);
            L.Part("Pink", head, K.PinkParts, L.Mat("CatPink", K.Pink, outline: 0f));
            L.Part("Dark", head, asleep ? K.SleepFace : K.DarkParts, L.Mat("Dark", L.Dark, outline: 0f));
            if (!asleep)
            {
                L.Part("Eyes", head, K.EyeColor, L.Mat("CatEye", K.Eye, emissive: true, emission: 0.3f));
                L.Part("EyeShine", head, K.EyeShine, L.Mat("CatEyeShine", Color.white, emissive: true, emission: 0.6f));
            }
            stripes = L.Part("Stripes", head, K.Stripes, Mark);
            return fur;
        }

        // 웅크리고 자는 모델
        private static Transform BuildCurled(Transform root, List<GameObject> fur, List<GameObject> mark)
        {
            Transform curled = GameSceneBuilder.Empty("Curled", root, Vector3.zero);
            curled.localScale = Vector3.one * ModelScale;
            curled.localEulerAngles = new Vector3(0f, 18f, 0f);
            fur.Add(L.Part("Body", curled, K.CurledBody, Fur));
            mark.Add(L.Part("TailTip", curled, K.CurledMarks, Mark));
            L.Part("Paws", curled, K.CurledPaws, White);
            L.Part("Collar", curled, K.CurledCollar, Collar);
            Transform head = GameSceneBuilder.Empty("Head", curled, new Vector3(-0.17f, 0.05f, -0.115f));
            head.localEulerAngles = new Vector3(6f, 14f, 10f);
            fur.Add(BuildHead(head, true, out GameObject stripes));
            mark.Add(stripes);
            return curled;
        }

        // 걷는 모델: 다리 넷은 엉덩이·어깨에서 앞뒤로 흔들게 따로
        private static Transform BuildWalking(Transform root, List<GameObject> fur, List<GameObject> mark, out Transform head, out Transform tail, out Transform[] legs)
        {
            Transform model = GameSceneBuilder.Empty("Walking", root, Vector3.zero);
            model.localScale = Vector3.one * ModelScale;
            fur.Add(L.Part("Body", model, K.WalkBody, Fur));
            mark.Add(L.Part("Marks", model, K.WalkStripes, Mark));
            L.Part("BodyWhite", model, K.WalkWhite, White);
            legs = new Transform[4];
            for (int i = 0; i < legs.Length; i++) // 앞 왼쪽·오른쪽, 뒤 왼쪽·오른쪽
            {
                bool hind = i >= 2;
                legs[i] = GameSceneBuilder.Empty($"Leg{i}", model, new Vector3(i % 2 == 0 ? -0.062f : 0.062f, K.HipHeight, hind ? 0.125f : -0.13f));
                fur.Add(L.Part("Fur", legs[i], K.Leg(hind), Fur));
                L.Part("White", legs[i], K.LegWhite(hind), White);
            }
            head = GameSceneBuilder.Empty("Head", model, new Vector3(0f, 0.325f, -0.215f));
            fur.Add(BuildHead(head, false, out GameObject stripes));
            mark.Add(stripes);
            tail = GameSceneBuilder.Empty("Tail", model, new Vector3(0f, 0.27f, 0.17f));
            fur.Add(L.Part("Fur", tail, K.TailUp, Fur));
            mark.Add(L.Part("Tip", tail, K.TailUpTip, Mark));

            Transform c = GameSceneBuilder.Empty("Collar", model, new Vector3(0f, -0.08f, -0.155f));
            L.Part("Band", c, K.Collar, Collar);
            BuildBell(c, new Vector3(0f, 0.336f, -0.158f));
            return model;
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

            Transform sitting = BuildSitting(root, out Transform head, out Transform tail, out _, out GameObject[] sitFur, out GameObject[] sitMark);
            var fur = new List<GameObject>(sitFur);
            var mark = new List<GameObject>(sitMark);
            Transform walking = BuildWalking(root, fur, mark, out Transform walkHead, out Transform walkTail, out Transform[] legs);
            Transform curled = BuildCurled(root, fur, mark);

            var streetView = cat.GetComponent<StreetCatView>();
            var view = root.gameObject.AddComponent<CatFriendView>();
            var vso = new SerializedObject(view);
            GameSceneBuilder.Prop(vso, "friend").objectReferenceValue = friend;
            GameSceneBuilder.Prop(vso, "street").objectReferenceValue = streetView;
            GameSceneBuilder.Prop(vso, "sitting").objectReferenceValue = sitting;
            GameSceneBuilder.Prop(vso, "head").objectReferenceValue = head;
            GameSceneBuilder.Prop(vso, "tail").objectReferenceValue = tail;
            GameSceneBuilder.Prop(vso, "walking").objectReferenceValue = walking;
            GameSceneBuilder.Prop(vso, "walkHead").objectReferenceValue = walkHead;
            GameSceneBuilder.Prop(vso, "walkTail").objectReferenceValue = walkTail;
            GameSceneBuilder.SetArray(GameSceneBuilder.Prop(vso, "legs"), legs);
            GameSceneBuilder.Prop(vso, "curled").objectReferenceValue = curled;
            SetRenderers(GameSceneBuilder.Prop(vso, "furRenderers"), fur);
            SetRenderers(GameSceneBuilder.Prop(vso, "markRenderers"), mark);
            vso.ApplyModifiedPropertiesWithoutUndo();
            // Play 전에는 안 보이게
            sitting.gameObject.SetActive(false);
            walking.gameObject.SetActive(false);
            curled.gameObject.SetActive(false);

            var cso = new SerializedObject(streetView);
            GameSceneBuilder.Prop(cso, "friend").objectReferenceValue = friend;
            cso.ApplyModifiedPropertiesWithoutUndo();
            return friend;
        }

        private static void SetRenderers(SerializedProperty p, IList<GameObject> parts)
        {
            p.arraySize = parts.Count;
            for (int i = 0; i < parts.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = parts[i].GetComponent<Renderer>();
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
