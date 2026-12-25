using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    public enum CatState
    {
        Away,     // 없음
        Arriving, // 가판대로 뛰어오르는 중
        Waiting,  // 앉아서 붕어빵을 기다림 (줄 수 있음)
        Eating,   // 먹는 중
        Leaving   // 뛰어내려 가는 중
    }

    /// <summary>
    /// 장사 중 가끔 가판대에 오는 길고양이. 붕어빵을 끌어다 주면 먹고 가고 평판이 오름 (Reputation이 Fed를 들음).
    /// 손님에게 못 팔 붕어빵(탐·덜 익음·식음)을 쓸 곳. 멀쩡한 것도 받지만 황금 붕어빵은 안 받음 (실수로 주지 않게). 못 받고 가도 벌은 없음.
    /// 붕어빵을 놓을 수 있게 Collider 필요 (기다릴 때만 켜짐). 모습·움직임은 StreetCatView.
    /// </summary>
    public class StreetCat : MonoBehaviour, IBungeoppangReceiver
    {
        [SerializeField] private CatSettings settings;
        [SerializeField] private DayManager dayManager;
        [Tooltip("붕어빵을 놓을 수 있는 범위 (기다릴 때만 켜짐)")]
        [SerializeField] private Collider dropArea;

        private float timer; // 지금 상태가 끝날 때까지 남은 초 (Away면 올 때까지)

        public CatSettings Settings => settings;
        public CatState State { get; private set; } = CatState.Away;
        /// <summary>0 = 가판대 밑, 1 = 가판대 위 (뛰어오르고 내려가는 정도)</summary>
        public float OnCounter01 { get; private set; }
        /// <summary>기다리는 시간이 남은 정도 (1 = 막 옴, 0 = 감)</summary>
        public float Stay01 => State == CatState.Waiting ? Mathf.Clamp01(timer / Mathf.Max(0.01f, settings.staySeconds)) : 0f;
        /// <summary>이번에 받아먹은 붕어빵 (못 받았으면 null)</summary>
        public BungeoppangData Snack { get; private set; }

        /// <summary>가판대에 와서 앉음</summary>
        public event Action<StreetCat> Arrived;
        /// <summary>붕어빵을 받음</summary>
        public event Action<StreetCat, BungeoppangData> Fed;
        /// <summary>가기 시작함 (Snack이 null이면 못 받고 감)</summary>
        public event Action<StreetCat> Left;

        private void Awake()
        {
            if (settings == null || dayManager == null || dropArea == null)
            {
                Debug.LogError($"[StreetCat] {name}: 설정·DayManager·Collider 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
            if (dropArea != null) dropArea.enabled = false;
        }

        private void OnEnable()
        {
            if (dayManager != null) dayManager.DayStarted += OnDayStarted;
        }

        private void OnDisable()
        {
            if (dayManager != null) dayManager.DayStarted -= OnDayStarted;
        }

        private void OnDayStarted(int day, int target)
        {
            SetState(CatState.Away, Pick(settings.firstVisitDelay));
            OnCounter01 = 0f;
            Snack = null;
        }

        private void Update()
        {
            bool open = dayManager.Phase == GamePhase.Open;
            if (State == CatState.Away)
            {
                if (!open || !settings.catEnabled) return;
                timer -= Time.deltaTime;
                if (timer <= 0f && dayManager.TimeRemaining >= settings.minTimeLeft) Come();
                return;
            }

            timer -= Time.deltaTime;
            float hop = 1f - Mathf.Clamp01(timer / Mathf.Max(0.01f, settings.hopSeconds));
            if (State == CatState.Arriving) OnCounter01 = hop;
            else if (State == CatState.Leaving) OnCounter01 = 1f - hop;

            // 장사가 끝나면 기다리지 않고 감
            bool closed = !open && dayManager.Phase != GamePhase.Closing;
            if (timer > 0f && !(closed && State == CatState.Waiting)) return;

            switch (State)
            {
                case CatState.Arriving:
                    SetState(CatState.Waiting, settings.staySeconds);
                    Arrived?.Invoke(this);
                    break;
                case CatState.Waiting:
                case CatState.Eating:
                    SetState(CatState.Leaving, settings.hopSeconds);
                    Left?.Invoke(this);
                    break;
                case CatState.Leaving:
                    SetState(CatState.Away, Pick(settings.nextVisitDelay));
                    break;
            }
        }

        /// <summary>지금 바로 옴. 이미 와 있으면 false</summary>
        public bool Come()
        {
            if (!enabled || State != CatState.Away) return false;
            Snack = null;
            SetState(CatState.Arriving, settings.hopSeconds);
            return true;
        }

        /// <summary>이 붕어빵을 받는지 (황금 붕어빵은 안 받음)</summary>
        public bool Accepts(Bungeoppang b) => State == CatState.Waiting && b != null && !b.IsGolden;

        public bool TryReceive(Bungeoppang b)
        {
            if (!enabled || !Accepts(b)) return false;
            Snack = b.Data;
            Destroy(b.gameObject);
            SetState(CatState.Eating, settings.eatSeconds);
            Fed?.Invoke(this, Snack);
            return true;
        }

        private void SetState(CatState next, float seconds)
        {
            State = next;
            timer = seconds;
            dropArea.enabled = next == CatState.Waiting;
        }

        private static float Pick(Vector2 range) => UnityEngine.Random.Range(range.x, range.y);
    }
}
