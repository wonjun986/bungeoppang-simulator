using UnityEditor;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 붕어빵 도감 배치 (GameSceneBuilder가 집을 만든 뒤에 부름): 기록은 하루 진행(Game)에, 판은 이불 위 벽에.
    /// 칸은 BreadBookSettings.entries 순서로 3칸씩. 만든 붕어빵과 물음표를 칸마다 둘 다 만들어 두고 BreadBoardView가 바꿔 보여줌
    /// </summary>
    internal static class BreadBoardBuilder
    {
        private const int Columns = 3;
        private const float PlateWidth = 0.48f, PlateHeight = 0.32f, Gap = 0.05f, Margin = 0.09f;
        private static readonly Vector3 Place = new Vector3(2.97f, 1.55f, 0.95f); // 방 기준, 오른쪽 벽

        public static BreadBoard Build(BreadBookSettings settings, MoldSettings mold, DayManager day, HomeTrip home, InteractionController input)
        {
            var book = day.gameObject.AddComponent<BreadBook>();
            var bso = new SerializedObject(book);
            GameSceneBuilder.Prop(bso, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(bso, "moldSettings").objectReferenceValue = mold;
            bso.ApplyModifiedPropertiesWithoutUndo();

            int count = settings.entries.Length, rows = Mathf.Max(1, (count + Columns - 1) / Columns);
            var size = new Vector2(Columns * PlateWidth + (Columns - 1) * Gap + Margin * 2f, rows * PlateHeight + (rows - 1) * Gap + Margin * 2f);
            Transform t = GameSceneBuilder.Empty("BreadBoard", home.transform.Find("Room"), Place);
            t.localEulerAngles = new Vector3(0f, 90f, 0f); // -Z가 방 안쪽
            L.Part("Frame", t, L.Cube, L.Mat("Wood", L.Wood), scale: new Vector3(size.x + 0.08f, size.y + 0.08f, 0.05f));
            L.Part("Cork", t, L.Cube, L.Mat("BookCork", new Color(0.86f, 0.7f, 0.5f), outline: 0f), new Vector3(0f, 0f, -0.026f), scale: new Vector3(size.x, size.y, 0.01f));

            var view = t.gameObject.AddComponent<BreadBoardView>();
            var vso = new SerializedObject(view);
            GameSceneBuilder.Prop(vso, "book").objectReferenceValue = book;
            GameSceneBuilder.Prop(vso, "home").objectReferenceValue = home;
            SerializedProperty slots = GameSceneBuilder.Prop(vso, "slots");
            slots.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                var at = new Vector3((i % Columns - (Columns - 1) * 0.5f) * (PlateWidth + Gap), ((rows - 1) * 0.5f - i / Columns) * (PlateHeight + Gap), -0.036f);
                Transform slot = GameSceneBuilder.Empty($"Slot_{settings.entries[i].kind}", t, at);
                Transform found = BuildFound(slot, settings.entries[i]);
                GameObject blank = BuildBlank(slot);
                SerializedProperty p = slots.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("kind").intValue = (int)settings.entries[i].kind;
                p.FindPropertyRelative("found").objectReferenceValue = found;
                p.FindPropertyRelative("blank").objectReferenceValue = blank;
                found.gameObject.SetActive(false);
            }
            vso.ApplyModifiedPropertiesWithoutUndo();

            var board = home.gameObject.AddComponent<BreadBoard>();
            var so = new SerializedObject(board);
            GameSceneBuilder.Prop(so, "input").objectReferenceValue = input;
            GameSceneBuilder.Prop(so, "spot").objectReferenceValue = HomeBuilder.AddSpot(t, "붕어빵 도감", "붕어빵 도감 보기",
                Vector3.zero, new Vector3(size.x + 0.08f, size.y + 0.08f, 0.14f), new Vector3(0f, -size.y * 0.5f - 0.13f, -0.05f));
            GameSceneBuilder.Prop(so, "book").objectReferenceValue = book;
            GameSceneBuilder.Prop(so, "home").objectReferenceValue = home;
            so.ApplyModifiedPropertiesWithoutUndo();
            return board;
        }

        // 만든 칸: 색 판 + 붕어빵 모형
        private static Transform BuildFound(Transform slot, BreadEntry e)
        {
            Transform t = GameSceneBuilder.Empty("Found", slot, Vector3.zero);
            L.Part("Plate", t, L.Cube, L.Mat($"BookPlate{e.kind}", e.plate, outline: 0.6f), scale: new Vector3(PlateWidth, PlateHeight, 0.012f));
            if (e.kind == BreadKind.Winged) // 가장자리에 붙은 얇은 반죽
                L.Part("Wing", t, L.Save("BookWing", m =>
                {
                    m.Cylinder(Vector3.zero, 0.12f, 0.012f, 12);
                    foreach (Vector2 p in new[] { new Vector2(-0.1f, 0.03f), new Vector2(-0.06f, -0.05f), new Vector2(0.07f, 0.05f), new Vector2(0.1f, -0.04f), new Vector2(0.15f, 0.02f), new Vector2(0f, 0.06f) })
                        m.Cylinder(new Vector3(p.x, 0f, p.y), 0.075f, 0.011f, 9);
                }), L.Mat("BookWing", new Color(1f, 0.86f, 0.55f), outline: 0.6f), new Vector3(0f, 0f, -0.012f), new Vector3(-90f, 0f, 0f));

            bool golden = e.kind == BreadKind.Golden;
            Material body = L.Mat($"BookBread{e.kind}", e.body, golden ? 0.6f : 0.2f, emissive: golden, emission: 0.15f);
            Material crust = L.Mat($"BookCrust{e.kind}", DonenessColors.Crust(e.body, 1f), golden ? 0.6f : 0.2f, emissive: golden, outline: 0f, emission: 0.15f);
            var scale = new Vector3(0.36f, 0.2f, 0.36f);
            L.Part("Fish", t, L.Fish, body, new Vector3(0f, 0f, -0.016f), EquipmentModels.FacingFish, scale);
            L.Part("Crust", t, L.FishCrust, crust, new Vector3(0f, 0f, -0.016f), EquipmentModels.FacingFish, scale);
            L.Part("Eyes", t, L.FishEyes, L.Mat("Dark", L.Dark, outline: 0f), new Vector3(0f, 0f, -0.016f), EquipmentModels.FacingFish, scale);
            return t;
        }

        // 아직인 칸: 빛바랜 종이 + 물음표
        private static GameObject BuildBlank(Transform slot)
        {
            Transform t = GameSceneBuilder.Empty("Blank", slot, Vector3.zero);
            L.Part("Paper", t, L.Cube, L.Mat("BookBlank", new Color(0.74f, 0.6f, 0.44f), outline: 0f), new Vector3(0f, 0f, 0.002f), scale: new Vector3(PlateWidth, PlateHeight, 0.008f));
            L.Part("Question", t, L.Save("BookQuestion", m =>
            {
                const float r = 0.045f, w = 0.024f;
                const int steps = 7;
                var center = new Vector3(0f, 0.04f, 0f);
                Vector3 last = Vector3.zero;
                for (int i = 0; i <= steps; i++) // 왼쪽에서 위로 돌아 아래 가운데로
                {
                    float a = Mathf.Lerp(180f, -70f, i / (float)steps) * Mathf.Deg2Rad;
                    Vector3 p = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
                    if (i > 0) m.Bar(last, p, w, 0.008f);
                    last = p;
                }
                m.Bar(last, new Vector3(0f, -0.035f, 0f), w, 0.008f);
                m.Box(new Vector3(0f, -0.078f, 0f), new Vector3(0.028f, 0.028f, 0.008f));
            }), L.Mat("BookQuestion", new Color(0.52f, 0.38f, 0.25f), outline: 0f), new Vector3(0f, 0f, -0.006f));
            return t.gameObject;
        }
    }
}
