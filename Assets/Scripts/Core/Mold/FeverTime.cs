using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 피버 타임: 뒤집기 콤보를 정해진 수만큼 이을 때마다 몇 초 동안, 딱 좋게 구워 꺼낸 붕어빵이 모두 황금이 됨.
    /// - 콤보가 끊겨도 이미 시작한 피버는 끝까지 감. 다음 피버는 콤보를 다시 그만큼 이어야 함
    /// - 피버 중에 이은 콤보도 다음 피버에 셈. 마감 중에도 남은 시간은 그대로 감
    /// 황금 확률은 GameModifiers.GoldenChance로 올리고 Mold가 읽음. 화면·소리·반짝임은 FeverStarted / FeverEnded를 듣거나 IsFever를 읽음.
    /// 수치는 MoldSettings(피버 타임 칸)
    /// </summary>
    public class FeverTime : MonoBehaviour
    {
        [SerializeField] private MoldSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private FlipCombo combo;

        private int since; // 지난 피버(또는 콤보가 끊긴 때)부터 이은 수

        public bool IsFever => TimeLeft > 0f;
        /// <summary>남은 시간 (초, 피버가 아니면 0)</summary>
        public float TimeLeft { get; private set; }
        public float TimeLeft01 => settings != null && settings.feverSeconds > 0f ? Mathf.Clamp01(TimeLeft / settings.feverSeconds) : 0f;
        /// <summary>피버까지 필요한 콤보 (시연 모드는 적게)</summary>
        public int Needed => settings == null ? 0 : Mathf.Max(1, dayManager != null && dayManager.IsDemo ? settings.demoFeverCombo : settings.feverCombo);
        /// <summary>다음 피버까지 남은 콤보 수</summary>
        public int ComboLeft => Mathf.Max(0, Needed - since);
        public bool Enabled => isActiveAndEnabled && settings != null && settings.feverEnabled && settings.comboEnabled && settings.goldenEnabled;
        /// <summary>오늘 피버 횟수</summary>
        public int CountToday { get; private set; }
        public float Seconds => settings != null ? settings.feverSeconds : 0f;

        public event Action FeverStarted;
        public event Action FeverEnded;

        private void Awake()
        {
            if (settings == null || dayManager == null || combo == null)
            {
                Debug.LogError($"[FeverTime] {name}: MoldSettings·DayManager·FlipCombo 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (settings == null || dayManager == null || combo == null) return;
            dayManager.DayStarted += OnDayStarted;
            dayManager.PhaseChanged += OnPhaseChanged;
            combo.PerfectFlip += OnPerfectFlip;
            combo.Broken += OnBroken;
        }

        private void OnDisable()
        {
            if (dayManager != null)
            {
                dayManager.DayStarted -= OnDayStarted;
                dayManager.PhaseChanged -= OnPhaseChanged;
            }
            if (combo != null)
            {
                combo.PerfectFlip -= OnPerfectFlip;
                combo.Broken -= OnBroken;
            }
            End();
        }

        private void Update()
        {
            if (!IsFever) return;
            TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
            if (!IsFever) Finish();
        }

        private void OnDayStarted(int day, int target)
        {
            End();
            since = 0;
            CountToday = 0;
        }

        private void OnPerfectFlip(Mold m, int count, int bonus)
        {
            if (!Enabled) return;
            since = count == 1 ? 1 : since + 1; // 콤보가 1에서 끊기면 Broken이 안 와서 여기서 다시 셈
            if (since < Needed) return;
            since = 0;
            bool again = IsFever; // 이미 피버면 시간만 다시 채움
            TimeLeft = Mathf.Max(0.1f, settings.feverSeconds);
            GameModifiers.GoldenChance = settings.feverGoldenChance;
            CountToday++;
            if (!again) FeverStarted?.Invoke();
        }

        private void OnBroken(Mold m, int lost) => since = 0;

        private void OnPhaseChanged(GamePhase before, GamePhase phase)
        {
            if (phase != GamePhase.Open && phase != GamePhase.Closing) End(); // 장사가 끝나면 같이 끝남
        }

        private void End()
        {
            if (!IsFever) return;
            TimeLeft = 0f;
            Finish();
        }

        private void Finish()
        {
            GameModifiers.GoldenChance = 0f;
            FeverEnded?.Invoke();
        }
    }
}
