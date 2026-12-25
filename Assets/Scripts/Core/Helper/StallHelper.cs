using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    public enum HelperState
    {
        Idle,     // 가판대 옆 제자리에 서 있음
        Going,    // 돈을 주우러 가는 중
        Picking,  // 돈을 집는 중
        Returning // 제자리로 돌아가는 중
    }

    /// <summary>
    /// 가판대를 돕는 조수: 손님이 놓고 간 돈을 주워 돈통에 넣음 (Money.Collect, 직접 누른 것과 같음).
    /// 거스름돈을 줘야 하는 돈(지폐)은 안 건드림. 플레이어가 먼저 누르면 다른 돈을 찾거나 돌아감.
    /// 서 있는 곳(이 오브젝트 위치) → 모퉁이(corner) → 가판대 앞 길을 따라 걷고, Collider가 없어 클릭·서빙을 안 막음.
    /// 할 말은 HelperAdvice, 모습은 StallHelperView.
    /// </summary>
    public class StallHelper : MonoBehaviour
    {
        private const float CornerRadius = 0.5f;

        [SerializeField] private HelperSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private MoneyDropper moneyDropper;
        [Tooltip("가판대 앞 길로 나오는 모퉁이 (월드 좌표). 여기서부터 -X 쪽으로 걸음")]
        [SerializeField] private Vector3 corner = new Vector3(4.95f, -1f, 1.6f);

        private readonly Dictionary<Money, float> droppedAt = new Dictionary<Money, float>();
        private Money target;
        private float walked; // 서 있는 곳에서 걸어온 거리
        private float pickTimer;

        public HelperSettings Settings => settings;
        public HelperState State { get; private set; } = HelperState.Idle;
        /// <summary>지금 발이 있는 곳 (월드)</summary>
        public Vector3 Position => PointAt(walked);
        /// <summary>길을 따라 나가는 방향 (월드, 길이 1)</summary>
        public Vector3 PathDirection => (PointAt(walked + 0.05f) - PointAt(Mathf.Max(0f, walked - 0.05f))).normalized;
        /// <summary>가판대 옆 제자리에 있음</summary>
        public bool AtHome => walked <= 0.01f;
        private bool Working => settings.helperEnabled && settings.collectMoney &&
                                (dayManager.Phase == GamePhase.Open || dayManager.Phase == GamePhase.Closing);

        /// <summary>돈을 집어서 돈통으로 보냄</summary>
        public event Action<Money> PickedUp;

        private void Awake()
        {
            if (settings == null || dayManager == null || moneyDropper == null)
            {
                Debug.LogError($"[StallHelper] {name}: 설정·DayManager·MoneyDropper 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (moneyDropper != null) moneyDropper.MoneyDropped += OnMoneyDropped;
        }

        private void OnDisable()
        {
            if (moneyDropper != null) moneyDropper.MoneyDropped -= OnMoneyDropped;
        }

        private void OnMoneyDropped(Money money) => droppedAt[money] = Time.time;

        private void Update()
        {
            if (!Working) target = null;
            else if (!CanTake(target))
            {
                target = FindMoney();
                pickTimer = 0f;
            }

            float goal = target != null ? DistanceOf(target) : 0f;
            walked = Mathf.MoveTowards(walked, goal, settings.walkSpeed * Time.deltaTime);
            if (target == null)
            {
                State = AtHome ? HelperState.Idle : HelperState.Returning;
                return;
            }
            if (!Mathf.Approximately(walked, goal))
            {
                State = HelperState.Going;
                return;
            }

            State = HelperState.Picking;
            pickTimer += Time.deltaTime;
            if (pickTimer < settings.pickSeconds) return;
            Money money = target;
            target = null;
            droppedAt.Remove(money);
            if (money.Collect()) PickedUp?.Invoke(money);
        }

        private static bool CanTake(Money m) => m != null && !m.IsCollecting && !m.NeedsChange && !m.IsMakingChange;

        // 놓인 지 pickDelay가 지난 돈 가운데 가장 가까운 것
        private Money FindMoney()
        {
            float delay = dayManager.Phase == GamePhase.Closing ? 0f : settings.pickDelay;
            Money best = null;
            float bestDistance = float.MaxValue;
            foreach (Money m in moneyDropper.OnCounter)
            {
                if (!CanTake(m)) continue;
                if (droppedAt.TryGetValue(m, out float at) && Time.time - at < delay) continue;
                float d = Mathf.Abs(DistanceOf(m) - walked);
                if (d >= bestDistance) continue;
                best = m;
                bestDistance = d;
            }
            return best;
        }

        // ---- 걷는 길 ----
        private float FirstLeg => Vector3.Distance(transform.position, corner);

        private float DistanceOf(Money m) => FirstLeg + Mathf.Max(0f, corner.x - m.transform.position.x);

        private Vector3 PointAt(float distance)
        {
            float leg = FirstLeg;
            Vector3 On(float d) => d <= leg
                ? Vector3.Lerp(transform.position, corner, leg > 0f ? d / leg : 1f)
                : corner + Vector3.left * (d - leg);
            // 모퉁이는 둥글게
            float r = Mathf.Min(CornerRadius, leg);
            float t = Mathf.InverseLerp(leg - r, leg + r, distance);
            if (t <= 0f || t >= 1f) return On(distance);
            Vector3 a = On(leg - r), b = On(leg + r);
            return Vector3.Lerp(Vector3.Lerp(a, corner, t), Vector3.Lerp(corner, b, t), t);
        }
    }
}
