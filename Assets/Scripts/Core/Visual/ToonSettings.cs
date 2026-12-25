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
        public Color shadowColor = new Color(0.52f, 0.5f, 0.74f);
        [Tooltip("주변광(하늘색) 세기")]
        [Range(0f, 2f)] public float ambientStrength = 0.8f;
        [Tooltip("반질반질한 재질의 하이라이트 세기")]
        [Range(0f, 1f)] public float highlightStrength = 0.35f;
        [Tooltip("빛을 비스듬히 받는 면의 밝기 (1 = 2단 명암 그대로)")]
        [Range(0.5f, 1f)] public float midTone = 0.86f;

        [Header("구석 그림자 (렌더러의 SSAO를 읽음)")]
        [Tooltip("물건이 맞닿은 곳이 어두워지는 세기. 0이면 없음")]
        [Range(0f, 6f)] public float occlusionStrength = 2.2f;
        [Tooltip("가장 어두운 구석에 곱하는 색")]
        public Color occlusionColor = new Color(0.28f, 0.2f, 0.36f);

        [Header("테두리 빛")]
        [Tooltip("옆으로 선 면의 가장자리에 더하는 빛 (알파 = 세기, 0이면 없음)")]
        public Color rimColor = new Color(0.7f, 0.8f, 1f, 0.5f);

        [Header("외곽선")]
        [Tooltip("외곽선 두께 (세로 1080 화면의 픽셀. 창 크기에 맞춰 늘고 줆). 0이면 외곽선 없음")]
        [Range(0f, 6f)] public float outlineWidth = 2f;
        public Color outlineColor = new Color(0.17f, 0.1f, 0.12f);
    }
}
