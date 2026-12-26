using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>단골손님 한 명과 지금까지 쌓은 정</summary>
    public class RegularState
    {
        public RegularProfile Profile { get; internal set; }
        /// <summary>RegularSettings.regulars 순서</summary>
        public int Index { get; internal set; }
        /// <summary>잘해 준 날 수 (다 받고 감 + 탔거나 덜 익은 것 없음)</summary>
        public int Hearts { get; internal set; }
        /// <summary>지난번에 못 받고 감</summary>
        public bool MissedLast { get; internal set; }
        public bool GaveGift { get; internal set; }
    }

    /// <summary>
    /// 단골손님: 할머니·학생·회사원이 날마다 한 번씩 와서 늘 같은 주문을 하고 이야기를 이어감.
    /// 손님 수는 그대로: 때가 되면 다음 손님 한 명 대신 옴 (CustomerSpawner.QueueRegular). 까다롭게 굴거나 특이 주문을 하지 않고 오래 기다려 줌.
    /// 잘해 준 날마다 ♥ 하나, HeartsNeeded만큼 모으면 마지막 날 선물을 줌 (평판이 오르고 신문에 나옴). 수치와 이야기는 RegularSettings
    /// 계속 장사 모드는 마지막 날이 없어서, 이야기가 날짜 대신 ♥를 따라 이어지고 ♥를 다 모은 날 선물을 줌
    /// </summary>
    public class Regulars : MonoBehaviour, ISaved
    {
        [SerializeField] private RegularSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private CustomerSpawner spawner;

        private readonly List<RegularState> all = new List<RegularState>();
        private readonly HashSet<Customer> gotBad = new HashSet<Customer>(); // 탔거나 덜 익은 것을 받은 단골
        private int next; // 오늘 부른 단골 수

        public RegularSettings Settings => settings;
        public bool Enabled => isActiveAndEnabled && settings.regularsEnabled;
        public IReadOnlyList<RegularState> All => all;
        /// <summary>선물을 받는 데 필요한 ♥ (시연 모드는 적음)</summary>
        public int HeartsNeeded => dayManager.IsEndless ? Mathf.Max(1, settings.endlessHeartsForGift) : Mathf.Clamp(dayManager.IsDemo ? settings.demoHeartsForGift : settings.heartsForGift, 1, Mathf.Max(1, dayManager.DayCount));
        /// <summary>받은 선물 수</summary>
        public int GiftCount
        {
            get
            {
                int n = 0;
                foreach (RegularState s in all)
                {
                    if (s.GaveGift) n++;
                }
                return n;
            }
        }
        /// <summary>받은 선물 이름 ("손뜨개 목도리, 가게 그림")</summary>
        public string GiftNames => string.Join(", ", all.FindAll(s => s.GaveGift).ConvertAll(s => s.Profile.giftName));

        /// <summary>단골이 자리에 와서 기다리기 시작함</summary>
        public event Action<RegularState> Came;
        /// <summary>단골이 말함 (단골, 하는 말)</summary>
        public event Action<RegularState, string> Talked;
        /// <summary>♥가 하나 늘어남 (Hearts가 늘어난 뒤)</summary>
        public event Action<RegularState> HeartAdded;
        /// <summary>마지막 날 선물을 줌</summary>
        public event Action<RegularState> GiftGiven;

        private void Awake()
        {
            if (settings == null || dayManager == null || spawner == null)
            {
                Debug.LogError($"[Regulars] {name}: 설정·DayManager·CustomerSpawner 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < settings.regulars.Length; i++) all.Add(new RegularState { Profile = settings.regulars[i], Index = i });
        }

        private void OnEnable()
        {
            if (settings == null || dayManager == null || spawner == null) return;
            dayManager.DayStarted += OnDayStarted;
            spawner.CustomerArrived += OnArrived;
            spawner.CustomerLeft += OnLeft;
        }

        private void OnDisable()
        {
            if (dayManager != null) dayManager.DayStarted -= OnDayStarted;
            if (spawner == null) return;
            spawner.CustomerArrived -= OnArrived;
            spawner.CustomerLeft -= OnLeft;
        }

        /// <summary>손님이 단골이면 그 단골 (아니면 null)</summary>
        public RegularState Find(Customer c) => c == null || c.Regular == null ? null : all.Find(s => s.Profile == c.Regular);

        private void OnDayStarted(int day, int target)
        {
            gotBad.Clear();
            next = 0;
            Call();
        }

        private void Update() => Call();

        // 때가 된 단골을 부름. 누가 먼저 올지는 날마다 하나씩 밀림
        private void Call()
        {
            if (!Enabled || dayManager.Phase != GamePhase.Open) return;
            float t = 1f - dayManager.TimeRemaining01;
            while (next < all.Count && next < settings.arriveAt.Length && t >= settings.arriveAt[next])
            {
                spawner.QueueRegular(all[(next + dayManager.Day - 1) % all.Count].Profile, settings.patienceScale);
                next++;
            }
        }

        private void OnArrived(Customer c)
        {
            if (Find(c) == null) return;
            c.Served += OnServed;
            if (c.State == CustomerState.Arriving) c.ReachedSeat += OnReachedSeat;
            else OnReachedSeat(c);
        }

        private void OnReachedSeat(Customer c)
        {
            RegularState s = Find(c);
            Came?.Invoke(s);
            RegularTalk talk = TalkOf(s);
            string hello = talk != null ? talk.hello : "";
            Say(s, s.MissedLast ? $"{s.Profile.missedLast} {hello}" : hello);
        }

        private void OnServed(Customer c, BungeoppangData data, int price)
        {
            if (c.LastServedQuality == BreadQuality.Bad) gotBad.Add(c);
        }

        private void OnLeft(Customer c, CustomerResult result)
        {
            RegularState s = Find(c);
            if (s == null) return;
            c.Served -= OnServed;
            c.ReachedSeat -= OnReachedSeat;
            bool bad = gotBad.Remove(c);
            if (result == null || result.dismissed) return; // 발표자 단축키로 보낸 손님은 안 셈

            s.MissedLast = !result.completed;
            if (!result.completed)
            {
                Say(s, s.Profile.leftHungry);
                return;
            }
            if (bad) // 다 받기는 했지만 ♥는 없음
            {
                Say(s, s.Profile.badBread);
                return;
            }
            RegularTalk talk = TalkOf(s); // ♥가 늘기 전에: 와서 한 말과 이어지게
            s.Hearts++;
            HeartAdded?.Invoke(s);
            bool giftDay = dayManager.IsEndless ? !s.GaveGift : dayManager.IsFinalDay;
            if (giftDay && s.Hearts >= HeartsNeeded)
            {
                s.GaveGift = true;
                GiftGiven?.Invoke(s);
                Say(s, s.Profile.giftLine);
                return;
            }
            if (talk != null) Say(s, talk.thanks);
        }

        void ISaved.Save(SaveData d)
        {
            foreach (RegularState s in all)
                d.regulars.Add(new SaveData.Regular { name = s.Profile.name, hearts = s.Hearts, missedLast = s.MissedLast, gaveGift = s.GaveGift });
        }

        void ISaved.Load(SaveData d)
        {
            foreach (RegularState s in all)
            {
                SaveData.Regular saved = d.regulars.Find(r => r.name == s.Profile.name);
                if (saved == null) continue;
                s.Hearts = Mathf.Max(0, saved.hearts);
                s.MissedLast = saved.missedLast;
                s.GaveGift = saved.gaveGift;
            }
        }

        private RegularTalk TalkOf(RegularState s) => dayManager.IsEndless
            ? RegularSettings.TalkFor(s.Profile, s.Hearts)
            : RegularSettings.TalkFor(s.Profile, dayManager.Day, dayManager.DayCount);

        private void Say(RegularState s, string line)
        {
            if (!string.IsNullOrEmpty(line)) Talked?.Invoke(s, line);
        }
    }
}
