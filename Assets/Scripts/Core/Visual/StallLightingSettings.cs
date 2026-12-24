using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 포장마차 밤 조명 수치. 에셋은 Assets/Data/StallLightingSettings (Create > Bungeoppang > Stall Lighting Settings).
    /// 씬의 StallLighting 컴포넌트가 달빛(메인 라이트)·환경광·안개·하늘색·전구·가로등 빛에 넣어줌. Play 중에 바꿔도 바로 보임.
    /// 해 질 녘 칸: 장사를 시작하면 해 질 녘이었다가 영업 시간이 지날수록 위의 밤 수치로 바뀜.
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

        [Header("해 질 녘 (장사 시작 → 영업 시간이 지날수록 밤으로)")]
        public bool duskEnabled = true;
        [Tooltip("영업 시간의 이 비율이 지나면 완전히 밤 (0.8 = 3분 중 2분 24초)")]
        [Range(0.1f, 1f)] public float nightAt = 0.8f;
        [Tooltip("해 질 녘 ↔ 밤이 바뀌는 빠르기 (하루가 넘어갈 때 등, 초당)")]
        public float blendSpeed = 0.6f;
        [Tooltip("Play 안 할 때 에디터에서 보이는 정도 (0 = 해 질 녘, 1 = 밤)")]
        [Range(0f, 1f)] public float editorPreviewNight = 1f;
        [Tooltip("해 질 녘 햇빛 (메인 라이트)")]
        public Color duskSunColor = new Color(1f, 0.63f, 0.42f);
        [Range(0f, 2f)] public float duskSunIntensity = 0.9f;
        public Vector2 duskSunAngles = new Vector2(16f, -55f);
        public Color duskAmbientSky = new Color(0.5f, 0.38f, 0.5f);
        public Color duskAmbientEquator = new Color(0.44f, 0.31f, 0.33f);
        public Color duskAmbientGround = new Color(0.17f, 0.12f, 0.12f);
        public Color duskSkyColor = new Color(0.66f, 0.42f, 0.46f);
        public Color duskFogColor = new Color(0.62f, 0.42f, 0.46f);
        [Tooltip("해 질 녘 전구·가로등 밝기 배율 (아직 덜 어두워서 약하게)")]
        [Range(0f, 1f)] public float duskBulbScale = 0.55f;
        [Range(0f, 1f)] public float duskStreetLampScale = 0.25f;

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
