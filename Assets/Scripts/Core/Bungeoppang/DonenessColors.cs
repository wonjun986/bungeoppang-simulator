using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>굽기 색 기본값 (틀·꺼낸 붕어빵 공용). 0 = 날것, 1 = 최대 굽기(maxDoneness)</summary>
    public static class DonenessColors
    {
        public static Gradient CreateDefault()
        {
            // maxDoneness 1.5 기준: 0 연노랑, 0.85 황금, 1.2 갈색, 1.5 검정
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f),
                    new GradientColorKey(new Color(0.95f, 0.65f, 0.2f), 0.57f),
                    new GradientColorKey(new Color(0.45f, 0.25f, 0.1f), 0.8f),
                    new GradientColorKey(new Color(0.08f, 0.06f, 0.05f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        /// <summary>더 바삭한 곳(테두리·비늘 끝)의 색. 날것일 때는 반죽과 비슷하고 익을수록 갈색이 돎. doneness01 = 굽기 / 최대 굽기</summary>
        public static Color Crust(Color baked, float doneness01)
        {
            float k = Mathf.Clamp01(doneness01 / 0.45f);
            return new Color(baked.r * Mathf.Lerp(0.96f, 0.83f, k), baked.g * Mathf.Lerp(0.93f, 0.67f, k), baked.b * Mathf.Lerp(0.88f, 0.5f, k), baked.a);
        }
    }
}
