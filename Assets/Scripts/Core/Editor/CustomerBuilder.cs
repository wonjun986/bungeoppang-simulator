using UnityEditor;
using UnityEngine;
using H = BungeoppangSim.Core.EditorTools.LowPolyOutfits;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>손님 프리팹 (GameSceneBuilder가 "게임 씬에 적용" 때 부름). 옷차림·외투·단골 모습을 모두 넣어 두고 CustomerView가 손님마다 골라 켬</summary>
    internal static class CustomerBuilder
    {
        private const string PrefabPath = "Assets/Prefabs/Customer.prefab";

        /// <summary>프리팹을 만들어 저장. 외투 색 = 기분. 주문 말풍선·인내심은 GameUI가 화면에 그림 (T19)</summary>
        public static Customer BuildPrefab(CustomerSettings settings, MoldSettings moldSettings)
        {
            var root = new GameObject("Customer");
            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 2f;
            var customer = root.AddComponent<Customer>();
            var view = root.AddComponent<CustomerView>();

            // 발 y -1 ~ 모자 꼭대기 약 0.93 (Collider 캡슐 안). 관절(CustomerMotion이 돌림): 몸통(허리)·머리(목)·팔(어깨)·다리(엉덩이)
            Transform model = GameSceneBuilder.Empty("Model", root.transform, Vector3.zero);
            PersonBuilder.Joints(model, out Transform torso, out Transform torsoParts, out Transform head, out Transform headParts, out Transform eyes);

            Material coat = L.Mat("Coat", L.Coat), knit = L.Mat("Beanie", L.Beanie), dark = L.Mat("Dark", L.Dark, outline: 0f);
            Transform figure = GameSceneBuilder.Empty("Figure", torsoParts, Vector3.zero); // 체형만큼 늘임 (머리·팔은 밖)
            GameObject scarf = L.Part("Scarf", figure, H.Scarf, L.Mat("Scarf", L.Scarf));
            L.Part("Stripes", scarf.transform, H.ScarfStripes, L.Mat("ScarfStripe", new Color(0.99f, 0.95f, 0.88f), outline: 0f));
            var arms = new Transform[2];
            var legs = new Transform[2];
            var mittens = new GameObject[2];
            var pants = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                arms[i] = PersonBuilder.Arm(torsoParts, i);
                mittens[i] = L.Part("Mitten", arms[i], LowPolyCoats.Mitten(i == 0 ? -1f : 1f), knit);
                legs[i] = PersonBuilder.Leg(model, i);
                pants[i] = L.Part("Pants", legs[i], LowPolyLegs.Pants, L.Mat("Pants", L.Pants));
            }
            // 받은 붕어빵: 손끝에 머리를 위로 해서 듦
            GameObject bread = L.Part("HeldBread", arms[1], L.Fish, L.Mat("Bungeoppang", L.Baked, 0.2f),
                new Vector3(0f, -0.71f, -0.17f), new Vector3(0f, 0f, 90f), Vector3.one * 0.36f);
            bread.SetActive(false);

            // 옷차림: 비니 + 짧은 머리 / 비니 + 긴 머리 / 귀마개 + 긴 머리 / 귀마개 + 짧은 머리 / 군밤 모자
            Material hairMat = L.Mat("Hair", new Color(0.24f, 0.17f, 0.14f));
            PersonBuilder.Face(headParts, eyes, hairMat, false, out GameObject smile, out GameObject brows);
            GameObject beanie = L.Part("Beanie", headParts, H.Beanie, knit);
            L.Part("Trim", beanie.transform, H.BeanieTrim, L.Mat("BeanieTrim", new Color(0.97f, 0.93f, 0.85f)));
            GameObject shortHair = L.Part("ShortHair", headParts, LowPolyHair.ShortHair, hairMat);
            GameObject longHair = L.Part("LongHair", headParts, LowPolyHair.LongHair, hairMat);
            GameObject bangs = L.Part("Bangs", headParts, LowPolyHair.Bangs, hairMat);
            GameObject nape = L.Part("NapeHair", headParts, LowPolyHair.NapeHair, hairMat);
            GameObject muffs = L.Part("EarMuffs", headParts, H.EarMuffs, knit);
            GameObject trapper = L.Part("TrapperHat", headParts, H.TrapperHat, L.Mat("TrapperHat", new Color(0.42f, 0.3f, 0.22f)));
            GameObject trapperFur = L.Part("TrapperFur", headParts, H.TrapperFur, L.Mat("TrapperFur", new Color(0.9f, 0.82f, 0.68f)));
            // 진상 손님만: 뾰로통한 입 + 화남 표시 (CustomerView가 켬)
            GameObject frown = L.Part("Frown", headParts, LowPolyFace.Frown, dark);
            GameObject anger = L.Part("AngerMark", headParts, LowPolyFace.AngerMark,
                L.Mat("Anger", new Color(0.92f, 0.13f, 0.12f), emissive: true, outline: 0f, emission: 0.5f));
            frown.SetActive(false);
            anger.SetActive(false);

            var so = new SerializedObject(customer);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "moldSettings").objectReferenceValue = moldSettings;
            GameSceneBuilder.Prop(so, "body").objectReferenceValue = model;
            GameSceneBuilder.Prop(so, "dropArea").objectReferenceValue = col;
            so.ApplyModifiedPropertiesWithoutUndo();

            var motionSo = new SerializedObject(root.AddComponent<CustomerMotion>());
            GameSceneBuilder.Prop(motionSo, "customer").objectReferenceValue = customer;
            GameSceneBuilder.Prop(motionSo, "model").objectReferenceValue = model;
            GameSceneBuilder.Prop(motionSo, "torso").objectReferenceValue = torso;
            GameSceneBuilder.Prop(motionSo, "head").objectReferenceValue = head;
            GameSceneBuilder.Prop(motionSo, "eyes").objectReferenceValue = eyes;
            GameSceneBuilder.Prop(motionSo, "armL").objectReferenceValue = arms[0];
            GameSceneBuilder.Prop(motionSo, "armR").objectReferenceValue = arms[1];
            GameSceneBuilder.Prop(motionSo, "legL").objectReferenceValue = legs[0];
            GameSceneBuilder.Prop(motionSo, "legR").objectReferenceValue = legs[1];
            GameSceneBuilder.Prop(motionSo, "heldBread").objectReferenceValue = bread.GetComponent<Renderer>();
            motionSo.ApplyModifiedPropertiesWithoutUndo();

            var viewSo = new SerializedObject(view);
            GameSceneBuilder.Prop(viewSo, "customer").objectReferenceValue = customer;
            CoatParts coatParts = CoatBuilder.AddCoats(viewSo, figure, arms, legs, coat, dark, scarf);
            GameSceneBuilder.Prop(viewSo, "smile").objectReferenceValue = smile;
            GameSceneBuilder.Prop(viewSo, "frown").objectReferenceValue = frown;
            GameSceneBuilder.Prop(viewSo, "angerMark").objectReferenceValue = anger.transform;
            // 손님마다 모자·장갑·운동화 / 목도리 / 머리·눈썹 / 바지 색을 무작위로
            SetTints(GameSceneBuilder.Prop(viewSo, "randomTints"), new[]
            {
                (new[] { beanie, muffs, mittens[0], mittens[1], coatParts.sneakers[0], coatParts.sneakers[1] }, new[] { L.Beanie, new Color(0.3f, 0.6f, 0.4f), new Color(0.35f, 0.45f, 0.8f), new Color(0.6f, 0.35f, 0.7f), new Color(0.93f, 0.91f, 0.86f) }),
                (new[] { scarf }, new[] { L.Scarf, new Color(0.95f, 0.95f, 0.92f), new Color(0.95f, 0.55f, 0.65f), new Color(0.5f, 0.8f, 0.85f) }),
                (new[] { shortHair, longHair, bangs, nape, brows }, new[] { new Color(0.24f, 0.17f, 0.14f), new Color(0.13f, 0.11f, 0.12f), new Color(0.5f, 0.31f, 0.18f), new Color(0.72f, 0.7f, 0.68f) }),
                (pants, new[] { L.Pants, new Color(0.38f, 0.28f, 0.22f), new Color(0.35f, 0.36f, 0.38f) }),
            });
            GameObject[][] outfits =
            {
                new[] { beanie, shortHair }, new[] { beanie, longHair }, new[] { muffs, longHair, bangs }, new[] { muffs, shortHair, bangs }, new[] { trapper, trapperFur, nape }
            };
            SerializedProperty outfitProp = GameSceneBuilder.Prop(viewSo, "outfits");
            outfitProp.arraySize = outfits.Length;
            for (int i = 0; i < outfits.Length; i++)
            {
                SerializedProperty parts = outfitProp.GetArrayElementAtIndex(i).FindPropertyRelative("parts");
                parts.arraySize = outfits[i].Length;
                for (int k = 0; k < outfits[i].Length; k++) parts.GetArrayElementAtIndex(k).objectReferenceValue = outfits[i][k];
            }
            // 외투: 하늘, 겨자, 청록, 낙타, 연보라, 남색, 크림 (기쁨 = 초록, 화남 = 빨강과 안 겹치게)
            Color[] coatTints =
            {
                new Color(0.6f, 0.78f, 1f), new Color(0.95f, 0.76f, 0.34f), new Color(0.32f, 0.66f, 0.7f), new Color(0.8f, 0.6f, 0.42f),
                new Color(0.78f, 0.64f, 0.92f), new Color(0.36f, 0.44f, 0.75f), new Color(0.96f, 0.92f, 0.84f)
            };
            SerializedProperty coatProp = GameSceneBuilder.Prop(viewSo, "coatColors");
            coatProp.arraySize = coatTints.Length;
            for (int i = 0; i < coatTints.Length; i++) coatProp.GetArrayElementAtIndex(i).colorValue = coatTints[i];
            RegularBuilder.AddLooks(viewSo, figure, headParts, legs, shortHair, bangs, scarf, coatParts);
            viewSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Customer>();
        }

        private static void SetTints(SerializedProperty prop, (GameObject[] parts, Color[] colors)[] groups)
        {
            prop.arraySize = groups.Length;
            for (int i = 0; i < groups.Length; i++)
            {
                SerializedProperty g = prop.GetArrayElementAtIndex(i);
                SerializedProperty rs = g.FindPropertyRelative("renderers");
                rs.arraySize = groups[i].parts.Length;
                for (int k = 0; k < groups[i].parts.Length; k++)
                    rs.GetArrayElementAtIndex(k).objectReferenceValue = groups[i].parts[k].GetComponent<Renderer>();
                SerializedProperty cs = g.FindPropertyRelative("colors");
                cs.arraySize = groups[i].colors.Length;
                for (int k = 0; k < groups[i].colors.Length; k++)
                    cs.GetArrayElementAtIndex(k).colorValue = groups[i].colors[k];
            }
        }
    }
}
