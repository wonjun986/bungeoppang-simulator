using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 발표자 단축키 (시연을 3~5분 안에 보여주려고). F7만 집에 가는 길·집 안에서, 나머지는 장사 중에만. 일시정지 중에는 안 됨.
    /// - F1: 오늘 장사 바로 끝내기 (영업 시간 0 + 남은 손님 보내기 → 돈 챙길 시간 뒤 결과 화면)
    /// - F2: 오늘 목표 매출 채우기 (모자란 만큼 돈통에 바로 넣음. 계속 장사는 이번 자릿세만큼)
    /// - F4: 빈자리에 손님 바로 부르기
    /// - F5: 빈자리에 진상 손님 바로 부르기
    /// - F6: 빈자리에 특이 주문 손님 바로 부르기 (바삭하게 / 날개 붙은 걸로 번갈아)
    /// - F7: 걷기 건너뛰기. 집에 가는 길이면 바로 집 안으로 (문을 누른 것과 같음), 집 안이면 바로 자고 다음 날 (이불을 누른 것과 같음)
    /// 게임 조작은 마우스만이라 키보드 단축키는 화면에 크게 안내하지 않음 (일시정지 화면에 작게).
    /// DaySettings.presenterKeys로 끔.
    /// </summary>
    public class PresenterKeys : MonoBehaviour
    {
        [SerializeField] private DayManager dayManager;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private MoneyBox moneyBox;
        [Tooltip("일시정지 중에는 단축키를 안 받음 (없어도 됨)")]
        [SerializeField] private GamePause pause;
        [Tooltip("집에 가는 길·집 안 걷기 건너뛰기 F7 (없어도 됨)")]
        [SerializeField] private HomeTrip home;
        [Tooltip("계속 장사의 자릿세 F2 (없어도 됨)")]
        [SerializeField] private StallRent rent;

        /// <summary>단축키를 썼음 (화면 알림용 문구)</summary>
        public event Action<string> Used;

        public bool Enabled => dayManager != null && dayManager.Settings != null && dayManager.Settings.presenterKeys;

        private void Awake()
        {
            if (dayManager == null || spawner == null || moneyBox == null)
            {
                Debug.LogError($"[PresenterKeys] {name}: DayManager·CustomerSpawner·MoneyBox 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !Enabled) return;
            if (pause != null && pause.IsPaused) return;
            if (keyboard.f7Key.wasPressedThisFrame) SkipWalkHome();

            bool inDay = dayManager.Phase == GamePhase.Open || dayManager.Phase == GamePhase.Closing;
            if (!inDay) return;

            if (keyboard.f1Key.wasPressedThisFrame) EndDayNow();
            if (keyboard.f2Key.wasPressedThisFrame) FillTarget();
            if (keyboard.f4Key.wasPressedThisFrame) CallCustomer();
            if (keyboard.f5Key.wasPressedThisFrame) CallPickyCustomer();
            if (keyboard.f6Key.wasPressedThisFrame) CallSpecialCustomer();
        }

        /// <summary>F1: 영업 시간을 끝내고 남은 손님을 보냄</summary>
        public void EndDayNow()
        {
            dayManager.SkipToClosing();
            spawner.DismissAll();
            Used?.Invoke("발표자: 오늘 장사 끝내기");
        }

        /// <summary>F2: 오늘 목표까지 모자란 매출을 돈통에 넣음</summary>
        public void FillTarget()
        {
            bool forRent = rent != null && rent.Enabled;
            int missing = forRent ? rent.Needed - rent.Gathered : dayManager.TodayTarget - dayManager.TodaySales;
            if (missing <= 0)
            {
                Used?.Invoke(forRent ? "발표자: 자릿세를 이미 다 모았어요" : "발표자: 이미 목표를 채웠어요");
                return;
            }
            moneyBox.AddDirect(missing);
            Used?.Invoke(forRent ? "발표자: 자릿세만큼 채우기" : "발표자: 오늘 목표 채우기");
        }

        /// <summary>F4: 빈자리에 손님을 바로 부름</summary>
        public void CallCustomer()
        {
            bool ok = dayManager.Phase == GamePhase.Open && spawner.SpawnNow();
            Used?.Invoke(ok ? "발표자: 손님 부르기" : "발표자: 빈자리가 없어요");
        }

        /// <summary>F5: 빈자리에 진상 손님을 바로 부름</summary>
        public void CallPickyCustomer()
        {
            bool ok = dayManager.Phase == GamePhase.Open && spawner.SpawnNow(true);
            Used?.Invoke(ok ? "발표자: 까다로운 손님 부르기" : "발표자: 빈자리가 없어요");
        }

        /// <summary>F7: 집에 가는 길이면 바로 집 안으로, 집에서 쉬는 중이면 바로 자고 다음 날로. 그 밖에는 false (화면이 바로 어두워져서 알림은 없음)</summary>
        public bool SkipWalkHome() => home != null && (home.GoInside() || home.GoToSleep());

        private bool nextCrispy = true;

        /// <summary>F6: 빈자리에 특이 주문 손님을 바로 부름 (바삭하게 → 날개 붙은 걸로 → … 번갈아)</summary>
        public void CallSpecialCustomer()
        {
            SpecialRequest r = nextCrispy ? SpecialRequest.Crispy : SpecialRequest.Winged;
            bool ok = dayManager.Phase == GamePhase.Open && spawner.SpawnWithRequest(r);
            if (ok) nextCrispy = !nextCrispy;
            Used?.Invoke(ok ? "발표자: 특이 주문 손님 부르기" : "발표자: 빈자리가 없어요");
        }
    }
}
