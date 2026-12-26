using UnityEditor;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>손님 후기 휴대폰 배치 (GameSceneBuilder가 집을 만든 뒤에 부름). 방 밥상 위에 현관 쪽을 보고 서 있음</summary>
    internal static class ReviewPhoneBuilder
    {
        private static readonly Vector3 Place = new Vector3(0.12f, 0.34f, -0.33f); // 밥상 기준

        public static ReviewPhone Build(HomeTrip home, ReviewBook book, InteractionController input)
        {
            Transform t = GameSceneBuilder.Empty("ReviewPhone", home.transform.Find("Room/Table"), Place);
            t.localEulerAngles = new Vector3(0f, 8f, 0f);
            Transform model = GameSceneBuilder.Empty("Model", t, Vector3.zero);
            L.Part("Stand", model, L.Save("PhoneStand", m =>
            {
                O.Prism(m, O.Rect(0.18f, 0.14f, 0.03f), 0f, 0.022f, 0.007f);
                m.Box(new Vector3(0f, 0.029f, -0.052f), new Vector3(0.13f, 0.016f, 0.014f)); // 앞턱
                m.Bar(new Vector3(0f, 0.018f, 0.05f), new Vector3(0f, 0.17f, 0.045f), 0.06f, 0.014f);
            }), L.Mat("Wood", L.Wood));
            Transform body = GameSceneBuilder.Empty("Body", model, new Vector3(0f, 0.018f, -0.03f));
            body.localEulerAngles = new Vector3(18f, 0f, 0f); // 뒤로 기댐
            L.Part("Case", body, L.Save("PhoneCase", m =>
            {
                var half = new LowPolyMesh();
                S.Panel(half, 0f, 0.13f, 0f, 0.152f, 0.262f, 0.009f, 0.022f, 0.004f);
                m.Append(half, Matrix4x4.identity);
                m.Append(half, Matrix4x4.Scale(new Vector3(1f, 1f, -1f))); // 뒷면
            }), L.Mat("PhoneCase", new Color(0.9f, 0.4f, 0.36f), 0.4f));
            GameObject screen = L.Part("Screen", body, L.Save("PhoneScreen", m => S.Panel(m, 0f, 0.13f, -0.0085f, 0.134f, 0.228f, 0.0035f, 0.012f, 0.001f)),
                L.Mat("PhoneScreen", new Color(1f, 0.72f, 0.35f), emissive: true, outline: 0f, emission: 0.6f));
            L.Part("Trim", body, L.Save("PhoneTrim", m =>
            {
                m.Box(new Vector3(0f, 0.2515f, -0.0095f), new Vector3(0.03f, 0.004f, 0.002f)); // 수화구
                m.Sphere(new Vector3(0.026f, 0.2515f, -0.0095f), new Vector3(0.003f, 0.003f, 0.0015f), 6, 4);
                m.Box(new Vector3(0.077f, 0.18f, 0f), new Vector3(0.004f, 0.034f, 0.007f)); // 옆 단추
                S.Panel(m, -0.04f, 0.222f, 0.009f, 0.05f, 0.05f, 0.005f, 0.012f, 0.002f, backward: true); // 뒤 카메라
            }), L.Mat("Dark", L.Dark, outline: 0f));
            L.Part("Lines", body, L.Save("PhoneLines", m =>
            {
                for (int i = 0; i < 3; i++) m.Box(new Vector3(0f, 0.145f - i * 0.036f, -0.013f), new Vector3(0.1f, 0.022f, 0.002f));
            }), L.Mat("RoomMattress", LowPolyHome.Mattress));
            L.Part("Stars", body, L.Save("PhoneStars", m =>
            {
                for (int i = 0; i < 5; i++) m.Sphere(new Vector3(-0.044f + i * 0.022f, 0.2f, -0.013f), new Vector3(0.009f, 0.009f, 0.002f), 6, 4);
            }), L.Mat("Dark", L.Dark, outline: 0f));

            var phone = home.gameObject.AddComponent<ReviewPhone>();
            var so = new SerializedObject(phone);
            GameSceneBuilder.Prop(so, "input").objectReferenceValue = input;
            GameSceneBuilder.Prop(so, "spot").objectReferenceValue =
                HomeBuilder.AddSpot(t, "휴대폰", "손님 후기 보기", new Vector3(0f, 0.15f, 0f), new Vector3(0.3f, 0.36f, 0.26f), new Vector3(0f, 0.42f, 0f));
            GameSceneBuilder.Prop(so, "book").objectReferenceValue = book;
            GameSceneBuilder.Prop(so, "home").objectReferenceValue = home;
            so.ApplyModifiedPropertiesWithoutUndo();

            var view = t.gameObject.AddComponent<ReviewPhoneView>();
            var vso = new SerializedObject(view);
            GameSceneBuilder.Prop(vso, "phone").objectReferenceValue = phone;
            GameSceneBuilder.Prop(vso, "model").objectReferenceValue = model;
            GameSceneBuilder.Prop(vso, "screen").objectReferenceValue = screen.GetComponent<Renderer>();
            vso.ApplyModifiedPropertiesWithoutUndo();
            return phone;
        }

        /// <summary>손님 후기: 하루 진행(Game)에 붙임</summary>
        public static ReviewBook AddBook(ReviewSettings settings, MoldSettings mold, DayManager day, CustomerSpawner spawner, Reputation reputation,
            StreetCat cat, Weather weather, StallWorkshop workshop)
        {
            var book = day.gameObject.AddComponent<ReviewBook>();
            var so = new SerializedObject(book);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "moldSettings").objectReferenceValue = mold;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "spawner").objectReferenceValue = spawner;
            GameSceneBuilder.Prop(so, "reputation").objectReferenceValue = reputation;
            GameSceneBuilder.Prop(so, "cat").objectReferenceValue = cat;
            GameSceneBuilder.Prop(so, "weather").objectReferenceValue = weather;
            GameSceneBuilder.Prop(so, "workshop").objectReferenceValue = workshop;
            so.ApplyModifiedPropertiesWithoutUndo();
            return book;
        }
    }
}
