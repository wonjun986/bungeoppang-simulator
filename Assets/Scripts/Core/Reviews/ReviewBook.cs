using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>손님 한 명이 남긴 후기 (저장 파일에도 들어감)</summary>
    [Serializable]
    public class Review
    {
        public string author;
        /// <summary>별 1~5개</summary>
        public int stars;
        public string text;
        /// <summary>이 손님 때문에 바뀐 평판</summary>
        public float reputation;
        /// <summary>손님 외투 색 (프로필 그림)</summary>
        public Color color;
        public ReviewTopic topic;
    }

    /// <summary>
    /// 손님 후기: 손님이 떠날 때 실제로 겪은 일(받은 붕어빵 품질, 기다린 시간, 부탁, 고양이, 포장마차 장비)로 후기를 하나 씀.
    /// 밤에 방의 휴대폰(ReviewPhone)에서 읽음. 오늘 것만 가지고 있고, 다음 날 장사를 시작하면 비움.
    /// 발표자 단축키로 보낸 손님은 후기를 안 씀. 문장과 기준은 ReviewSettings
    /// </summary>
    public class ReviewBook : MonoBehaviour, ISaved
    {
        // 손님이 기다리는 동안 겪은 일
        private class Visit
        {
            public int perfect, okay, cold, bad;
            public bool burnt, raw, golden, sweetPotato, overflow, requestMet, sawCat;
        }

        [SerializeField] private ReviewSettings settings;
        [SerializeField] private MoldSettings moldSettings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private Reputation reputation;
        [Tooltip("후기에 나오는 것들 (없어도 됨)")]
        [SerializeField] private StreetCat cat;
        [SerializeField] private Weather weather;
        [SerializeField] private StallWorkshop workshop;

        private readonly List<Review> today = new List<Review>();
        private readonly Dictionary<Customer, Visit> visits = new Dictionary<Customer, Visit>();
        // 같은 말이 연달아 안 나오게 돌아가며 고름 (키: 문장은 내용, 별명은 배열)
        private readonly Dictionary<object, int> turn = new Dictionary<object, int>();

        public bool Enabled => isActiveAndEnabled && settings.reviewsEnabled;
        /// <summary>오늘 받은 후기 (받은 순서대로)</summary>
        public IReadOnlyList<Review> Today => today;
        /// <summary>오늘 후기 별점 평균 (후기가 없으면 0)</summary>
        public float TodayAverage
        {
            get
            {
                if (today.Count == 0) return 0f;
                int sum = 0;
                foreach (Review r in today) sum += r.stars;
                return (float)sum / today.Count;
            }
        }

        public event Action<Review> Added;

        private void Awake()
        {
            if (settings == null || moldSettings == null || dayManager == null || spawner == null || reputation == null)
            {
                Debug.LogError($"[ReviewBook] {name}: 설정·DayManager·CustomerSpawner·Reputation 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            dayManager.DayStarted += OnDayStarted;
            spawner.CustomerArrived += OnArrived;
            reputation.CustomerJudged += OnJudged;
        }

        private void OnDisable()
        {
            if (dayManager != null) dayManager.DayStarted -= OnDayStarted;
            if (spawner != null) spawner.CustomerArrived -= OnArrived;
            if (reputation != null) reputation.CustomerJudged -= OnJudged;
        }

        private void OnDayStarted(int day, int target)
        {
            today.Clear();
            visits.Clear();
        }

        void ISaved.Save(SaveData d) => d.reviews.AddRange(today);

        void ISaved.Load(SaveData d)
        {
            today.Clear();
            today.AddRange(d.reviews);
        }

        private void OnArrived(Customer c)
        {
            if (!settings.reviewsEnabled) return;
            visits[c] = new Visit();
            c.Served += OnServed;
            c.RequestMet += OnRequestMet;
        }

        private void OnServed(Customer c, BungeoppangData d, int price)
        {
            if (!visits.TryGetValue(c, out Visit v)) return;
            switch (c.LastServedQuality)
            {
                case BreadQuality.Perfect: v.perfect++; break;
                case BreadQuality.Okay:
                    v.okay++;
                    v.overflow |= d.overflowed;
                    break;
                case BreadQuality.Cold: v.cold++; break;
                case BreadQuality.Bad:
                    v.bad++;
                    bool burnt = moldSettings.GetCookLevel(d.frontDoneness) == CookLevel.Burnt || moldSettings.GetCookLevel(d.backDoneness) == CookLevel.Burnt;
                    if (burnt) v.burnt = true;
                    else v.raw = true;
                    break;
            }
            v.golden |= d.golden;
            v.sweetPotato |= d.filling == FillingType.SweetPotato;
            LookAround(v);
        }

        private void OnRequestMet(Customer c, BungeoppangData d, int price)
        {
            if (visits.TryGetValue(c, out Visit v)) v.requestMet = true;
        }

        private void LookAround(Visit v) => v.sawCat |= cat != null && (cat.State == CatState.Waiting || cat.State == CatState.Eating);

        private void OnJudged(Customer c, CustomerResult result, float reputationChange)
        {
            if (!visits.TryGetValue(c, out Visit v)) return;
            visits.Remove(c);
            LookAround(v);

            ReviewTopic topic = TopicFor(c, result, v);
            int stars = StarsFor(c, result, v);
            string text = string.Format(Next(topic, settings.TextsFor(topic)), result.ordered, result.served);
            if (stars >= 4 && UnityEngine.Random.value < settings.extraChance && TryExtra(v, out string extra)) text += " " + extra;

            var view = c.GetComponentInChildren<CustomerView>();
            var review = new Review
            {
                author = c.Regular != null ? c.Regular.name : c.IsPicky ? Next(settings.pickyAuthors, settings.pickyAuthors) : Next(settings.authors, settings.authors),
                stars = stars,
                text = text,
                reputation = reputationChange,
                color = view != null ? view.CoatColor : Color.gray,
                topic = topic
            };
            today.Add(review);
            Added?.Invoke(review);
        }

        // 가장 기억에 남은 일: 나쁜 일 → 특별한 일 → 보통 일 순서
        private ReviewTopic TopicFor(Customer c, CustomerResult result, Visit v)
        {
            if (!result.completed) return c.IsPicky ? ReviewTopic.PickyAngry : result.served > 0 ? ReviewTopic.LeftHalf : ReviewTopic.LeftHungry;
            if (v.burnt) return ReviewTopic.Burnt;
            if (v.raw) return ReviewTopic.Raw;
            if (v.cold > 0) return ReviewTopic.Cold;
            if (v.golden) return ReviewTopic.Golden;
            if (c.Request != SpecialRequest.None)
                return !v.requestMet ? ReviewTopic.RequestMissed : c.Request == SpecialRequest.Crispy ? ReviewTopic.CrispyMet : ReviewTopic.WingedMet;
            if (c.IsPicky) return ReviewTopic.PickyHappy;
            if (c.Patience < settings.slowPatience) return ReviewTopic.Slow;
            if (v.okay > 0) return v.overflow ? ReviewTopic.Overflow : ReviewTopic.Dark;
            if (v.sweetPotato) return ReviewTopic.SweetPotato;
            return c.Patience >= settings.fastPatience && UnityEngine.Random.value < 0.5f ? ReviewTopic.Fast : ReviewTopic.Perfect;
        }

        // 못 받고 가면 1~2개, 다 받으면 품질 평균(딱 좋음 5, 조금 탐·넘침 4, 식음 3, 덜 익음·탐 1)에서 오래 기다린 만큼 빼기
        private int StarsFor(Customer c, CustomerResult result, Visit v)
        {
            if (!result.completed) return result.served > v.bad ? 2 : 1;
            int breads = Mathf.Max(1, v.perfect + v.okay + v.cold + v.bad);
            float stars = (v.perfect * 5f + v.okay * 4f + v.cold * 3f + v.bad) / breads;
            if (c.Patience < settings.slowPatience) stars -= 1f;
            if (c.Request != SpecialRequest.None && !v.requestMet) stars -= 1f;
            if (v.golden) stars += 1f;
            // 나쁜 것을 하나라도 받았으면 별 다섯 개는 없음 (글과 별이 어긋나지 않게)
            return Mathf.Clamp(Mathf.FloorToInt(stars + 0.5f), 1, v.bad > 0 ? 3 : v.cold > 0 ? 4 : 5);
        }

        // 고양이·눈·포장마차 장비 중에서 있는 것 하나
        private bool TryExtra(Visit v, out string text)
        {
            var options = new List<ReviewTopic>();
            if (v.sawCat) options.Add(ReviewTopic.Cat);
            if (weather != null && weather.IsSnowing) options.Add(ReviewTopic.Snow);
            if (workshop != null)
            {
                if (workshop.LevelOf(StallPart.Heater) > 0) options.Add(ReviewTopic.Heater);
                if (workshop.LevelOf(StallPart.Sign) > 0) options.Add(ReviewTopic.Sign);
                if (workshop.LevelOf(StallPart.Machine) > 0) options.Add(ReviewTopic.Machine);
            }
            text = "";
            if (options.Count == 0) return false;
            ReviewTopic pick = options[UnityEngine.Random.Range(0, options.Count)];
            text = Next(pick, settings.TextsFor(pick));
            return text.Length > 0;
        }

        private string Next(object key, string[] list)
        {
            if (list == null || list.Length == 0) return "";
            int i = turn.TryGetValue(key, out int last) ? (last + 1) % list.Length : UnityEngine.Random.Range(0, list.Length);
            turn[key] = i;
            return list[i];
        }
    }
}
