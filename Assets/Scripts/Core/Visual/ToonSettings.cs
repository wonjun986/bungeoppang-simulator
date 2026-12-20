using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 툰 셰이더(BungeoppangSim/Toon) 공통 수치. 에셋은 Assets/Data에 생성 (Create > Bungeoppang > Toon Settings).
    /// 씬의 ToonLook 컴포넌트가 전역 셰이더 값으로 넣어줌: Play 중에도 바꾸면 바로 보임.
    /// 재질마다 다른 값(색, 하이라이트, 외곽선 배율)은 재질 쪽에 있음.
    /// </summary>
    [CreateAssetMenu(fileName = "ToonSettings", menuName = "Bungeoppang/Toon Settings")]
    public class ToonSettings : ScriptableObject
    {
        [Header("명암 (2단)")]
        [Tooltip("빛을 받는 정도(-1~1)가 이 값보다 크면 밝은 면, 작으면 그림자 면")]
        [Range(-1f, 1f)] public float shadeThreshold = 0.05f;
        [Tooltip("밝은 면과 그림자 면 경계의 흐림 정도 (0에 가까울수록 딱 떨어짐)")]
        [Range(0.001f, 0.5f)] public float shadeSoftness = 0.02f;
        [Tooltip("그림자 면에 곱하는 색 (조명 색 기준)")]
        public Color shadowColor = new Color(0.55f, 0.5f, 0.68f);
        [Tooltip("주변광(하늘색) 세기")]
        [Range(0f, 2f)] public float ambientStrength = 0.6f;
        [Tooltip("반질반질한 재질의 하이라이트 세기")]
        [Range(0f, 1f)] public float highlightStrength = 0.35f;

        [Header("외곽선")]
        [Tooltip("외곽선 두께 (화면 픽셀). 0이면 외곽선 없음")]
        [Range(0f, 6f)] public float outlineWidth = 2f;
        public Color outlineColor = new Color(0.13f, 0.08f, 0.07f);
    }
}
