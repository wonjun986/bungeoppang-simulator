using UnityEngine;
using F = BungeoppangSim.Core.EditorTools.LowPolyFace;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>손님과 조수가 같이 쓰는 몸: 관절 자리와 얼굴</summary>
    internal static class PersonBuilder
    {
        /// <summary>관절 높이 (손님 가운데 기준, 발 y -1)</summary>
        public const float Waist = -0.42f, Neck = 0.42f, Hip = -0.4f, HipX = 0.12f;

        /// <summary>관절: 몸통(허리)·머리(목)·눈. 메시는 손님 가운데 기준이라 Parts에서 되돌려 놓음</summary>
        public static void Joints(Transform body, out Transform torso, out Transform torsoParts, out Transform head, out Transform headParts, out Transform eyes)
        {
            torso = GameSceneBuilder.Empty("Torso", body, new Vector3(0f, Waist, 0f));
            torsoParts = GameSceneBuilder.Empty("Parts", torso, new Vector3(0f, -Waist, 0f));
            head = GameSceneBuilder.Empty("Head", torsoParts, new Vector3(0f, Neck, 0f));
            headParts = GameSceneBuilder.Empty("Parts", head, new Vector3(0f, -Neck, 0f));
            eyes = GameSceneBuilder.Empty("Eyes", headParts, new Vector3(0f, F.EyeLine, 0f));
        }

        /// <summary>어깨 관절 (i 0 = 왼쪽, 1 = 오른쪽)</summary>
        public static Transform Arm(Transform torsoParts, int i)
        {
            float side = i == 0 ? -1f : 1f;
            Transform arm = GameSceneBuilder.Empty(i == 0 ? "ArmL" : "ArmR", torsoParts, new Vector3(side * LowPolyCoats.ShoulderX, LowPolyCoats.ShoulderY, 0f));
            arm.localEulerAngles = new Vector3(0f, 0f, side * 10f);
            return arm;
        }

        /// <summary>엉덩이 관절</summary>
        public static Transform Leg(Transform body, int i) => GameSceneBuilder.Empty(i == 0 ? "LegL" : "LegR", body, new Vector3((i == 0 ? -1f : 1f) * HipX, Hip, 0f));

        /// <summary>얼굴. 눈썹은 웃는 입의 자식이라 찌푸릴 때 같이 꺼짐</summary>
        public static void Face(Transform head, Transform eyes, Material hair, bool openMouth, out GameObject smile, out GameObject brows)
        {
            Material dark = L.Mat("Dark", L.Dark, outline: 0f);
            L.Part("Face", head, F.Head, L.Mat("Skin", L.Skin));
            L.Part("Nose", head, F.Nose, L.Mat("Nose", new Color(1f, 0.74f, 0.62f), outline: 0f));
            L.Part("Cheeks", head, F.Cheeks, L.Mat("Cheek", L.Cheek, outline: 0f));
            var down = new Vector3(0f, -F.EyeLine, 0f);
            L.Part("Mesh", eyes, F.Eyes, dark, down);
            L.Part("Iris", eyes, F.EyeIris, L.Mat("EyeIris", new Color(0.5f, 0.3f, 0.2f), outline: 0f), down);
            L.Part("Shine", eyes, F.EyeShine, L.Mat("EyeShine", Color.white, emissive: true, outline: 0f, emission: 0.6f), down);
            smile = openMouth ? L.Part("Smile", head, F.OpenSmile, L.Mat("MouthInside", new Color(0.45f, 0.13f, 0.13f), outline: 0f)) : L.Part("Smile", head, F.Smile, dark);
            if (openMouth) L.Part("Tongue", smile.transform, F.Tongue, L.Mat("Tongue", new Color(0.95f, 0.5f, 0.48f), outline: 0f));
            brows = L.Part("Brows", smile.transform, F.Brows, hair);
        }
    }
}
