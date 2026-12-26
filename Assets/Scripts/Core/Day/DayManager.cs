using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 하루 진행: 영업(3분) → 마감(새 손님 없음, 남은 손님 대기, 돈 챙길 시간) → 집에 가기 → 결과 → 집에서 쉬기 → 다음 날 / 엔딩.
    /// 모드는 셋: 5일 장사(StartNextDay), 시연(StartDemo), 계속 장사(StartEndless: 목표·폐업·마지막 날이 없고 자릿세만 냄, StallRent).
    /// 5일 장사와 시연은 날마다 목표 매출을 못 채우면 폐업(Bankrupt), 마지막 날까지 채우면 클리어(Cleared).
    /// 결과 화면·엔딩 화면은 UI가 이벤트를 받아 표시. 하루 결과 뒤에 업그레이드를 고르면(UpgradeManager.Choose → FinishResult)
    /// 집에서 쉬다가(AtHome) 이불을 누르면 다음 날. 다시 하기는 RestartGame.
    /// 집(HomeTrip)이 없으면(HasHome = false) 마감 → 결과 → 바로 다음 날 (T06 때와 같음). 엔딩은 집에 안 가고 바로 나옴.
    /// </summary>
    public class DayManager : MonoBehaviour, ISaved
    {
        [SerializeField] private DaySettings settings;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private MoneyBox moneyBox;
        [SerializeField] private MoneyDropper moneyDropper;
        [SerializeField] private InteractionController input;
        [Tooltip("계속 장사 모드 수치 (없으면 그 모드를 못 시작함)")]
        [SerializeField] private EndlessSettings endless;

        private float graceTimer;
        private int happyToday;
        private int angryToday;

        public DaySettings Settings => settings;
        public GamePhase Phase { get; private set; } = GamePhase.NotStarted;
        /// <summary>1부터 셈. 시작 전이면 0</summary>
        public int Day { get; private set; }
        /// <summary>장사하는 날 수. 계속 장사는 끝이 없어서 0</summary>
        public int DayCount => settings != null && !IsEndless ? settings.DayCountFor(IsDemo) : 0;
        /// <summary>오늘이 마지막 날 (계속 장사는 마지막 날이 없음)</summary>
        public bool IsFinalDay => !IsEndless && Day >= DayCount;
        /// <summary>시연 모드 (짧은 하루·적은 날·낮은 목표). StartDemo로 켜고, 다시 하기(씬 다시 불러오기)하면 꺼짐</summary>
        public bool IsDemo { get; private set; }
        /// <summary>계속 장사 모드 (날짜 제한 없음, 목표 매출 대신 자릿세). StartEndless로 켜고, 씬을 다시 불러오면 꺼짐</summary>
        public bool IsEndless { get; private set; }
        /// <summary>계속 장사 모드 수치 (없으면 null)</summary>
        public EndlessSettings Endless => endless;
        /// <summary>이번 계속 장사의 번호 (날씨처럼 미리 정해지는 무작위가 이 게임 동안 그대로이게)</summary>
        public int Seed { get; private set; }
        /// <summary>하루 장사 시간 (초, 시연 모드면 짧음)</summary>
        public float DayLengthSeconds => settings != null ? settings.DayLength(IsDemo) : 0f;
        /// <summary>영업 남은 시간 (초). 마감 이후 0</summary>
        public float TimeRemaining { get; private set; }
        /// <summary>영업 남은 시간 비율 1 → 0</summary>
        public float TimeRemaining01 => DayLengthSeconds > 0f ? TimeRemaining / DayLengthSeconds : 0f;
        public int TodaySales => moneyBox != null ? moneyBox.Total : 0;
        public int TodayTarget => TargetFor(Day);
        /// <summary>1부터 세는 날의 목표 매출 (시연 모드 반영). 계속 장사는 목표가 없어서 0</summary>
        public int TargetFor(int day) => settings != null && !IsEndless ? settings.TargetFor(day, IsDemo) : 0;
        /// <summary>true면 업그레이드를 고를 때까지 다음 날을 시작하지 않음 (UpgradeManager가 켜고 끔)</summary>
        public bool WaitingForUpgrade { get; set; }
        /// <summary>true면 장사 뒤 집에 가서 결과를 보고, 이불을 눌러야 다음 날 (HomeTrip이 켜고 끔)</summary>
        public bool HasHome { get; set; }
        /// <summary>가장 최근에 끝난 날의 결과 (없으면 null)</summary>
        public DayResult LastResult { get; private set; }

        /// <summary>(이전 단계, 새 단계)</summary>
        public event Action<GamePhase, GamePhase> PhaseChanged;
        /// <summary>(몇 일차, 목표 매출)</summary>
        public event Action<int, int> DayStarted;
        /// <summary>영업 시간이 끝나 마감 시작 (새 손님 안 옴)</summary>
        public event Action<int> ClosingStarted;
        /// <summary>하루 결과가 나옴 (통과·실패 모두). 집이 있고 통과한 날은 집에 도착했을 때. 그다음 GameCleared나 GameOver가 올 수 있음</summary>
        public event Action<DayResult> DayEnded;
        public event Action<DayResult> GameCleared;
        public event Action<DayResult> GameOver;

        private void Awake()
        {
            if (settings == null || spawner == null || moneyBox == null || moneyDropper == null || input == null)
            {
                Debug.LogError($"[DayManager] {name}: 설정·스포너·돈통·MoneyDropper·입력 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (spawner != null) spawner.CustomerLeft += OnCustomerLeft;
        }

        private void OnDisable()
        {
            if (spawner != null) spawner.CustomerLeft -= OnCustomerLeft;
        }

        private void Start()
        {
            if (!enabled) return;
            spawner.StopSpawning();
            input.InputEnabled = false;
            if (settings.autoStartFirstDay) StartNextDay();
        }

        private void Update()
        {
            if (Phase == GamePhase.Open)
            {
                TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
                if (TimeRemaining <= 0f) BeginClosing();
            }
            else if (Phase == GamePhase.Closing)
            {
                if (spawner.ActiveCount > 0) return; // 남은 손님 대기

                // 손님이 다 떠나면 가판대 돈을 챙길 시간을 줌. 다 챙기면 바로 끝
                bool moneyLeft = moneyDropper.OnCounter.Count > 0 || moneyDropper.InFlightCount > 0;
                graceTimer -= Time.deltaTime;
                if (!moneyLeft || graceTimer <= 0f) EndDay();
            }
        }

        // ---- UI가 부르는 것 ----
        /// <summary>다음 날 시작 (1일차 시작 포함). 시작 전, 하루 결과 화면, 집에서 쉬는 중일 때만 가능</summary>
        [ContextMenu("다음 날 시작")]
        public bool StartNextDay()
        {
            if (!enabled || (Phase != GamePhase.NotStarted && Phase != GamePhase.DayResult && Phase != GamePhase.AtHome)) return false;
            if (WaitingForUpgrade) return false; // 업그레이드를 먼저 고르기 (UpgradeManager.Choose)

            Day++;
            happyToday = 0;
            angryToday = 0;
            moneyBox.ResetTotal();
            TimeRemaining = DayLengthSeconds;
            input.InputEnabled = true;
            spawner.StartSpawning(Day);
            SetPhase(GamePhase.Open);
            DayStarted?.Invoke(Day, TodayTarget);
            return true;
        }

        /// <summary>집에 도착함 → 하루 결과 (HomeTrip이 부름)</summary>
        public bool ArriveHome()
        {
            if (!enabled || Phase != GamePhase.GoingHome) return false;
            ShowDayResult();
            return true;
        }

        /// <summary>하루 결과를 다 봄 (업그레이드를 골랐거나 고를 게 없음) → 집에서 쉬기. 집이 없으면 바로 다음 날</summary>
        public bool FinishResult()
        {
            if (!enabled || Phase != GamePhase.DayResult || WaitingForUpgrade) return false;
            if (!HasHome) return StartNextDay();
            SetPhase(GamePhase.AtHome);
            return true;
        }

        /// <summary>시연 모드로 1일차 시작 (타이틀에서만)</summary>
        public bool StartDemo()
        {
            if (!enabled || Phase != GamePhase.NotStarted) return false;
            IsDemo = true;
            return StartNextDay();
        }

        /// <summary>계속 장사 모드로 1일차 시작 (타이틀에서만)</summary>
        public bool StartEndless()
        {
            if (!enabled || Phase != GamePhase.NotStarted || endless == null) return false;
            IsEndless = true;
            Seed = UnityEngine.Random.Range(1, int.MaxValue);
            return StartNextDay();
        }

        /// <summary>0 ~ count-1 중 하나. 계속 장사는 같은 날 같은 뽑기(salt)면 늘 같은 답 (저장하고 다시 해도 카드·도전이 안 바뀌게), 다른 모드는 그냥 무작위</summary>
        public int Roll(int count, int salt) =>
            count <= 1 ? 0 : IsEndless ? Mathf.Min(count - 1, (int)(EndlessSettings.Roll(Seed, Day, salt) * count)) : UnityEngine.Random.Range(0, count);

        // ---- 저장 (GameSave) ----
        void ISaved.Save(SaveData d)
        {
            d.day = Day;
            d.seed = Seed;
            d.lastResult = LastResult;
        }

        void ISaved.Load(SaveData d)
        {
            IsEndless = true;
            Day = d.day;
            Seed = d.seed;
            LastResult = d.lastResult;
        }

        /// <summary>저장한 곳부터: 타이틀에서 바로 집에 도착하는 때(GoingHome)나 집에서 쉬는 때(AtHome)로 (HomeTrip.Resume이 부름)</summary>
        internal bool ResumeAt(GamePhase phase)
        {
            if (!enabled || Phase != GamePhase.NotStarted || (phase != GamePhase.GoingHome && phase != GamePhase.AtHome)) return false;
            SetPhase(phase);
            return true;
        }

        /// <summary>처음부터 다시 (엔딩 화면의 다시 하기). 씬을 다시 불러옴</summary>
        public void RestartGame()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>남은 영업 시간을 0으로 (테스트·시연용: Inspector 우클릭 메뉴)</summary>
        [ContextMenu("영업 시간 바로 끝내기")]
        public void SkipToClosing()
        {
            if (Phase == GamePhase.Open) TimeRemaining = 0f;
        }

        // ---- 진행 ----
        private void BeginClosing()
        {
            TimeRemaining = 0f;
            graceTimer = settings.moneyGraceSeconds;
            spawner.StopSpawning();
            SetPhase(GamePhase.Closing);
            ClosingStarted?.Invoke(Day);
        }

        private void EndDay()
        {
            input.CancelInteraction();
            input.InputEnabled = false;

            int lost = moneyDropper.ClearUncollected();
            ClearStall();

            int sales = moneyBox.Total;
            int target = TodayTarget;
            var result = new DayResult
            {
                day = Day,
                sales = sales,
                target = target,
                passed = IsEndless || sales >= target,
                isFinalDay = IsFinalDay,
                uncollectedLost = lost,
                happyCustomers = happyToday,
                angryCustomers = angryToday
            };
            LastResult = result;

            if (!result.passed)
            {
                SetPhase(GamePhase.Bankrupt);
                DayEnded?.Invoke(result);
                GameOver?.Invoke(result);
            }
            else if (result.isFinalDay)
            {
                SetPhase(GamePhase.Cleared);
                DayEnded?.Invoke(result);
                GameCleared?.Invoke(result);
            }
            else if (HasHome) SetPhase(GamePhase.GoingHome); // 결과는 집에 도착하면 (ArriveHome)
            else ShowDayResult();
        }

        private void ShowDayResult()
        {
            SetPhase(GamePhase.DayResult);
            DayEnded?.Invoke(LastResult);
        }

        /// <summary>틀은 빈 틀로, 보온통·가판대의 붕어빵은 모두 없앰</summary>
        private void ClearStall()
        {
            foreach (Mold m in FindObjectsByType<Mold>(FindObjectsInactive.Exclude)) m.Clear();
            foreach (Warmer w in FindObjectsByType<Warmer>(FindObjectsInactive.Exclude)) w.ClearAll();
            foreach (Bungeoppang b in FindObjectsByType<Bungeoppang>(FindObjectsInactive.Exclude)) Destroy(b.gameObject);
        }

        private void OnCustomerLeft(Customer c, CustomerResult r)
        {
            if (r == null || r.dismissed) return; // 발표자가 보낸 손님은 안 셈
            if (r.completed) happyToday++;
            else angryToday++;
        }

        private void SetPhase(GamePhase next)
        {
            if (Phase == next) return;
            GamePhase prev = Phase;
            Phase = next;
            PhaseChanged?.Invoke(prev, next);
        }
    }
}
