using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 붕어빵 틀 하나의 로직(상태 머신). 시각 표현은 MoldView, 입력은 MoldInputController가 담당.
    /// 흐름: Empty → BatterBottom → Filled → BatterTop → Baking → Done → (꺼내기) → Empty
    /// </summary>
    public class Mold : MonoBehaviour
    {
        [SerializeField] private MoldSettings settings;
        [Tooltip("꺼낼 때 생성할 붕어빵 프리팹 (필수)")]
        [SerializeField] private Bungeoppang bungeoppangPrefab;
        [Tooltip("붕어빵 생성 위치 (비워두면 틀 위)")]
        [SerializeField] private Transform spawnPoint;

        private bool frontBurntNotified;
        private bool backBurntNotified;
        private float machineFlipAt = float.NegativeInfinity;
        private const float MachineFlipGuard = 0.6f; // 기계와 플레이어가 동시에 뒤집어 도로 원래대로 되는 것 막기

        // ---- 상태 getter ----
        public MoldSettings Settings => settings;
        public MoldState State { get; private set; } = MoldState.Empty;
        public float BatterAmount { get; private set; }
        public bool IsOverflowed { get; private set; }
        public bool IsPouring { get; private set; }
        public FillingType Filling { get; private set; } = FillingType.None;
        public float FrontDoneness { get; private set; }
        public float BackDoneness { get; private set; }
        /// <summary>true면 앞면이 불(아래)에 닿아 있음. 처음엔 앞면(아래 반죽 쪽)이 아래</summary>
        public bool FrontIsDown { get; private set; } = true;

        /// <summary>마지막 뒤집기를 자동 기계가 했는지 (콤보에 안 셈)</summary>
        public bool LastFlipByMachine { get; private set; }

        public bool CanPour => !IsPouring &&
            (State == MoldState.Empty || State == MoldState.BatterBottom || State == MoldState.Filled);
        public bool CanAddFilling => State == MoldState.BatterBottom && !IsPouring;
        public bool CanFlip => State == MoldState.Baking || State == MoldState.Done;
        public bool CanTakeOut => State == MoldState.Baking || State == MoldState.Done;

        // ---- 이벤트 ----
        /// <summary>(틀, 이전 상태, 새 상태)</summary>
        public event Action<Mold, MoldState, MoldState> StateChanged;
        public event Action<Mold> PourStarted;
        public event Action<Mold> PourEnded;
        /// <summary>반죽량이 넘침 기준을 처음 넘었을 때</summary>
        public event Action<Mold> Overflowed;
        public event Action<Mold, FillingType> FillingAdded;
        public event Action<Mold> Flipped;
        /// <summary>(틀, 앞면이면 true) 한 면이 탐 기준을 처음 넘었을 때</summary>
        public event Action<Mold, bool> SideBurnt;
        /// <summary>(틀, 결과 데이터, 생성된 오브젝트)</summary>
        public event Action<Mold, BungeoppangData, Bungeoppang> TakenOut;

        private void Awake()
        {
            if (settings == null)
            {
                Debug.LogError($"[Mold] {name}: MoldSettings가 연결되지 않았습니다.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (IsPouring) TickPour(dt);
            if (State == MoldState.Baking || State == MoldState.Done) TickBake(dt);
        }

        // ---- 반죽 ----
        /// <summary>반죽 붓기 시작 (마우스 누름). Empty/BatterBottom/Filled에서만 가능</summary>
        public bool BeginPour()
        {
            if (!enabled || !CanPour) return false;

            IsPouring = true;
            if (State == MoldState.Empty) SetState(MoldState.BatterBottom);
            else if (State == MoldState.Filled) SetState(MoldState.BatterTop);
            PourStarted?.Invoke(this);
            return true;
        }

        /// <summary>반죽 붓기 끝 (마우스 뗌). 위 반죽이었으면 굽기 시작</summary>
        public void EndPour()
        {
            if (!IsPouring) return;

            IsPouring = false;
            PourEnded?.Invoke(this);
            if (State == MoldState.BatterTop) SetState(MoldState.Baking);
        }

        private void TickPour(float dt)
        {
            BatterAmount = Mathf.Min(BatterAmount + settings.pourRate * GameModifiers.PourSpeed * dt, settings.maxBatter);
            if (!IsOverflowed && BatterAmount >= settings.overflowThreshold)
            {
                IsOverflowed = true;
                Overflowed?.Invoke(this);
            }
        }

        // ---- 속 ----
        public bool AddFilling(FillingType type)
        {
            if (!enabled || !CanAddFilling || type == FillingType.None) return false;

            Filling = type;
            FillingAdded?.Invoke(this, type);
            SetState(MoldState.Filled);
            return true;
        }

        // ---- 굽기 ----
        private void TickBake(float dt)
        {
            float speed = GameModifiers.BakeSpeed; // 업그레이드 배율
            float down = settings.bakeRateDown * speed * dt;
            float up = settings.bakeRateUp * speed * dt;

            FrontDoneness = Cook(FrontDoneness, FrontIsDown ? down : up);
            BackDoneness = Cook(BackDoneness, FrontIsDown ? up : down);

            if (!frontBurntNotified && FrontDoneness > settings.burntThreshold)
            {
                frontBurntNotified = true;
                SideBurnt?.Invoke(this, true);
            }
            if (!backBurntNotified && BackDoneness > settings.burntThreshold)
            {
                backBurntNotified = true;
                SideBurnt?.Invoke(this, false);
            }

            if (State == MoldState.Baking &&
                FrontDoneness >= settings.cookedMin && BackDoneness >= settings.cookedMin)
            {
                SetState(MoldState.Done);
            }
        }

        // 한 면을 amount만큼 익힘. 다 익은 뒤(cookedMin부터)는 틀 강화(BakeHold)만큼 천천히. BakeTimer도 같은 규칙으로 계산
        private float Cook(float doneness, float amount)
        {
            float fast = Mathf.Clamp(settings.cookedMin - doneness, 0f, amount);
            return Mathf.Min(doneness + fast + (amount - fast) / Mathf.Max(1f, GameModifiers.BakeHold), settings.maxDoneness);
        }

        /// <summary>뒤집기. byMachine = 자동 기계가 뒤집음. 기계가 막 뒤집은 직후의 플레이어 뒤집기는 무시</summary>
        public bool Flip(bool byMachine = false)
        {
            if (!enabled || !CanFlip) return false;
            if (!byMachine && Time.time - machineFlipAt < MachineFlipGuard) return false;

            LastFlipByMachine = byMachine;
            if (byMachine) machineFlipAt = Time.time;
            FrontIsDown = !FrontIsDown;
            Flipped?.Invoke(this);
            return true;
        }

        // ---- 꺼내기 ----
        /// <summary>
        /// 틀에서 꺼내 붕어빵 오브젝트를 생성해 돌려줌. Baking(덜 익음 가능)/Done에서 가능.
        /// 틀은 Empty로 돌아감. 프리팹이 없으면 꺼내지 않고 null.
        /// </summary>
        public Bungeoppang TakeOut()
        {
            if (!enabled || !CanTakeOut) return null;
            if (bungeoppangPrefab == null)
            {
                Debug.LogError($"[Mold] {name}: Bungeoppang 프리팹이 연결되지 않았습니다.", this);
                return null;
            }

            var data = new BungeoppangData
            {
                filling = Filling,
                batterAmount = BatterAmount,
                overflowed = IsOverflowed,
                frontDoneness = FrontDoneness,
                backDoneness = BackDoneness
            };
            data.golden = settings.CanBeGolden(data) && UnityEngine.Random.value < Mathf.Max(settings.goldenChance, GameModifiers.GoldenChance);

            Transform at = spawnPoint != null ? spawnPoint : transform;
            Bungeoppang spawned = Instantiate(bungeoppangPrefab, at.position + Vector3.up * 0.3f, at.rotation);
            spawned.Init(data);

            ResetValues();
            SetState(MoldState.Empty);
            TakenOut?.Invoke(this, data, spawned);
            return spawned;
        }

        /// <summary>틀을 빈 틀로 되돌림 (하루 끝 정리). 붓는 중이면 멈춤</summary>
        public void Clear()
        {
            if (IsPouring)
            {
                IsPouring = false;
                PourEnded?.Invoke(this);
            }
            ResetValues();
            SetState(MoldState.Empty);
        }

        private void ResetValues()
        {
            BatterAmount = 0f;
            IsOverflowed = false;
            IsPouring = false;
            Filling = FillingType.None;
            FrontDoneness = 0f;
            BackDoneness = 0f;
            FrontIsDown = true;
            frontBurntNotified = false;
            backBurntNotified = false;
        }

        private void SetState(MoldState next)
        {
            if (State == next) return;
            MoldState prev = State;
            State = next;
            StateChanged?.Invoke(this, prev, next);
        }
    }
}
