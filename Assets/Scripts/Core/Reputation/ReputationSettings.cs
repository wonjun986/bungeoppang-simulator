using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 평판 수치. 에셋은 Assets/Data/ReputationSettings (Create > Bungeoppang > Reputation Settings).
    /// 평판 0~100, 별은 20점마다 하나 (50점 = ★3). 하루 동안 쌓인 평판이 다음 날 손님 수·팁에 영향.
    /// 손님 수: 첫날은 적게(firstDayCustomers), 둘째 날부터는 평판에 비례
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

        [Header("길고양이")]
        [Tooltip("길고양이에게 붕어빵을 줌")]
        public float catFed = 2f;

        [Header("단골손님")]
        [Tooltip("마지막 날 단골에게 선물을 받음")]
        public float regularGift = 3f;

        [Header("오늘의 도전")]
        [Tooltip("도전에서 별을 하나 받을 때마다")]
        public float challengeStar = 1f;

        [Header("엔딩 '붕어빵 품질' 칸 점수 (0~1)")]
        public float qualityPerfect = 1f;
        public float qualityOkay = 0.6f;
        public float qualityCold = 0.3f;
        public float qualityBad = 0f;

        [Header("손님 수 (하루가 시작될 때 정함)")]
        [Tooltip("첫날 손님 수 배율 (평판과 상관없이). 0.6 = 보통의 60%")]
        public float firstDayCustomers = 0.6f;
        [Tooltip("둘째 날부터: 평판 0일 때 손님 수 배율. 사이는 평판에 비례해 직선 (50점이면 보통)")]
        public float customersAtWorst = 0.4f;
        [Tooltip("둘째 날부터: 평판 100일 때 손님 수 배율")]
        public float customersAtBest = 1.6f;

        [Header("팁 (다음 날부터)")]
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

        /// <summary>둘째 날부터 손님 수 배율: 평판에 비례해 늘어남 (0점 customersAtWorst ~ 100점 customersAtBest)</summary>
        public float CustomersFor(float value) =>
            reputationEnabled ? Mathf.Lerp(customersAtWorst, customersAtBest, Mathf.Clamp01(value / 100f)) : 1f;

        /// <summary>그날 손님 수 배율: 첫날은 firstDayCustomers, 둘째 날부터는 평판에 비례</summary>
        public float CustomersFor(int day, float value) => day <= 1 ? firstDayCustomers : CustomersFor(value);

        /// <summary>평판에 따른 손님 등장 간격 배율 (= 1 / 손님 수 배율, 둘째 날부터 기준)</summary>
        public float IntervalFor(float value) => 1f / Mathf.Max(0.05f, CustomersFor(value));

        /// <summary>그날 손님 등장 간격 배율 (= 1 / 그날 손님 수 배율)</summary>
        public float IntervalFor(int day, float value) => 1f / Mathf.Max(0.05f, CustomersFor(day, value));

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
