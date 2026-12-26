using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using G = BungeoppangSim.Core.EditorTools.LowPolyLegs;
using K = BungeoppangSim.Core.EditorTools.LowPolyCoats;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>코트에 붙은 것 중 단골이 벗는 것과 신발 (RegularBuilder가 씀)</summary>
    internal struct CoatParts
    {
        public GameObject buttons, placket, pockets, collar;
        public GameObject[] boots, sneakers, snowBoots; // 왼쪽, 오른쪽
    }

    /// <summary>손님 프리팹에 외투 3가지(코트·패딩·떡볶이 코트)와 어울리는 신발을 입히고 CustomerView에 연결. 모양은 LowPolyCoats</summary>
    internal static class CoatBuilder
    {
        /// <summary>figure = 체형만큼 늘어나는 몸통, coat = 기분에 따라 색이 바뀌는 재질</summary>
        public static CoatParts AddCoats(SerializedObject view, Transform figure, Transform[] arms, Transform[] legs, Material coat, Material dark, GameObject scarf)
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
            // 신발은 외투마다 다름. 밑창·끈·털은 신발의 자식이라 같이 켜지고 꺼짐
            GameObject[] Shoes(string name, Mesh mesh, Material mat, Mesh trim, Material trimMat)
            {
                var pair = new GameObject[2];
                for (int i = 0; i < 2; i++)
                {
                    pair[i] = L.Part(name, legs[i], mesh, mat);
                    L.Part("Trim", pair[i].transform, trim, trimMat);
                }
                return pair;
            }
            parts.boots = Shoes("Boot", G.Boot, L.Mat("Boot", new Color(0.4f, 0.25f, 0.18f), 0.35f), G.BootSole, L.Mat("BootSole", new Color(0.19f, 0.14f, 0.13f)));
            parts.sneakers = Shoes("Sneaker", G.Sneaker, L.Mat("Sneaker", L.Beanie), G.SneakerTrim, L.Mat("SneakerTrim", new Color(0.97f, 0.96f, 0.94f), outline: 0.6f));
            parts.snowBoots = Shoes("SnowBoot", G.SnowBoot, L.Mat("SnowBoot", new Color(0.74f, 0.53f, 0.35f)), G.SnowBootFur, L.Mat("SnowBootFur", new Color(0.96f, 0.9f, 0.8f)));
            var sleeves = new GameObject[2];
            var puffed = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                sleeves[i] = Cloth("Sleeve", arms[i], K.CoatSleeve);
                puffed[i] = Cloth("PufferSleeve", arms[i], K.PufferSleeve);
            }
            foreach (GameObject go in new[] { parts.collar, puffer, zip, duffle, cords, toggles, puffed[0], puffed[1], parts.sneakers[0], parts.sneakers[1], parts.snowBoots[0], parts.snowBoots[1] }) go.SetActive(false);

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
            // 깃은 목도리를 두르면 안 보여서, 목도리를 안 한 학생만 켬
            Set(0, K.ShoulderX, body, parts.buttons, parts.placket, parts.pockets, scarf, sleeves[0], sleeves[1], parts.boots[0], parts.boots[1]);
            Set(1, K.PufferShoulderX, puffer, zip, puffed[0], puffed[1], parts.sneakers[0], parts.sneakers[1]);
            Set(2, K.ShoulderX, duffle, cords, toggles, sleeves[0], sleeves[1], parts.snowBoots[0], parts.snowBoots[1]);

            SerializedProperty renderers = GameSceneBuilder.Prop(view, "coatRenderers");
            renderers.arraySize = tinted.Count;
            for (int i = 0; i < tinted.Count; i++) renderers.GetArrayElementAtIndex(i).objectReferenceValue = tinted[i];
            return parts;
        }
    }
}
