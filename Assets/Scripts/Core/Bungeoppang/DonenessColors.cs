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
    }
}
