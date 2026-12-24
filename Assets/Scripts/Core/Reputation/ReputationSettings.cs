using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 평판 수치. 에셋은 Assets/Data/ReputationSettings (Create > Bungeoppang > Reputation Settings).
    /// 평판 0~100, 별은 20점마다 하나 (50점 = ★3). 하루 동안 쌓인 평판이 다음 날 손님 수·팁에 영향
    /// </summary>
    [CreateAssetMenu(fileName = "ReputationSettings", menuName = "Bungeoppang/Reputation Settings")]
    public class ReputationSettings : ScriptableObject
    {
        public bool reputationEnabled = true;
        [Tooltip("처음 평판 (0~100)")]
        public float startValue = 50f;
        [Tooltip("이 점수면 손님 수·팁이 그대로 (위면 늘고, 아래면 줆)")]
        public float neutralValue = 50f;

        [Header("손님 만족")]
        [Tooltip("주문을 다 받고 만족해서 감")]
        public float happyCustomer = 1f;
        [Tooltip("기다리다 화나서 감")]
        public float angryCustomer = -3f;

        [Header("붕어빵 품질 (손님에게 줄 때마다)")]
        public float breadPerfect = 0.3f;
        [Tooltip("조금 탐·넘침")]
        public float breadOkay = 0f;
        public float breadCold = -0.5f;
        [Tooltip("덜 익음·탐")]
        public float breadBad = -1.5f;

        [Header("특별 손님")]
        [Tooltip("특이 주문(바삭하게·날개)대로 줌 (붕어빵마다)")]
        public float requestMet = 0.5f;
        [Tooltip("진상 손님이 만족해서 감 (만족 점수에 더해서)")]
        public float pickyHappyBonus = 1f;
        [Tooltip("진상 손님이 품질 때문에 거절함")]
        public float pickyReject = -1f;

        [Header("엔딩 '붕어빵 품질' 칸 점수 (0~1)")]
        public float qualityPerfect = 1f;
        public float qualityOkay = 0.6f;
        public float qualityCold = 0.3f;
        public float qualityBad = 0f;

        [Header("게임에 영향 (다음 날부터)")]
        [Tooltip("평판 100일 때 손님 등장 간격 배율 (작을수록 자주)")]
        public float intervalAtBest = 0.8f;
        [Tooltip("평판 0일 때 손님 등장 간격 배율")]
        public float intervalAtWorst = 1.25f;
        [Tooltip("평판 100일 때 팁 배율")]
        public float tipAtBest = 1.5f;
        [Tooltip("평판 0일 때 팁 배율")]
        public float tipAtWorst = 0.5f;

        [Header("칭호 (별 1개 ~ 5개)")]
        public string[] titles =
        {
            "손님이 피해 가는 포장마차",
            "아직은 서툰 포장마차",
            "평범한 동네 포장마차",
            "동네 명물 붕어빵집",
            "줄 서서 먹는 전설의 붕어빵집"
        };

        /// <summary>별 1~5개 (20점마다 하나)</summary>
        public int StarsFor(float value) => Mathf.Clamp(Mathf.CeilToInt(value / 20f - 0.0001f), 1, 5);

        public string TitleFor(int stars) =>
            titles != null && titles.Length > 0 ? titles[Mathf.Clamp(stars - 1, 0, titles.Length - 1)] : "";

        public float DeltaFor(BreadQuality q) =>
            q == BreadQuality.Perfect ? breadPerfect : q == BreadQuality.Okay ? breadOkay : q == BreadQuality.Cold ? breadCold : breadBad;

        public float PointsFor(BreadQuality q) =>
            q == BreadQuality.Perfect ? qualityPerfect : q == BreadQuality.Okay ? qualityOkay : q == BreadQuality.Cold ? qualityCold : qualityBad;

        /// <summary>평판에 따른 손님 등장 간격 배율</summary>
        public float IntervalFor(float value) => Scale(value, intervalAtBest, intervalAtWorst);

        /// <summary>평판에 따른 팁 배율</summary>
        public float TipFor(float value) => Scale(value, tipAtBest, tipAtWorst);

        private float Scale(float value, float best, float worst)
        {
            if (!reputationEnabled) return 1f;
            if (value >= neutralValue) return Mathf.Lerp(1f, best, Mathf.InverseLerp(neutralValue, 100f, value));
            return Mathf.Lerp(1f, worst, Mathf.InverseLerp(neutralValue, 0f, value));
        }
    }
}
