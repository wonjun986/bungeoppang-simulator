using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 러시 타임: 영업 끝나기 전 몇 초 동안(DaySettings.rushSeconds, 시연 모드는 demoRushSeconds) 손님이 몰려옴.
    /// - 손님 등장 간격 × rushIntervalScale (GameModifiers.RushInterval)
    /// - 그동안 판 붕어빵 값 × rushPriceBonus (GameModifiers.RushPrice)
    /// - 시작할 때 빈자리에 손님 한 명을 바로 부름
    /// UI·소리는 RushStarted / RushEnded 이벤트로 알림.
    /// </summary>
    public class RushHour : MonoBehaviour
    {
        [SerializeField] private DayManager dayManager;
        [SerializeField] private CustomerSpawner spawner;

        public bool IsRush { get; private set; }
        /// <summary>러시 타임 값 배율 (예: 1.2 = +20%)</summary>
        public float PriceBonus => dayManager != null && dayManager.Settings != null ? dayManager.Settings.rushPriceBonus : 1f;

        public event Action RushStarted;
        public event Action RushEnded;

        private void Awake()
        {
            if (dayManager == null || spawner == null)
            {
                Debug.LogError($"[RushHour] {name}: DayManager 또는 CustomerSpawner가 연결되지 않았습니다.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            if (IsRush) SetRush(false);
        }

        private void Update()
        {
            DaySettings s = dayManager.Settings;
            if (s == null) return;
            float t = dayManager.TimeRemaining;
            bool want = s.rushEnabled && dayManager.Phase == GamePhase.Open && t > 0f && t <= s.RushSeconds(dayManager.IsDemo);
            if (want != IsRush) SetRush(want);
        }

        private void SetRush(bool on)
        {
            IsRush = on;
            DaySettings s = dayManager.Settings;
            GameModifiers.RushInterval = on ? Mathf.Max(0.05f, s.rushIntervalScale) : 1f;
            GameModifiers.RushPrice = on ? Mathf.Max(0f, s.rushPriceBonus) : 1f;
            if (on)
            {
                spawner.SpawnNow();
                RushStarted?.Invoke();
            }
            else
            {
                RushEnded?.Invoke();
            }
        }
    }
}
