using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>하루 끝에 빚·자릿세로 나간 돈 (결과 화면용)</summary>
    public class RentBill
    {
        public int day;
        /// <summary>오늘 갚은 빚</summary>
        public int repaid;
        /// <summary>오늘 내야 했던 자릿세 (내는 날이 아니면 0)</summary>
        public int rent;
        /// <summary>그중 낸 돈. rent보다 적으면 나머지가 빚이 됨</summary>
        public int paid;
        /// <summary>오늘이 끝나고 남은 빚</summary>
        public int debt;
    }

    /// <summary>
    /// 자릿세: 계속 장사 모드에서 며칠마다 저금(HomeShop)으로 냄. 폐업은 없고, 모자란 만큼 빚으로 남음.
    /// 빚이 있으면 하루가 끝날 때마다 번 돈에서 먼저 갚음 (그래서 빚이 있는 동안은 저금이 0).
    /// 5일 장사·시연 모드에서는 아무것도 안 함. 수치는 EndlessSettings, 화면은 UI(HudView·ScreenView)가 읽어서 그림
    /// </summary>
    [DefaultExecutionOrder(50)] // 그날 매출이 저금(HomeShop.OnDayEnded)에 들어간 다음에 걷음
    public class StallRent : MonoBehaviour, ISaved
    {
        [SerializeField] private EndlessSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private HomeShop shop;

        public EndlessSettings Settings => settings;
        public bool Enabled => isActiveAndEnabled && settings.rentEnabled && dayManager.IsEndless && shop.Enabled;
        /// <summary>남은 빚 (원)</summary>
        public int Debt { get; private set; }
        /// <summary>가장 최근에 끝난 날에 나간 돈 (없으면 null)</summary>
        public RentBill LastBill { get; private set; }

        /// <summary>그날 뒤로 처음 내는 자릿세</summary>
        public int RentFor(int day) => settings.RentFor(day);
        /// <summary>자릿세 내는 날까지 남은 날 (0 = 그날)</summary>
        public int DaysLeft(int day) => settings.DaysToRent(day);
        public bool IsRentDay(int day) => settings.IsRentDay(day);
        /// <summary>이번 자릿세를 빚 없이 내려면 필요한 돈 (빚 + 자릿세)</summary>
        public int Needed => Debt + RentFor(dayManager.Day);
        /// <summary>지금까지 모은 돈 (저금 + 오늘 매출)</summary>
        public int Gathered => shop.Savings + dayManager.TodaySales;

        /// <summary>하루가 끝나고 빚·자릿세 계산을 마침 (나간 돈이 없어도 옴)</summary>
        public event Action<RentBill> Settled;

        private void Awake()
        {
            if (settings == null || dayManager == null || shop == null)
            {
                Debug.LogError($"[StallRent] {name}: 설정·DayManager·HomeShop 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (dayManager != null) dayManager.DayEnded += OnDayEnded;
        }

        private void OnDisable()
        {
            if (dayManager != null) dayManager.DayEnded -= OnDayEnded;
        }

        private void OnDayEnded(DayResult r)
        {
            if (!Enabled) return;
            var bill = new RentBill { day = r.day, repaid = Take(Debt) };
            Debt -= bill.repaid;
            if (IsRentDay(r.day))
            {
                bill.rent = RentFor(r.day);
                bill.paid = Take(bill.rent);
                Debt += bill.rent - bill.paid;
            }
            bill.debt = Debt;
            LastBill = bill;
            Settled?.Invoke(bill);
        }

        void ISaved.Save(SaveData d) => d.debt = Debt;
        void ISaved.Load(SaveData d) => Debt = Mathf.Max(0, d.debt);

        // 저금에서 낼 수 있는 만큼 꺼냄
        private int Take(int amount)
        {
            int pay = Mathf.Min(amount, shop.Savings);
            return pay > 0 && shop.TrySpend(pay) ? pay : 0;
        }
    }
}
