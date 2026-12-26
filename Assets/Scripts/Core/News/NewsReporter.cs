using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>완성된 신문 한 장 (화면은 NewspaperView가 그림)</summary>
    public class NewsPage
    {
        public string headline, subtitle, lead, caption;
        /// <summary>작은 기사 (제목, 글)</summary>
        public readonly List<(string title, string body)> stories = new List<(string, string)>();
        public string quoteTitle, quote;
        /// <summary>한마디를 쓴 손님 (조수 한마디면 null)</summary>
        public Review review;
        /// <summary>포장마차 사진 (못 찍었으면 null)</summary>
        public Texture2D photo;
    }

    /// <summary>
    /// 신문 엔딩: 게임 내내 있었던 일(판 붕어빵, 황금, 탄 것, 콤보, 매출)을 세다가, 클리어하거나 폐업하면 그 기록으로 신문을 씀.
    /// 큰 기사는 평판 별, 작은 기사 3개는 황금 붕어빵 · 고양이 · 단골 선물, 모자라면 그 밖에 가장 눈에 띄는 일, 맨 아래는 마지막 날 손님 후기.
    /// 마지막 날은 집에 안 들러서 후기를 못 읽으므로 여기서 하나를 보여줌.
    /// 폐업 신문은 큰 기사가 목표에 얼마나 가까웠는지, 작은 기사 첫 번째가 다음 장사에 도움이 되는 힌트. 글과 기준은 NewspaperSettings
    /// </summary>
    public class NewsReporter : MonoBehaviour, ISaved
    {
        private const int StoryCount = 3;

        [SerializeField] private NewspaperSettings settings;
        [SerializeField] private MoldSettings moldSettings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private Reputation reputation;
        [Tooltip("아래는 기사에 나오는 것들 (없어도 됨)")]
        [SerializeField] private FlipCombo combo;
        [SerializeField] private StreetCat streetCat;
        [SerializeField] private CatFriend cat;
        [SerializeField] private StallWorkshop workshop;
        [SerializeField] private StallUpgradeSettings workshopSettings;
        [SerializeField] private HomeShop shop;
        [SerializeField] private ReviewBook reviews;
        [SerializeField] private Regulars regulars;
        [SerializeField] private NewsPhotographer photographer;

        private readonly List<Mold> molds = new List<Mold>();

        public NewspaperSettings Settings => settings;
        /// <summary>클리어·폐업한 뒤의 신문 (아직 없거나 꺼져 있으면 null)</summary>
        public NewsPage Page { get; private set; }

        // ---- 게임 전체 기록 ----
        /// <summary>손님이 받은 붕어빵 수</summary>
        public int Sold { get; private set; }
        /// <summary>틀에서 꺼낸 붕어빵 수</summary>
        public int Baked { get; private set; }
        public int Golden { get; private set; }
        public int Burnt { get; private set; }
        public int BestCombo { get; private set; }
        public int TotalSales { get; private set; }
        /// <summary>길고양이가 가판대에 온 횟수</summary>
        public int CatVisits { get; private set; }

        /// <summary>신문이 나옴 (클리어하거나 폐업했을 때)</summary>
        public event Action<NewsPage> Published;

        private void Awake()
        {
            if (settings == null || moldSettings == null || dayManager == null || spawner == null || reputation == null)
            {
                Debug.LogError($"[NewsReporter] {name}: 설정·DayManager·CustomerSpawner·Reputation 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (settings == null || dayManager == null || spawner == null) return;
            dayManager.DayEnded += OnDayEnded;
            dayManager.GameCleared += OnCleared;
            dayManager.GameOver += OnGameOver;
            spawner.CustomerLeft += OnCustomerLeft;
            if (combo != null) combo.PerfectFlip += OnPerfectFlip;
            if (streetCat != null) streetCat.Arrived += OnCatArrived;
            molds.AddRange(FindObjectsByType<Mold>(FindObjectsInactive.Exclude));
            foreach (Mold m in molds) m.TakenOut += OnTakenOut;
        }

        private void OnDisable()
        {
            if (dayManager != null)
            {
                dayManager.DayEnded -= OnDayEnded;
                dayManager.GameCleared -= OnCleared;
                dayManager.GameOver -= OnGameOver;
            }
            if (spawner != null) spawner.CustomerLeft -= OnCustomerLeft;
            if (combo != null) combo.PerfectFlip -= OnPerfectFlip;
            if (streetCat != null) streetCat.Arrived -= OnCatArrived;
            foreach (Mold m in molds)
            {
                if (m != null) m.TakenOut -= OnTakenOut;
            }
            molds.Clear();
        }

        private void OnDestroy()
        {
            if (Page != null && Page.photo != null) Destroy(Page.photo);
        }

        private void OnTakenOut(Mold m, BungeoppangData d, Bungeoppang b)
        {
            Baked++;
            if (d.golden) Golden++;
            if (moldSettings.GetCookLevel(d.frontDoneness) == CookLevel.Burnt || moldSettings.GetCookLevel(d.backDoneness) == CookLevel.Burnt) Burnt++;
        }

        private void OnCustomerLeft(Customer c, CustomerResult r)
        {
            if (r != null) Sold += r.served;
        }

        private void OnPerfectFlip(Mold m, int count, int bonus) => BestCombo = Mathf.Max(BestCombo, count);
        private void OnCatArrived(StreetCat c) => CatVisits++;
        private void OnDayEnded(DayResult r) => TotalSales += r.sales;

        void ISaved.Save(SaveData d)
        {
            d.sold = Sold;
            d.baked = Baked;
            d.golden = Golden;
            d.burnt = Burnt;
            d.bestCombo = BestCombo;
            d.totalSales = TotalSales;
            d.catVisits = CatVisits;
        }

        void ISaved.Load(SaveData d)
        {
            Sold = d.sold;
            Baked = d.baked;
            Golden = d.golden;
            Burnt = d.burnt;
            BestCombo = d.bestCombo;
            TotalSales = d.totalSales;
            CatVisits = d.catVisits;
        }

        private void OnCleared(DayResult r)
        {
            if (settings.newspaperEnabled) Publish(Write());
        }

        private void OnGameOver(DayResult r)
        {
            if (settings.closingNewsEnabled) Publish(WriteClosing(r));
        }

        private void Publish(NewsPage page)
        {
            Page = page;
            Published?.Invoke(Page);
        }

        // ---- 기사 쓰기 ----
        private NewsPage Write()
        {
            int days = dayManager.DayCount;
            NewsHeadline head = settings.HeadlineFor(reputation.Stars);
            bool family = cat != null && cat.IsFriend;
            var page = new NewsPage
            {
                headline = string.Format(head.title, days),
                subtitle = string.Format(head.subtitle, days),
                lead = string.Format(Sold > 0 ? settings.lead : settings.leadNoSales, days, Sold, UIKit.Won(TotalSales)),
                caption = family ? settings.captionWithCat : settings.caption,
                photo = photographer != null ? photographer.Shoot(family, GotGift) : null
            };
            Finish(page, PickStories(), PickReview(reputation.Stars >= 3), settings.noQuote);
            return page;
        }

        private NewsPage WriteClosing(DayResult r)
        {
            int missing = Mathf.Max(0, r.target - r.sales);
            NewsHeadline head = settings.ClosingHeadlineFor(r.target > 0 ? (float)r.sales / r.target : 0f);
            bool family = cat != null && cat.IsFriend;
            var page = new NewsPage
            {
                headline = string.Format(head.title, r.day, UIKit.Won(missing)),
                subtitle = string.Format(head.subtitle, r.day, UIKit.Won(missing)),
                lead = string.Format(Sold > 0 ? settings.closingLead : settings.closingLeadNoSales,
                    r.day, UIKit.Won(r.sales), UIKit.Won(r.target), UIKit.Won(missing), Sold),
                caption = family ? settings.closingCaptionWithCat : settings.closingCaption,
                photo = photographer != null ? photographer.Shoot(family, GotGift, closing: true) : null
            };
            // 다독이는 신문이라 후기도 가장 좋은 것. 별 3개가 안 되면 조수 한마디
            Review best = PickReview(true);
            Finish(page, PickClosingStories(r, missing), best != null && best.stars >= 3 ? best : null, settings.closingNoQuote);
            return page;
        }

        // 두 신문에 같은 것: 손님 수 한 줄, 작은 기사, 맨 아래 한마디
        private void Finish(NewsPage page, List<(NewsTopic, object)> stories, Review review, string noQuote)
        {
            int customers = reputation.HappyCustomers + reputation.AngryCustomers;
            if (reputation.HappyCustomers > 0)
                page.lead += " " + string.Format(settings.leadCustomers, customers, reputation.HappyCustomers, Mathf.RoundToInt(reputation.Value));

            foreach ((NewsTopic topic, object value) in stories)
            {
                NewsStory s = settings.Find(topic);
                if (s == null) continue;
                object[] args = value as object[] ?? new[] { value };
                page.stories.Add((string.Format(s.title, args), string.Format(s.body, args)));
            }

            page.review = review;
            page.quoteTitle = review != null ? settings.quoteTitle : settings.noQuoteTitle;
            page.quote = review != null ? review.text : noQuote;
        }

        private List<(NewsTopic, object)> PickStories()
        {
            var list = new List<(NewsTopic, object)>();
            void Add(bool when, NewsTopic topic, object value = null)
            {
                if (when && list.Count < StoryCount) list.Add((topic, value));
            }

            Add(Golden > 0, NewsTopic.Golden, Golden);
            Add(CatCame, CatTopic, cat != null ? cat.Feeds : 0);
            if (regulars != null) Add(regulars.GiftCount > 0, NewsTopic.Regulars, new object[] { regulars.GiftCount, regulars.GiftNames });
            // 나머지 자리: 눈에 띄는 일부터
            int machine = workshop != null ? workshop.LevelOf(StallPart.Machine) : 0;
            Add(machine > 0, NewsTopic.Machine, machine > 0 ? workshopSettings.Find(StallPart.Machine).NameAt(machine) : null);
            Add(Burnt >= settings.burntMany, NewsTopic.Burnt, Burnt);
            Add(BestCombo >= settings.comboMany, NewsTopic.Combo, BestCombo);
            float angry = reputation.Satisfaction01 >= 0f ? 1f - reputation.Satisfaction01 : 0f;
            Add(reputation.AngryCustomers > 0 && angry >= settings.angryShare, NewsTopic.Angry, reputation.AngryCustomers);
            Add(Burnt == 0 && Baked >= settings.noBurntAtLeast, NewsTopic.NoBurnt, Baked);
            Add(shop != null && shop.OwnedCount >= settings.decorMany, NewsTopic.Decor, shop != null ? shop.OwnedCount : 0);
            Add(workshop != null && workshop.TotalLevel > 0, NewsTopic.Upgrade, workshop != null ? workshop.TotalLevel : 0);
            Add(Golden == 0, NewsTopic.GoldenNone);
            Add(true, NewsTopic.Calm);
            return list;
        }

        // 폐업: 다음 장사에 도움이 되는 힌트 하나 → 좋은 일 하나 → 다시 문을 열기를 기다리는 골목
        private List<(NewsTopic, object)> PickClosingStories(DayResult r, int missing)
        {
            float angry = reputation.Satisfaction01 >= 0f ? 1f - reputation.Satisfaction01 : 0f;
            var list = new List<(NewsTopic, object)>
            {
                r.uncollectedLost > 0 && r.uncollectedLost >= missing ? (NewsTopic.TipChange, (object)UIKit.Won(r.uncollectedLost))
                : Burnt > 0 && Burnt >= Baked * settings.tipBurntShare ? (NewsTopic.TipBurnt, Burnt)
                : reputation.AngryCustomers > 0 && angry >= settings.angryShare ? (NewsTopic.TipAngry, reputation.AngryCustomers)
                : (NewsTopic.TipBake, Baked)
            };
            if (Golden > 0) list.Add((NewsTopic.Golden, Golden));
            else if (CatCame) list.Add((CatTopic, cat.Feeds));
            else if (BestCombo >= settings.comboMany) list.Add((NewsTopic.Combo, BestCombo));
            else if (Burnt == 0 && Baked >= settings.noBurntAtLeast) list.Add((NewsTopic.NoBurnt, Baked));
            else list.Add((NewsTopic.GoldenNone, null));
            list.Add((NewsTopic.ClosedCalm, null));
            return list;
        }

        private bool CatCame => cat != null && CatVisits > 0; // 한 번도 안 왔으면 고양이 기사 없음
        private NewsTopic CatTopic => cat == null ? NewsTopic.CatHungry : cat.LivesAtHome ? NewsTopic.CatFamily : cat.IsFriend ? NewsTopic.CatFriend
            : cat.Feeds > 0 ? NewsTopic.CatAlmost : NewsTopic.CatHungry;

        private bool GotGift(int index) => regulars != null && index < regulars.All.Count && regulars.All[index].GaveGift;

        // 마지막 날 후기 하나: 가장 좋은 것이나 가장 나쁜 것
        private Review PickReview(bool good)
        {
            if (reviews == null || !reviews.Enabled) return null;
            Review best = null;
            foreach (Review r in reviews.Today)
            {
                if (best == null || (good ? r.stars > best.stars : r.stars < best.stars)) best = r;
            }
            return best;
        }
    }
}
