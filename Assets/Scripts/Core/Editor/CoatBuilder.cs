using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using K = BungeoppangSim.Core.EditorTools.LowPolyCoats;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>코트에 붙은 것 중 단골이 벗는 것 (RegularBuilder가 씀)</summary>
    internal struct CoatParts
    {
        public GameObject buttons, placket, pockets, collar;
    }

    /// <summary>손님 프리팹에 외투 3가지(코트·패딩·떡볶이 코트)를 입히고 CustomerView에 연결. 모양은 LowPolyCoats</summary>
    internal static class CoatBuilder
    {
        /// <summary>figure = 체형만큼 늘어나는 몸통, coat = 기분에 따라 색이 바뀌는 재질</summary>
        public static CoatParts AddCoats(SerializedObject view, Transform figure, Transform[] arms, Material coat, Material dark, GameObject scarf)
        {
            var tinted = new List<Renderer>(); // 외투 색으로 칠할 것
            GameObject Cloth(string name, Transform parent, Mesh mesh)
            {
                GameObject go = L.Part(name, parent, mesh, coat);
                tinted.Add(go.GetComponent<Renderer>());
                return go;
            }

            GameObject body = Cloth("Coat", figure, K.CoatBody);
            GameSceneBuilder.Prop(view, "bodyRenderer").objectReferenceValue = tinted[0];
            tinted.Clear();
            var parts = new CoatParts
            {
                buttons = L.Part("Buttons", figure, K.CoatButtons, dark),
                placket = Cloth("Placket", figure, K.CoatPlacket),
                pockets = Cloth("Pockets", figure, K.CoatPockets),
                collar = Cloth("Collar", figure, K.CoatCollar)
            };
            GameObject puffer = Cloth("Puffer", figure, K.PufferBody);
            GameObject zip = L.Part("Zip", figure, K.PufferZip, dark);
            GameObject duffle = Cloth("Duffle", figure, K.DuffleBody);
            GameObject cords = L.Part("Cords", figure, K.DuffleCords, L.Mat("CoatCord", new Color(0.3f, 0.2f, 0.15f), outline: 0f));
            GameObject toggles = L.Part("Toggles", figure, K.DuffleToggles, L.Mat("CoatToggle", new Color(0.94f, 0.84f, 0.64f), outline: 0.6f));
            var sleeves = new GameObject[2];
            var puffed = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                sleeves[i] = Cloth("Sleeve", arms[i], K.CoatSleeve);
                puffed[i] = Cloth("PufferSleeve", arms[i], K.PufferSleeve);
            }
            foreach (GameObject go in new[] { puffer, zip, duffle, cords, toggles, puffed[0], puffed[1] }) go.SetActive(false);

            GameSceneBuilder.Prop(view, "figure").objectReferenceValue = figure;
            GameSceneBuilder.Prop(view, "armL").objectReferenceValue = arms[0];
            GameSceneBuilder.Prop(view, "armR").objectReferenceValue = arms[1];
            SerializedProperty coats = GameSceneBuilder.Prop(view, "coats");
            coats.arraySize = 3;
            void Set(int i, float shoulderX, params GameObject[] list)
            {
                SerializedProperty p = coats.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("shoulderX").floatValue = shoulderX;
                RegularBuilder.SetObjects(p.FindPropertyRelative("parts"), list);
            }
            Set(0, K.ShoulderX, body, parts.buttons, parts.placket, parts.pockets, parts.collar, scarf, sleeves[0], sleeves[1]);
            Set(1, K.PufferShoulderX, puffer, zip, puffed[0], puffed[1]);
            Set(2, K.ShoulderX, duffle, cords, toggles, sleeves[0], sleeves[1]);

            SerializedProperty renderers = GameSceneBuilder.Prop(view, "coatRenderers");
            renderers.arraySize = tinted.Count;
            for (int i = 0; i < tinted.Count; i++) renderers.GetArrayElementAtIndex(i).objectReferenceValue = tinted[i];
            return parts;
        }
    }
}
