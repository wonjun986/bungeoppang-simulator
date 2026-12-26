using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 날씨: 정해진 날(DaySettings.snowDays, 시연 모드는 demoSnowDays)에 눈이 옴. 계속 장사는 날마다 확률로 (EndlessSettings.snowChance).
    /// - 보온통 밖 붕어빵이 빨리 식음 × snowCoolingScale (GameModifiers.WeatherCooling)
    /// - 손님이 조금 더 자주 옴 × snowIntervalScale (GameModifiers.WeatherInterval)
    /// 하루가 시작될 때 정해지고, 다음 날이 시작될 때까지 그대로 (결과 화면에서도 눈이 옴).
    /// 눈 파티클(SnowFall)·바람 소리·UI는 IsSnowing / Changed를 읽음.
    /// </summary>
    public class Weather : MonoBehaviour, ISaved
    {
        [SerializeField] private DayManager dayManager;

        /// <summary>지금 눈이 오는 중</summary>
        public bool IsSnowing { get; private set; }
        /// <summary>눈 오는 날 보온통 밖에서 식는 속도 배율</summary>
        public float CoolingScale => dayManager != null && dayManager.Settings != null ? dayManager.Settings.snowCoolingScale : 1f;

        /// <summary>날씨가 바뀜 (true = 눈이 오기 시작)</summary>
        public event Action<bool> Changed;

        /// <summary>1부터 세는 날에 눈이 오는지 (지금 모드 기준: 5일 장사 / 시연 / 계속 장사)</summary>
        public bool IsSnowDay(int day)
        {
            if (dayManager == null || dayManager.Settings == null) return false;
            if (dayManager.IsEndless) return dayManager.Settings.snowEnabled && dayManager.Endless.IsSnowDay(day, dayManager.Seed);
            return dayManager.Settings.IsSnowDay(day, dayManager.IsDemo);
        }

        private void Awake()
        {
            if (dayManager == null)
            {
                Debug.LogError($"[Weather] {name}: DayManager가 연결되지 않았습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (dayManager != null) dayManager.DayStarted += OnDayStarted;
        }

        private void OnDisable()
        {
            if (dayManager != null) dayManager.DayStarted -= OnDayStarted;
            if (IsSnowing) SetSnow(false);
        }

        private void OnDayStarted(int day, int target) => SetSnow(IsSnowDay(day));

        void ISaved.Save(SaveData d) { } // 날씨는 날짜와 게임 번호로 정해져서 적을 것이 없음
        void ISaved.Load(SaveData d) => SetSnow(dayManager.Settings.snowEnabled && dayManager.Endless.IsSnowDay(d.day, d.seed));

        private void SetSnow(bool on)
        {
            DaySettings s = dayManager.Settings;
            GameModifiers.WeatherCooling = on ? Mathf.Max(1f, s.snowCoolingScale) : 1f;
            GameModifiers.WeatherInterval = on ? Mathf.Max(0.05f, s.snowIntervalScale) : 1f;
            if (on == IsSnowing) return;
            IsSnowing = on;
            Changed?.Invoke(on);
        }
    }
}
