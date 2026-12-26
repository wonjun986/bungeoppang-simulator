using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 오늘의 도전: 하루가 시작될 때 할 일 하나를 정하고, 단계(별 1~3개)를 채울 때마다 저금과 평판을 줌.
    /// 목표 매출을 채운 뒤에도 할 일이 남게. 못 채워도 벌은 없음.
    /// - 첫날은 정해진 것, 둘째 날부터는 아직 안 나온 것 중에서 무작위
    /// - 저금은 바로 HomeShop에 넣고(마지막 날은 쓸 데가 없어서 없음), 평판은 Reputation이 StarEarned를 듣고 더함
    /// - 화면은 UI(ChallengeView)가 읽어서 그림
    /// 수치·문장은 ChallengeSettings
    /// </summary>
    [DefaultExecutionOrder(-50)] // DayStarted를 화면보다 먼저 들어서, 시작 알림에 오늘 도전이 나오게
    public class DailyChallenge : MonoBehaviour, ISaved
    {
        [SerializeField] private ChallengeSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private FlipCombo combo;
        [SerializeField] private ChangeMaker changeMaker;
        [Tooltip("별마다 받는 저금을 넣을 곳 (없으면 평판만)")]
        [SerializeField] private HomeShop shop;

        private readonly HashSet<ChallengeKind> used = new HashSet<ChallengeKind>();
        private Mold[] molds = new Mold[0];
        private int[] steps = new int[0];

        /// <summary>오늘의 도전 (없으면 null)</summary>
        public ChallengeGoal Today { get; private set; }
        /// <summary>지금까지 센 수. 콤보·이어 굽기는 끊기면 0으로</summary>
        public int Progress { get; private set; }
        /// <summary>오늘 받은 별</summary>
        public int Stars { get; private set; }
        /// <summary>오늘 받을 수 있는 별</summary>
        public int StarCount => steps.Length;
        public bool IsDone => Today != null && Stars >= StarCount;
        /// <summary>다음 별에 필요한 수 (다 받았으면 마지막 별의 수)</summary>
        public int NextGoal => StarCount == 0 ? 0 : steps[Mathf.Min(Stars, StarCount - 1)];
        /// <summary>오늘 도전으로 받은 저금</summary>
        public int EarnedToday { get; private set; }
        /// <summary>게임 내내 받은 별 / 받을 수 있었던 별 (오늘까지)</summary>
        public int TotalStars { get; private set; }
        public int TotalStarCount { get; private set; }

        /// <summary>센 수가 바뀜</summary>
        public event Action<DailyChallenge> ProgressChanged;
        /// <summary>별을 받음 (이 도전, 몇 번째 별, 받은 저금. 마지막 날은 0)</summary>
        public event Action<DailyChallenge, int, int> StarEarned;

        /// <summary>step번째 별(1부터)의 할 일 ("딱 좋은 붕어빵 6개 굽기")</summary>
        public string TaskText(int step) => Today == null || step < 1 || step > StarCount ? "" : string.Format(Today.task, steps[step - 1]);

        private void Awake()
        {
            if (settings == null || dayManager == null || spawner == null || combo == null || changeMaker == null)
            {
                Debug.LogError($"[DailyChallenge] {name}: 설정·DayManager·CustomerSpawner·FlipCombo·ChangeMaker 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }
            molds = FindObjectsByType<Mold>(FindObjectsInactive.Exclude);
        }

        private void OnEnable()
        {
            if (settings == null || dayManager == null || spawner == null || combo == null || changeMaker == null) return;
            dayManager.DayStarted += OnDayStarted;
            spawner.CustomerLeft += OnCustomerLeft;
            combo.PerfectFlip += OnPerfectFlip;
            combo.Broken += OnComboBroken;
            changeMaker.Finished += OnChangeFinished;
            foreach (Mold m in molds) m.TakenOut += OnTakenOut;
        }

        private void OnDisable()
        {
            if (dayManager != null) dayManager.DayStarted -= OnDayStarted;
            if (spawner != null) spawner.CustomerLeft -= OnCustomerLeft;
            if (combo != null)
            {
                combo.PerfectFlip -= OnPerfectFlip;
                combo.Broken -= OnComboBroken;
            }
            if (changeMaker != null) changeMaker.Finished -= OnChangeFinished;
            foreach (Mold m in molds)
            {
                if (m != null) m.TakenOut -= OnTakenOut;
            }
        }

        // ---- 고르기 ----
        private void OnDayStarted(int day, int target)
        {
            Progress = 0;
            Stars = 0;
            EarnedToday = 0;
            Today = settings.challengeEnabled ? Pick(day) : null;
            steps = Today != null ? Today.StepsFor(dayManager.IsDemo) : new int[0];
            TotalStarCount += StarCount;
            if (Today != null) used.Add(Today.kind);
            ProgressChanged?.Invoke(this);
        }

        private ChallengeGoal Pick(int day)
        {
            if (day == 1)
            {
                ChallengeGoal first = settings.GoalOf(settings.firstDay);
                if (first != null && CanUse(first, day)) return first;
            }
            List<ChallengeGoal> fresh = Choices(day);
            if (fresh.Count == 0)
            {
                used.Clear(); // 다 나왔으면 처음부터. 어제 것(Today는 아직 어제 것)만 빼고
                if (Today != null) used.Add(Today.kind);
                fresh = Choices(day);
                if (fresh.Count == 0)
                {
                    used.Clear();
                    fresh = Choices(day);
                }
            }
            return fresh.Count > 0 ? fresh[dayManager.Roll(fresh.Count, 1)] : null;
        }

        private List<ChallengeGoal> Choices(int day)
        {
            var list = new List<ChallengeGoal>();
            foreach (ChallengeGoal g in settings.goals)
            {
                if (CanUse(g, day) && !used.Contains(g.kind)) list.Add(g);
            }
            return list;
        }

        private bool CanUse(ChallengeGoal g, int day)
        {
            int[] s = g.StepsFor(dayManager.IsDemo);
            return s != null && s.Length > 0 && day >= g.fromDay;
        }

        // ---- 저장 ----
        void ISaved.Save(SaveData d)
        {
            d.challenge = Today != null ? Today.kind.ToString() : "";
            d.challengeProgress = Progress;
            d.challengeStars = Stars;
            d.challengeEarned = EarnedToday;
            d.totalStars = TotalStars;
            d.totalStarCount = TotalStarCount;
            foreach (ChallengeKind k in used) d.challengesDone.Add(k.ToString());
        }

        void ISaved.Load(SaveData d)
        {
            Today = Enum.TryParse(d.challenge, out ChallengeKind kind) ? settings.GoalOf(kind) : null;
            steps = Today != null ? Today.StepsFor(false) : new int[0];
            Progress = d.challengeProgress;
            Stars = Mathf.Clamp(d.challengeStars, 0, StarCount);
            EarnedToday = d.challengeEarned;
            TotalStars = d.totalStars;
            TotalStarCount = d.totalStarCount;
            used.Clear();
            foreach (string name in d.challengesDone)
            {
                if (Enum.TryParse(name, out ChallengeKind done)) used.Add(done);
            }
        }

        // ---- 세기 ----
        private void OnTakenOut(Mold m, BungeoppangData data, Bungeoppang b)
        {
            CookLevel front = m.Settings.GetCookLevel(data.frontDoneness), back = m.Settings.GetCookLevel(data.backDoneness);
            if (Is(ChallengeKind.PerfectBread) && !data.overflowed && front == CookLevel.Perfect && back == CookLevel.Perfect) SetProgress(Progress + 1);
            else if (Is(ChallengeKind.Golden) && data.golden) SetProgress(Progress + 1);
            else if (Is(ChallengeKind.NoBurn))
            {
                if (front == CookLevel.Burnt || back == CookLevel.Burnt) SetProgress(0);
                else if (front != CookLevel.Undercooked && back != CookLevel.Undercooked) SetProgress(Progress + 1); // 덜 익은 것은 안 셈 (바로 꺼내서 채우지 못하게)
            }
        }

        private void OnPerfectFlip(Mold m, int count, int bonus)
        {
            if (Is(ChallengeKind.Combo)) SetProgress(count);
        }

        private void OnComboBroken(Mold m, int lost)
        {
            if (Is(ChallengeKind.Combo)) SetProgress(0);
        }

        private void OnCustomerLeft(Customer c, CustomerResult r)
        {
            if (Is(ChallengeKind.HappyCustomers) && r != null && r.completed && !r.dismissed) SetProgress(Progress + 1);
        }

        private void OnChangeFinished(Money money, int due, int given)
        {
            if (Is(ChallengeKind.ExactChange) && given == due) SetProgress(Progress + 1);
        }

        private bool Is(ChallengeKind kind) => Today != null && Today.kind == kind &&
                                               (dayManager.Phase == GamePhase.Open || dayManager.Phase == GamePhase.Closing);

        private void SetProgress(int value)
        {
            if (value == Progress) return;
            Progress = value;
            ProgressChanged?.Invoke(this);
            while (Stars < StarCount && Progress >= steps[Stars])
            {
                Stars++;
                TotalStars++;
                bool canSave = shop != null && shop.Enabled && dayManager.HasHome && !dayManager.IsFinalDay; // 마지막 날은 저금을 쓸 데가 없음
                int reward = canSave ? settings.RewardFor(Stars, dayManager.IsDemo) : 0;
                if (reward > 0) shop.AddSavings(reward);
                EarnedToday += reward;
                StarEarned?.Invoke(this, Stars, reward);
            }
        }
    }
}
