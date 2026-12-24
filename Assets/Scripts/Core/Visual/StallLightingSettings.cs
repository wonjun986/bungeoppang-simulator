using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 포장마차 밤 조명 수치. 에셋은 Assets/Data/StallLightingSettings (Create > Bungeoppang > Stall Lighting Settings).
    /// 씬의 StallLighting 컴포넌트가 달빛(메인 라이트)·환경광·안개·하늘색·전구·가로등 빛에 넣어줌. Play 중에 바꿔도 바로 보임.
    /// </summary>
    [CreateAssetMenu(fileName = "StallLightingSettings", menuName = "Bungeoppang/Stall Lighting Settings")]
    public class StallLightingSettings : ScriptableObject
    {
        [Header("달빛 (메인 라이트)")]
        public Color moonColor = new Color(0.62f, 0.68f, 0.95f);
        [Range(0f, 2f)] public float moonIntensity = 0.45f;
        [Tooltip("달빛 방향 (x = 내려다보는 각도, y = 좌우)")]
        public Vector2 moonAngles = new Vector2(55f, -35f);

        [Header("환경광 · 하늘")]
        [Tooltip("위(하늘) 쪽 환경광")]
        public Color ambientSky = new Color(0.22f, 0.25f, 0.42f);
        [Tooltip("옆(지평선) 쪽 환경광")]
        public Color ambientEquator = new Color(0.17f, 0.16f, 0.24f);
        [Tooltip("아래(땅) 쪽 환경광")]
        public Color ambientGround = new Color(0.08f, 0.07f, 0.08f);
        [Tooltip("카메라 배경(밤하늘) 색")]
        public Color skyColor = new Color(0.07f, 0.09f, 0.19f);

        [Header("안개 (먼 건물이 밤하늘에 묻히게)")]
        public bool fog = true;
        public Color fogColor = new Color(0.08f, 0.1f, 0.2f);
        public float fogStart = 14f;
        public float fogEnd = 45f;

        [Header("포장마차 전구")]
        public Color bulbColor = new Color(1f, 0.76f, 0.45f);
        [Range(0f, 20f)] public float bulbIntensity = 5f;
        public float bulbRange = 7f;
        [Tooltip("전구 빛이 퍼지는 각도 (아래 방향 기준). 천막 안쪽은 안 비춰서 지붕이 너무 밝아지지 않음")]
        [Range(30f, 179f)] public float bulbSpotAngle = 150f;
        [Tooltip("전구가 살짝 일렁이는 정도 (0 = 안 일렁임)")]
        [Range(0f, 0.3f)] public float bulbFlicker = 0.05f;
        [Tooltip("전구 빛에 그림자 (켜면 무거워짐)")]
        public bool bulbShadows = false;

        [Header("가로등")]
        public Color streetLampColor = new Color(1f, 0.86f, 0.62f);
        [Range(0f, 20f)] public float streetLampIntensity = 4f;
        public float streetLampRange = 9f;
    }
}
