using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 새 메뉴: 고구마 붕어빵. 정해진 날(DaySettings.newMenuDay, 시연 모드는 demoNewMenuDay)부터 메뉴에 오름.
    /// - 그날부터 가판대에 고구마 통이 나타나고 (그 전에는 숨김), 손님 주문에 고구마가 섞임 (CustomerSpawner.SweetPotatoOnMenu)
    /// - 고구마 붕어빵 값은 CustomerSettings.sweetPotatoPriceScale배
    /// 처음 오른 날에 Launched 이벤트 (알림·소리).
    /// </summary>
    public class NewMenu : MonoBehaviour
    {
        [SerializeField] private DayManager dayManager;
        [SerializeField] private CustomerSpawner spawner;
        [Tooltip("고구마 통 (메뉴에 오르기 전에는 숨김)")]
        [SerializeField] private GameObject sweetPotatoStation;

        /// <summary>오늘 고구마가 메뉴에 있음</summary>
        public bool HasSweetPotato { get; private set; }

        /// <summary>고구마가 처음 메뉴에 오름 (그날 장사 시작 때)</summary>
        public event Action<FillingType> Launched;

        /// <summary>그날 고구마가 메뉴에 있는지 (지금 모드 기준)</summary>
        public bool HasSweetPotatoOn(int day) =>
            dayManager != null && dayManager.Settings != null && dayManager.Settings.HasNewMenu(day, dayManager.IsDemo);

        /// <summary>그날 고구마가 처음 메뉴에 오르는지 (지금 모드 기준)</summary>
        public bool IsLaunchDay(int day) =>
            dayManager != null && dayManager.Settings != null && dayManager.Settings.IsNewMenuDay(day, dayManager.IsDemo);

        private void Awake()
        {
            if (dayManager == null || spawner == null)
            {
                Debug.LogError($"[NewMenu] {name}: DayManager 또는 CustomerSpawner가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }
            Apply(false);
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
            Apply(HasSweetPotatoOn(day));
            if (IsLaunchDay(day)) Launched?.Invoke(FillingType.SweetPotato);
        }

        private void Apply(bool on)
        {
            HasSweetPotato = on;
            spawner.SweetPotatoOnMenu = on;
            if (sweetPotatoStation != null) sweetPotatoStation.SetActive(on);
        }
    }
}
