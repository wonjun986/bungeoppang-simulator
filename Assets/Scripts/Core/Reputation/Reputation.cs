using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>평판이 바뀐 까닭</summary>
    public enum ReputationReason
    {
        HappyCustomer,
        AngryCustomer,
        Bread,
        SpecialRequest,
        PickyHappy,
        PickyReject,
        CatFed,
        RegularGift,
        Challenge
    }

    /// <summary>
    /// 가게 평판 (0~100, 별 1~5개). 게임 내내 쌓임 (새 게임 = 씬을 다시 불러오면 처음부터).
    /// - 손님 만족: 만족해서 감 +, 화나서 감 −
    /// - 붕어빵 품질: 손님에게 줄 때마다 딱 좋음 +, 식음·덜 익음·탐 −
    /// - 특별 손님: 특이 주문대로 줌 +, 진상 손님 만족 +, 진상 손님 거절 −
    /// - 길고양이: 붕어빵을 주면 +
    /// - 단골손님: 마지막 날 선물을 받으면 +
    /// - 오늘의 도전: 별을 받을 때마다 +
    /// 하루가 시작될 때 지금 평판으로 그날 손님 등장 간격·팁 배율을 정함 (GameModifiers.ReputationInterval / ReputationTip).
    /// 손님 수는 첫날은 적게, 둘째 날부터 평판에 비례해 늘어남.
    /// 엔딩 별점 항목(손님 만족·붕어빵 품질·특별 손님)은 게임 전체 기록. 수치는 ReputationSettings
    /// </summary>
    public class Reputation : MonoBehaviour, ISaved
    {
        [SerializeField] private ReputationSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private CustomerSpawner spawner;
        [Tooltip("길고양이 (없어도 됨)")]
        [SerializeField] private StreetCat cat;
        [Tooltip("단골손님 (없어도 됨)")]
        [SerializeField] private Regulars regulars;
        [Tooltip("오늘의 도전 (없어도 됨)")]
        [SerializeField] private DailyChallenge challenge;

        public ReputationSettings Settings => settings;
        /// <summary>지금 평판 (0~100)</summary>
        public float Value { get; private set; }
        /// <summary>별 1~5개</summary>
        public int Stars => settings != null ? settings.StarsFor(Value) : 3;
        /// <summary>별에 맞는 칭호 ("동네 명물 붕어빵집" 등)</summary>
        public string Title => settings != null ? settings.TitleFor(Stars) : "";
        /// <summary>오늘 장사를 시작할 때 평판</summary>
        public float DayStartValue { get; private set; }
        /// <summary>오늘 바뀐 만큼</summary>
        public float TodayChange => Value - DayStartValue;
        /// <summary>지금 평판이면 내일 손님 등장 간격 배율 (작을수록 자주)</summary>
        public float NextIntervalScale => settings != null ? settings.IntervalFor(NextDay, Value) : 1f;
        /// <summary>오늘 손님 수 배율 (하루가 시작될 때 정함. 첫날은 적게, 둘째 날부터 평판에 비례)</summary>
        public float TodayCustomerScale { get; private set; } = 1f;
        /// <summary>지금 평판이면 내일 손님 수 배율</summary>
        public float NextCustomerScale => settings != null ? settings.CustomersFor(NextDay, Value) : 1f;

        private int NextDay => dayManager != null ? dayManager.Day + 1 : 2;
        /// <summary>지금 평판이면 내일 팁 배율</summary>
        public float NextTipScale => settings != null ? settings.TipFor(Value) : 1f;

        // ---- 게임 전체 기록 (엔딩 별점 항목) ----
        public int HappyCustomers { get; private set; }
        public int AngryCustomers { get; private set; }
        /// <summary>품질을 잰 붕어빵 수 (준 것 + 진상 손님이 거절한 것)</summary>
        public int BreadsJudged { get; private set; }
        public float QualityPoints { get; private set; }
        /// <summary>특별 손님(진상 손님·특이 주문 손님) 수 / 그중 만족시킨 수</summary>
        public int SpecialCustomers { get; private set; }
        public int SpecialSatisfied { get; private set; }

        /// <summary>손님 만족 비율 0~1 (손님이 없었으면 -1)</summary>
        public float Satisfaction01 => HappyCustomers + AngryCustomers > 0 ? (float)HappyCustomers / (HappyCustomers + AngryCustomers) : -1f;
        /// <summary>붕어빵 품질 0~1 (없었으면 -1)</summary>
        public float Quality01 => BreadsJudged > 0 ? QualityPoints / BreadsJudged : -1f;
        /// <summary>특별 손님 만족 비율 0~1 (못 만났으면 -1)</summary>
        public float Special01 => SpecialCustomers > 0 ? (float)SpecialSatisfied / SpecialCustomers : -1f;

        /// <summary>평판이 바뀜 (바뀐 만큼, 까닭)</summary>
        public event Action<float, ReputationReason> Changed;
        /// <summary>별 수가 바뀜 (전, 후)</summary>
        public event Action<int, int> StarsChanged;
        /// <summary>손님이 떠나고 평판까지 정해짐 (손님, 결과, 이 손님 때문에 바뀐 평판 합계). 발표자 단축키로 보낸 손님은 안 옴</summary>
        public event Action<Customer, CustomerResult, float> CustomerJudged;

        private readonly HashSet<Customer> requestMet = new HashSet<Customer>();
        private readonly Dictionary<Customer, float> changeBy = new Dictionary<Customer, float>();

        private void Awake()
        {
            if (settings == null || dayManager == null || spawner == null)
            {
                Debug.LogError($"[Reputation] {name}: 설정·DayManager·CustomerSpawner 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }
            Value = DayStartValue = Mathf.Clamp(settings.startValue, 0f, 100f);
        }

        private void OnEnable()
        {
            if (settings == null || dayManager == null || spawner == null) return;
            dayManager.DayStarted += OnDayStarted;
            spawner.CustomerArrived += OnArrived;
            spawner.CustomerLeft += OnLeft;
            if (cat != null) cat.Fed += OnCatFed;
            if (regulars != null) regulars.GiftGiven += OnGiftGiven;
            if (challenge != null) challenge.StarEarned += OnChallengeStar;
        }

        private void OnDisable()
        {
            if (dayManager != null) dayManager.DayStarted -= OnDayStarted;
            if (spawner != null)
            {
                spawner.CustomerArrived -= OnArrived;
                spawner.CustomerLeft -= OnLeft;
            }
            if (cat != null) cat.Fed -= OnCatFed;
            if (regulars != null) regulars.GiftGiven -= OnGiftGiven;
            if (challenge != null) challenge.StarEarned -= OnChallengeStar;
            GameModifiers.ReputationInterval = 1f;
            GameModifiers.ReputationTip = 1f;
        }

        private void OnDayStarted(int day, int target)
        {
            changeBy.Clear();
            DayStartValue = Value;
            TodayCustomerScale = settings.CustomersFor(day, Value);
            GameModifiers.ReputationInterval = Mathf.Max(0.05f, settings.IntervalFor(day, Value));
            GameModifiers.ReputationTip = Mathf.Max(0f, settings.TipFor(Value));
        }

        private void OnArrived(Customer c)
        {
            c.Served += OnServed;
            c.Rejected += OnRejected;
            c.RequestMet += OnRequestMet;
        }

        private void OnServed(Customer c, BungeoppangData data, int price)
        {
            BreadQuality q = c.LastServedQuality;
            BreadsJudged++;
            QualityPoints += settings.PointsFor(q);
            Add(settings.DeltaFor(q), ReputationReason.Bread, c);
        }

        private void OnRejected(Customer c, Bungeoppang b)
        {
            if (c.LastRejectReason != RejectReason.BadQuality) return; // 주문에 없는 속은 품질과 상관없음
            BreadsJudged++;
            QualityPoints += settings.qualityBad;
            Add(settings.pickyReject, ReputationReason.PickyReject, c);
        }

        private void OnRequestMet(Customer c, BungeoppangData data, int price)
        {
            requestMet.Add(c);
            Add(settings.requestMet, ReputationReason.SpecialRequest, c);
        }

        private void OnLeft(Customer c, CustomerResult result)
        {
            c.Served -= OnServed;
            c.Rejected -= OnRejected;
            c.RequestMet -= OnRequestMet;
            bool met = requestMet.Remove(c);
            if (result == null || result.dismissed) return; // 발표자 단축키로 보낸 손님은 안 셈

            bool special = c.IsPicky || c.Request != SpecialRequest.None;
            if (result.completed)
            {
                HappyCustomers++;
                Add(settings.happyCustomer + (c.IsPicky ? settings.pickyHappyBonus : 0f),
                    c.IsPicky ? ReputationReason.PickyHappy : ReputationReason.HappyCustomer, c);
            }
            else
            {
                AngryCustomers++;
                Add(settings.angryCustomer, ReputationReason.AngryCustomer, c);
            }

            if (special)
            {
                SpecialCustomers++;
                // 진상 손님은 만족해서 가면, 특이 주문 손님은 주문대로 하나라도 받고 만족해서 가면
                if (result.completed && (c.IsPicky || met)) SpecialSatisfied++;
            }
            changeBy.TryGetValue(c, out float change);
            changeBy.Remove(c);
            CustomerJudged?.Invoke(c, result, change);
        }

        private void OnCatFed(StreetCat c, BungeoppangData data) => Add(settings.catFed, ReputationReason.CatFed);

        private void OnGiftGiven(RegularState s) => Add(settings.regularGift, ReputationReason.RegularGift);

        private void OnChallengeStar(DailyChallenge c, int star, int reward) => Add(settings.challengeStar, ReputationReason.Challenge);

        void ISaved.Save(SaveData d)
        {
            d.reputation = Value;
            d.reputationAtStart = DayStartValue;
            d.customerScale = TodayCustomerScale;
            d.happy = HappyCustomers;
            d.angry = AngryCustomers;
            d.breadsJudged = BreadsJudged;
            d.qualityPoints = QualityPoints;
            d.special = SpecialCustomers;
            d.specialSatisfied = SpecialSatisfied;
        }

        void ISaved.Load(SaveData d)
        {
            Value = Mathf.Clamp(d.reputation, 0f, 100f);
            DayStartValue = Mathf.Clamp(d.reputationAtStart, 0f, 100f);
            TodayCustomerScale = d.customerScale;
            HappyCustomers = d.happy;
            AngryCustomers = d.angry;
            BreadsJudged = d.breadsJudged;
            QualityPoints = d.qualityPoints;
            SpecialCustomers = d.special;
            SpecialSatisfied = d.specialSatisfied;
        }

        private void Add(float delta, ReputationReason reason, Customer by = null)
        {
            if (!settings.reputationEnabled || Mathf.Approximately(delta, 0f)) return;
            int before = Stars;
            float old = Value;
            Value = Mathf.Clamp(Value + delta, 0f, 100f);
            if (Mathf.Approximately(old, Value)) return;
            if (by != null) changeBy[by] = (changeBy.TryGetValue(by, out float sum) ? sum : 0f) + Value - old;
            Changed?.Invoke(Value - old, reason);
            int after = Stars;
            if (after != before) StarsChanged?.Invoke(before, after);
        }
    }
}
