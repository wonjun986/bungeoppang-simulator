using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 조수가 할 말을 고름. 틀·손님·돈·붕어빵 상태를 읽기만 하고 아무것도 안 바꿈. 말풍선은 HelperBubbleView, 몸짓은 StallHelperView.
    /// 급한 정도(Priority)가 높은 말은 덜 급한 말을 끊고 바로 함:
    /// Urgent(탈 것 같은 틀, 지친 손님) → Now(지금 뒤집기·꺼내기, 고양이·황금) → Info(거스름돈 → 건네기 → 보온통 → 더 굽기, 쉬는 시간을 두고 하나씩)
    /// </summary>
    public class HelperAdvice : MonoBehaviour
    {
        private const float CheckInterval = 0.2f;
        private const float MinShow = 0.8f; // 급한 말도 하던 말을 이만큼은 보여준 뒤에

        private enum Priority { Info, Now, Urgent }

        [SerializeField] private HelperSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private MoneyDropper moneyDropper;
        [Tooltip("길고양이 (없어도 됨)")]
        [SerializeField] private StreetCat cat;

        private class MoldWatch
        {
            public Mold mold;
            public string name;
            public BakeAction action;
            public float nowSeconds;  // 할 때가 된 뒤 지난 시간
            public bool nudged, warned;
        }

        private readonly List<MoldWatch> molds = new List<MoldWatch>();
        private readonly List<(Bungeoppang bread, float since)> breads = new List<(Bungeoppang, float)>();
        private readonly HashSet<UnityEngine.Object> told = new HashSet<UnityEngine.Object>(); // 한 번만 말하는 것 (손님, 거스름돈)
        private readonly Dictionary<Money, float> changeSince = new Dictionary<Money, float>();
        private Warmer warmer;
        private MoldSettings moldSettings;
        private AutoMachine machine; // 자동 기계 (없을 수 있음)
        private int machineTold;     // 소개한 기계 단계
        private float checkTimer;
        private float saidAt = -100f;
        private Priority priority; // 지금 하는 말이 급한 정도
        private float nextServe, nextStore, nextBake;
        private int greeting;

        /// <summary>지금 하는 말 (없으면 null)</summary>
        public string Current { get; private set; }
        /// <summary>지금 하는 말이 급한 말인지 (말풍선 이름표가 빨강)</summary>
        public bool CurrentIsUrgent => Current != null && priority == Priority.Urgent;

        /// <summary>(할 말, 급한 말인지)</summary>
        public event Action<string, bool> Said;
        /// <summary>신나는 일 (손님이 만족하고 감, 황금 붕어빵)</summary>
        public event Action Cheered;

        private void Awake()
        {
            if (settings == null || dayManager == null || spawner == null || moneyDropper == null)
            {
                Debug.LogError($"[HelperAdvice] {name}: 설정·DayManager·스포너·MoneyDropper 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }
            warmer = FindAnyObjectByType<Warmer>();
            machine = FindAnyObjectByType<AutoMachine>();
            var found = new List<Mold>(FindObjectsByType<Mold>(FindObjectsInactive.Exclude));
            found.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            for (int i = 0; i < found.Count; i++) molds.Add(new MoldWatch { mold = found[i], name = MoldName(i, found.Count) });
            if (found.Count > 0) moldSettings = found[0].Settings;
        }

        private void OnEnable()
        {
            if (dayManager == null || spawner == null || moneyDropper == null) return;
            dayManager.DayStarted += OnDayStarted;
            dayManager.PhaseChanged += OnPhaseChanged;
            spawner.CustomerLeft += OnCustomerLeft;
            moneyDropper.MoneyDropped += OnMoneyDropped;
            foreach (MoldWatch w in molds) w.mold.TakenOut += OnTakenOut;
            if (cat != null) cat.Arrived += OnCatArrived;
        }

        private void OnDisable()
        {
            if (dayManager == null || spawner == null || moneyDropper == null) return;
            dayManager.DayStarted -= OnDayStarted;
            dayManager.PhaseChanged -= OnPhaseChanged;
            spawner.CustomerLeft -= OnCustomerLeft;
            moneyDropper.MoneyDropped -= OnMoneyDropped;
            foreach (MoldWatch w in molds)
            {
                if (w.mold != null) w.mold.TakenOut -= OnTakenOut;
            }
            if (cat != null) cat.Arrived -= OnCatArrived;
        }

        // ---- 있었던 일 ----
        private void OnDayStarted(int day, int target)
        {
            told.Clear();
            changeSince.Clear();
            breads.Clear();
            nextServe = nextStore = Time.time;
            nextBake = Time.time + 4f;
            if (day == 1) machineTold = 0; // 새 게임
            if (machine != null && machine.Level > machineTold)
            {
                machineTold = machine.Level;
                string mold = NameOf(machine.Mold);
                Say(machineTold == 1 ? $"{mold} 반죽은 기계가 부어요!\n속만 골라 넣어 주세요"
                    : machineTold == 2 ? $"{mold}은 뒤집기도 기계가!\n속 넣고 꺼내 주세요"
                    : $"{mold}은 기계 담당!\n속만 넣어 주세요", Priority.Info);
                return;
            }
            Say(day == 1 ? "제가 옆에서 도울게요!\n돈은 제가 챙길게요" : greeting++ % 2 == 0 ? "오늘도 힘내요!" : "오늘은 더 잘될 거예요!", Priority.Info);
        }

        private void OnPhaseChanged(GamePhase from, GamePhase to)
        {
            if (to == GamePhase.Closing) Say("이제 문 닫을 시간이에요.\n남은 손님만 챙겨요", Priority.Urgent);
            else if (to == GamePhase.GoingHome)
            {
                Say("오늘도 수고했어요!\n내일 봐요", Priority.Urgent);
                Cheered?.Invoke();
            }
        }

        private void OnCustomerLeft(Customer c, CustomerResult r)
        {
            if (r != null && r.completed && !r.dismissed) Cheered?.Invoke();
        }

        private void OnMoneyDropped(Money m)
        {
            if (m.NeedsChange) changeSince[m] = Time.time;
        }

        private void OnTakenOut(Mold mold, BungeoppangData data, Bungeoppang bread)
        {
            if (bread != null) breads.Add((bread, Time.time));
            if (!data.golden) return;
            if (CanSay(Priority.Now)) Say("우와, 황금 붕어빵이에요!", Priority.Now);
            Cheered?.Invoke();
        }

        private void OnCatArrived(StreetCat c)
        {
            if (CanSay(Priority.Now)) Say("고양이가 왔어요!\n식거나 탄 걸 줘 봐요", Priority.Now);
        }

        // ---- 할 말 고르기 ----
        private void Update()
        {
            if (Current != null && Time.time - saidAt >= settings.showSeconds) Current = null;
            if (!settings.helperEnabled || !settings.talk) return;
            if (dayManager.Phase != GamePhase.Open && dayManager.Phase != GamePhase.Closing) return;

            foreach (MoldWatch w in molds) Watch(w, Time.deltaTime);
            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f) return;
            checkTimer = CheckInterval;
            breads.RemoveAll(b => b.bread == null);

            if (CanSay(Priority.Urgent) && Urgent()) return;
            if (CanSay(Priority.Now) && Nudge()) return;
            if (!CanSay(Priority.Info) || Change() || Serve() || Store()) return;
            BakeMore();
        }

        // 하던 말이 없거나 덜 급하면 할 수 있음. Info는 쉬는 시간도 지나야
        private bool CanSay(Priority p)
        {
            float since = Time.time - saidAt;
            if (p == Priority.Info) return since >= settings.showSeconds + settings.gapSeconds;
            return Current == null || (p > priority && since >= MinShow);
        }

        private static void Watch(MoldWatch w, float dt)
        {
            if (!BakeTimer.TryGet(w.mold, out BakeTimer t) || t.Action != w.action)
            {
                w.action = t.Action;
                w.nowSeconds = 0f;
                w.nudged = w.warned = false;
            }
            if (t.Stage == BakeStage.Now) w.nowSeconds += dt;
        }

        // 타기 직전인 틀, 지친 손님
        private bool Urgent()
        {
            foreach (MoldWatch w in molds)
            {
                if (w.warned || !BakeTimer.TryGet(w.mold, out BakeTimer t) || t.Stage != BakeStage.Late) continue;
                w.warned = w.nudged = true;
                Say($"{w.name} 타겠어요!\n얼른 {(t.Action == BakeAction.Flip ? "뒤집어요" : "꺼내요")}", Priority.Urgent);
                return true;
            }
            for (int i = 0; i < spawner.SeatCount; i++)
            {
                Customer c = spawner.GetCustomerAt(i);
                if (c == null || c.State != CustomerState.Waiting || c.Patience > settings.urgentPatience || !told.Add(c)) continue;
                Say($"{SeatName(i)} 손님이 지쳤어요!\n{OrderLeft(c.Order)} 남았어요", Priority.Urgent);
                return true;
            }
            return false;
        }

        private bool Nudge()
        {
            foreach (MoldWatch w in molds)
            {
                if (w.nudged || w.nowSeconds < settings.moldNudgeAfter || !BakeTimer.TryGet(w.mold, out BakeTimer t) || t.Stage != BakeStage.Now) continue;
                w.nudged = true;
                Say(t.Action == BakeAction.Flip ? $"{w.name},\n지금 뒤집어요!" : $"{w.name},\n다 익었어요. 꺼내요!", Priority.Now);
                return true;
            }
            return false;
        }

        private bool Change()
        {
            foreach (Money m in moneyDropper.OnCounter)
            {
                if (m == null || !m.NeedsChange || m.IsMakingChange) continue;
                if (!changeSince.TryGetValue(m, out float at) || Time.time - at < settings.changeAfter || !told.Add(m)) continue;
                Say($"큰돈을 냈어요. 눌러서\n거스름돈 {m.ChangeDue:N0}원을 줘요", Priority.Info);
                return true;
            }
            return false;
        }

        // 바로 건넬 수 있는 붕어빵
        private bool Serve()
        {
            if (Time.time < nextServe) return false;
            foreach ((Bungeoppang b, float since) in breads)
            {
                if (b.IsHeld || Time.time - since < settings.serveAfter) continue;
                int seat = SeatWanting(b);
                if (seat < 0) continue;
                nextServe = Time.time + settings.repeatSeconds;
                Say($"{SeatName(seat)} 손님에게\n{GameUISettings.FillingName(b.Filling)} 붕어빵을 건네요", Priority.Info);
                return true;
            }
            return false;
        }

        // 줄 손님이 없는데 밖에서 식는 붕어빵
        private bool Store()
        {
            if (Time.time < nextStore || warmer == null || warmer.IsFull) return false;
            foreach ((Bungeoppang b, _) in breads)
            {
                if (b.IsHeld || b.InWarmer || b.IsCold || b.Temperature > settings.coldWarnAt || !IsGood(b) || SeatWanting(b) >= 0) continue;
                nextStore = Time.time + settings.repeatSeconds;
                Say("붕어빵이 식고 있어요.\n보온통에 넣어 둬요", Priority.Info);
                return true;
            }
            return false;
        }

        // 주문보다 모자란 속 (가지고 있는 것 + 굽고 있는 것을 뺀 나머지)
        private void BakeMore()
        {
            if (Time.time < nextBake || dayManager.Phase != GamePhase.Open) return;
            bool hasEmpty = false;
            int undecided = 0; // 반죽만 부어서 속이 아직 없는 틀
            foreach (MoldWatch w in molds)
            {
                bool machineWaits = machine != null && machine.Mold == w.mold && machine.NeedsFilling; // 속만 넣으면 됨
                if (w.mold.State == MoldState.Empty || machineWaits) hasEmpty = true;
                else if (w.mold.Filling == FillingType.None) undecided++;
            }
            if (!hasEmpty) return;

            FillingType most = FillingType.None;
            int mostLack = 0, total = 0;
            foreach (FillingType f in Order.AllFillings)
            {
                int lack = 0;
                for (int i = 0; i < spawner.SeatCount; i++)
                {
                    Customer c = spawner.GetCustomerAt(i);
                    if (c != null && c.State == CustomerState.Waiting) lack += c.Order.Remaining(f);
                }
                foreach ((Bungeoppang b, _) in breads)
                {
                    if (b.Filling == f && IsGood(b)) lack--;
                }
                foreach (MoldWatch w in molds)
                {
                    if (w.mold.State != MoldState.Empty && w.mold.Filling == f) lack--;
                }
                if (lack <= 0) continue;
                total += lack;
                if (lack <= mostLack) continue;
                most = f;
                mostLack = lack;
            }
            if (total <= undecided) return;
            nextBake = Time.time + settings.repeatSeconds;
            Say($"{GameUISettings.FillingName(most)} 붕어빵이\n{mostLack}개 더 필요해요", Priority.Info);
        }

        private void Say(string text, Priority p)
        {
            if (!settings.helperEnabled || !settings.talk) return;
            Current = text;
            priority = p;
            saidAt = Time.time;
            Said?.Invoke(text, p == Priority.Urgent);
        }

        // ---- 읽기 ----
        private string NameOf(Mold mold)
        {
            foreach (MoldWatch w in molds)
            {
                if (w.mold == mold) return w.name;
            }
            return "틀";
        }

        private bool IsGood(Bungeoppang b) => moldSettings != null && spawner.Settings.QualityOf(b, moldSettings, SpecialRequest.None) != BreadQuality.Bad;

        // 이 붕어빵을 주면 좋은 손님 자리 (가장 급한 손님). 없으면 -1
        private int SeatWanting(Bungeoppang b)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < spawner.SeatCount; i++)
            {
                Customer c = spawner.GetCustomerAt(i);
                if (c == null || c.State != CustomerState.Waiting || c.Order.Remaining(b.Filling) <= 0 || c.Patience >= least) continue;
                bool wants = c.Request != SpecialRequest.None
                    ? c.Settings.MeetsRequest(c.Request, b, moldSettings)
                    : c.IsPicky ? c.Settings.PickyAccepts(b, moldSettings) : IsGood(b);
                if (!wants) continue;
                best = i;
                least = c.Patience;
            }
            return best;
        }

        private static string OrderLeft(Order order)
        {
            var parts = new List<string>();
            foreach (FillingType f in Order.AllFillings)
            {
                if (order.Remaining(f) > 0) parts.Add($"{GameUISettings.FillingName(f)} {order.Remaining(f)}개");
            }
            return string.Join(", ", parts);
        }

        // 자리는 왼쪽부터 (CustomerSpawner.seats 순서)
        private string SeatName(int seat) =>
            seat == 0 ? "왼쪽" : seat == spawner.SeatCount - 1 ? "오른쪽" : "가운데";

        private static string MoldName(int index, int count)
        {
            bool left = index < (count + 1) / 2;
            int n = left ? index : count - 1 - index;
            string side = left ? "왼쪽" : "오른쪽";
            return n == 0 ? $"맨 {side} 틀" : n == 1 ? $"{side} 두 번째 틀" : $"{side} {n + 1}번째 틀";
        }
    }
}
