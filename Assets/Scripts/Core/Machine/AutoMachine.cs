using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 자동 기계 (포장마차 강화의 최종 단계, 황금 틀을 갖추면 열림). 틀 하나를 맡아서 단계만큼 대신 함.
    /// - 1단계: 빈 틀에 반죽을 붓고, 속을 넣으면 위 반죽까지 부어 굽기 시작
    /// - 2단계: + 딱 좋을 때 뒤집기 (콤보에는 안 셈)
    /// - 3단계: + 다 익으면 꺼내서 보온통에 넣기 (꽉 찼으면 틀 옆 가판대에)
    /// 속 넣기와 서빙은 플레이어 몫. 틀의 규칙(Mold)을 그대로 부르기만 하고, 플레이어가 먼저 해도 됨.
    /// 언제 할지는 BakeTimer(틀 위 타이머와 같은 계산), 수치는 StallUpgradeSettings. 움직임은 AutoMachineView.
    /// </summary>
    public class AutoMachine : MonoBehaviour
    {
        [SerializeField] private StallUpgradeSettings settings;
        [SerializeField] private StallWorkshop workshop;
        [SerializeField] private DayManager dayManager;
        [Tooltip("맡은 틀")]
        [SerializeField] private Mold mold;
        [SerializeField] private Warmer warmer;
        [Tooltip("보온통이 꽉 찼을 때 내려놓는 곳 (가판대 위, 틀 기준)")]
        [SerializeField] private Vector3 counterSpot = new Vector3(0.7f, 0.08f, -0.75f);

        private bool pouring;   // 내가 붓는 중 (플레이어가 붓는 것은 안 건드림)
        private float wait;     // 다음 일을 하기 전 잠깐 쉬는 시간
        private MoldState lastState;
        private Collider[] carriedColliders;
        private Vector3 carryFrom, carryTo;
        private float carryTimer;

        public Mold Mold => mold;
        /// <summary>강화 단계 (0 = 아직 없음)</summary>
        public int Level => workshop != null ? workshop.LevelOf(StallPart.Machine) : 0;
        /// <summary>지금 일하는 때 (기계가 있고 장사 중)</summary>
        public bool IsWorking => isActiveAndEnabled && Level > 0 &&
                                 (dayManager.Phase == GamePhase.Open || dayManager.Phase == GamePhase.Closing);
        public bool IsPouring => pouring && mold.IsPouring;
        /// <summary>반죽을 붓고 플레이어가 속을 넣기를 기다리는 중</summary>
        public bool NeedsFilling => IsWorking && !mold.IsPouring && mold.State == MoldState.BatterBottom;
        /// <summary>옮기는 중인 붕어빵 (없으면 null)</summary>
        public Bungeoppang Carried { get; private set; }
        /// <summary>옮기는 곳이 보온통인지 (아니면 가판대)</summary>
        public bool CarryingToWarmer { get; private set; }

        /// <summary>기계가 뒤집음</summary>
        public event Action Flipped;
        /// <summary>(붕어빵, 보온통에 넣었으면 true) 옮기기를 끝냄</summary>
        public event Action<Bungeoppang, bool> Stored;

        /// <summary>이 틀의 이 일을 기계가 대신 해 주는지 (타이머 표시용)</summary>
        public bool Handles(Mold m, BakeAction action) => m == mold && IsWorking && Level >= (action == BakeAction.Flip ? 2 : 3);

        private void Awake()
        {
            if (settings == null || workshop == null || dayManager == null || mold == null || warmer == null)
            {
                Debug.LogError($"[AutoMachine] {name}: 설정·강화·DayManager·틀·보온통 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            TickCarry(Time.deltaTime);
            if (!IsWorking)
            {
                StopPour();
                return;
            }
            if (pouring)
            {
                TickPour();
                return;
            }
            if (mold.State != lastState)
            {
                lastState = mold.State;
                wait = lastState == MoldState.Empty ? settings.machineRestartDelay : settings.machineReactDelay;
            }

            switch (mold.State)
            {
                case MoldState.Empty:
                    // 마감 뒤에는 새로 안 만듦
                    if (dayManager.Phase == GamePhase.Open && Carried == null && Ready()) StartPour();
                    break;
                case MoldState.Filled:
                    if (Ready()) StartPour();
                    break;
                case MoldState.Baking:
                case MoldState.Done:
                    Bake();
                    break;
            }
        }

        private bool Ready()
        {
            wait -= Time.deltaTime;
            return wait <= 0f;
        }

        // ---- 붓기 ----
        private void StartPour() => pouring = mold.BeginPour();

        private void TickPour()
        {
            if (!mold.IsPouring) // 하루 정리 등으로 멈춤
            {
                pouring = false;
                return;
            }
            float target = mold.State == MoldState.BatterTop ? settings.machineTotalBatter : settings.machineBottomBatter;
            if (mold.BatterAmount >= target) StopPour();
        }

        private void StopPour()
        {
            if (!pouring) return;
            pouring = false;
            mold.EndPour();
        }

        // ---- 뒤집기·꺼내기 ----
        private void Bake()
        {
            if (!BakeTimer.TryGet(mold, out BakeTimer t) || t.Stage == BakeStage.Wait || !Handles(mold, t.Action))
            {
                wait = settings.machineReactDelay;
                return;
            }
            if (!Ready()) return;
            wait = settings.machineReactDelay;
            if (t.Action == BakeAction.Flip)
            {
                if (mold.Flip(byMachine: true)) Flipped?.Invoke();
            }
            else if (Carried == null) TakeOut(t.Stage != BakeStage.Burnt);
        }

        private void TakeOut(bool good)
        {
            Vector3 from = mold.transform.position + Vector3.up * 0.3f;
            Bungeoppang b = mold.TakeOut();
            if (b == null) return;
            Carried = b;
            CarryingToWarmer = good && !warmer.IsFull;
            carryFrom = from;
            carryTo = CarryingToWarmer ? warmer.transform.position + Vector3.up * 0.55f : CounterPoint(b);
            carryTimer = 0f;
            // 옮기는 동안은 클릭에 안 걸리게
            carriedColliders = b.GetComponentsInChildren<Collider>();
            SetColliders(false);
        }

        private void TickCarry(float dt)
        {
            if (Carried == null) // 하루가 끝나서 치워짐
            {
                Carried = null;
                return;
            }
            carryTimer += dt;
            float t = Mathf.Clamp01(carryTimer / Mathf.Max(0.05f, settings.machineCarrySeconds));
            Carried.transform.position = CarryPath(t);
            if (t >= 1f) Store();
        }

        // 들어 올리고 → 옆으로 → 내려놓기
        private Vector3 CarryPath(float t)
        {
            float top = mold.transform.position.y + 0.85f;
            float side = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.8f, t));
            Vector3 p = Vector3.Lerp(carryFrom, carryTo, side);
            p.y = t < 0.5f ? Mathf.Lerp(carryFrom.y, top, Mathf.SmoothStep(0f, 1f, t / 0.3f)) : Mathf.Lerp(top, carryTo.y, Mathf.SmoothStep(0f, 1f, (t - 0.7f) / 0.3f));
            return p;
        }

        private void Store()
        {
            Bungeoppang b = Carried;
            Carried = null;
            SetColliders(true);
            carriedColliders = null;
            // 옮기는 사이에 보온통이 찼으면 가판대에
            bool stored = CarryingToWarmer && warmer.TryReceive(b);
            if (!stored) b.transform.position = CounterPoint(b);
            Stored?.Invoke(b, stored);
        }

        private Vector3 CounterPoint(Bungeoppang b)
        {
            Vector3 p = mold.transform.position + counterSpot;
            p.y = CounterStack.RestY(b, p, p.y);
            return p;
        }

        private void SetColliders(bool on)
        {
            foreach (Collider c in carriedColliders)
            {
                if (c != null) c.enabled = on;
            }
        }
    }
}
