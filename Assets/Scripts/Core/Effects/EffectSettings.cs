using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 파티클 조정 수치: 김·탄 연기·반죽 넘침·돈 반짝임. 에셋은 Assets/Data (Create > Bungeoppang > Effect Settings).
    /// 개수는 "초당 개수"(계속 나오는 것) 또는 "한 번에 개수"(순간 효과).
    /// </summary>
    [CreateAssetMenu(fileName = "EffectSettings", menuName = "Bungeoppang/Effect Settings")]
    public class EffectSettings : ScriptableObject
    {
        [Header("재질 (GameSceneBuilder가 만들어 연결)")]
        [Tooltip("김·연기·반죽 방울: 반투명 동그라미")]
        public Material puffMaterial;
        [Tooltip("돈 반짝임: 빛나는 별 (더하기)")]
        public Material sparkleMaterial;

        [Header("틀에서 나는 김 (굽는 동안)")]
        public Color steamColor = new Color(1f, 1f, 1f, 0.3f);
        [Range(0f, 40f)] public float moldSteamRate = 9f;
        [Tooltip("김이 나오는 높이 (틀 기준)")]
        public float moldEmitHeight = 0.2f;
        [Tooltip("김이 나오는 범위 (틀 기준 가로·세로 반지름)")]
        public Vector2 moldEmitArea = new Vector2(0.28f, 0.32f);
        public Vector2 steamSize = new Vector2(0.07f, 0.14f);
        public Vector2 steamLifetime = new Vector2(0.9f, 1.5f);
        [Tooltip("올라가는 속도 (m/초)")]
        public Vector2 steamRiseSpeed = new Vector2(0.35f, 0.6f);
        [Tooltip("살랑이는 정도")]
        [Range(0f, 1f)] public float steamWobble = 0.25f;

        [Header("탄 연기 (어느 한 면이라도 많이 익으면 김이 연기로 바뀜)")]
        public Color smokeColor = new Color(0.16f, 0.14f, 0.13f, 0.6f);
        [Tooltip("다 탔을 때 초당 개수 (딱 좋음 → 탐으로 갈수록 김이 연기로)")]
        [Range(0f, 40f)] public float smokeRate = 14f;
        [Tooltip("연기는 김보다 이만큼 큼")]
        public float smokeSizeScale = 1.5f;
        [Tooltip("탄 순간 한 번에 확 나오는 연기 개수")]
        public int burntBurst = 16;

        [Header("뒤집기·꺼내기 순간 김")]
        public int flipBurst = 14;
        public int takeOutBurst = 8;
        [Tooltip("순간 김이 옆으로 퍼지는 속도")]
        public float burstSpread = 0.5f;

        [Header("꺼낸 붕어빵에서 나는 김 (따뜻할수록 많이, 식으면 안 남)")]
        [Range(0f, 20f)] public float breadSteamRate = 3f;
        [Tooltip("손에 들고 있을 때 배율 (눈앞이라 적게)")]
        [Range(0f, 1f)] public float heldSteamScale = 0.4f;
        public float breadEmitHeight = 0.08f;

        [Header("반죽 넘침")]
        public Color batterColor = new Color(1f, 0.9f, 0.55f, 1f);
        [Tooltip("넘친 순간 한 번에 튀는 방울 개수")]
        public int overflowBurst = 14;
        [Tooltip("넘친 채로 계속 부으면 초당 방울 개수")]
        [Range(0f, 40f)] public float overflowDripRate = 10f;
        public Vector2 dropSize = new Vector2(0.03f, 0.06f);
        [Tooltip("방울이 옆으로 튀는 속도")]
        public float dropSpeed = 0.9f;

        [Header("돈 반짝임")]
        [Tooltip("1보다 밝으면 Bloom으로 빛 번짐 (재질 색)")]
        [ColorUsage(false, true)] public Color sparkleColor = new Color(2.4f, 1.9f, 0.6f, 1f);
        [Tooltip("손님이 돈을 놓을 때")]
        public int moneyDropBurst = 8;
        [Tooltip("돈을 클릭해서 걷을 때")]
        public int moneyCollectBurst = 6;
        [Tooltip("돈통에 들어갈 때")]
        public int depositBurst = 18;
        public Vector2 sparkleSize = new Vector2(0.09f, 0.16f);
        public Vector2 sparkleLifetime = new Vector2(0.35f, 0.7f);
        public float sparkleSpeed = 1.1f;

        [Header("황금 붕어빵 (돈 반짝임과 같은 모양·색)")]
        [Tooltip("틀에서 황금 붕어빵이 나온 순간")]
        public int goldenBurst = 26;
        [Tooltip("황금 붕어빵 둘레에 초당 반짝임 개수")]
        [Range(0f, 40f)] public float goldenSparkleRate = 9f;
        [Tooltip("손님이 황금 붕어빵을 받은 순간")]
        public int goldenServeBurst = 30;

        [Header("피버 타임 (틀마다, 돈 반짝임과 같은 모양·색)")]
        [Tooltip("피버가 시작된 순간")]
        public int feverStartBurst = 18;
        [Tooltip("피버 동안 초당 반짝임 개수")]
        [Range(0f, 40f)] public float feverSparkleRate = 7f;

        [Header("눈 (눈 오는 날, SnowFall)")]
        [Tooltip("눈송이 색 (알파 = 진하기)")]
        public Color snowColor = new Color(1f, 1f, 1f, 0.85f);
        [Tooltip("초당 눈송이 개수")]
        [Range(0f, 600f)] public float snowRate = 240f;
        public Vector2 snowSize = new Vector2(0.06f, 0.13f);
        [Tooltip("떨어지는 속도 (m/초)")]
        public Vector2 snowFallSpeed = new Vector2(0.55f, 0.95f);
        [Tooltip("옆으로 흩날리는 속도 (m/초)")]
        public float snowDrift = 0.25f;
        [Tooltip("살랑이는 정도")]
        [Range(0f, 1f)] public float snowWobble = 0.35f;
        [Tooltip("눈이 생기는 범위 중심 (월드). 천막(앞 끝 z 1.9) 밖 거리 위. 너무 가까우면 눈앞에 큰 덩어리로 보임")]
        public Vector3 snowAreaCenter = new Vector3(0f, 5f, 12f);
        [Tooltip("눈이 생기는 범위 크기 (가로·두께·깊이)")]
        public Vector3 snowAreaSize = new Vector3(40f, 0.5f, 18f);
        [Tooltip("땅 높이 (여기까지 내려오면 사라짐)")]
        public float snowGroundY = -1.1f;
        [Tooltip("눈이 그칠 때 줄어드는 시간 (초)")]
        public float snowFadeSeconds = 2f;
    }
}
