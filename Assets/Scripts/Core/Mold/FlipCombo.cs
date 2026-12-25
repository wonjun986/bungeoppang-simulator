using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 뒤집기 콤보: 아래 면이 "딱 좋음"(cookedMin ~ perfectMax)일 때 뒤집으면 콤보 +1.
    /// 2콤보부터 콤보마다 보너스를 돈통에 바로 넣음 (comboBonusPerStep × (콤보 - 1), 최대 comboMaxBonus).
    /// 덜 익었거나 진하게 익은 면을 뒤집거나, 어느 틀에서든 붕어빵이 타면 콤보가 끊김. 하루가 시작되면 0부터.
    /// 수치는 MoldSettings(뒤집기 콤보 칸). UI·소리는 이벤트로.
    /// </summary>
    public class FlipCombo : MonoBehaviour
    {
        [SerializeField] private DayManager dayManager;
        [SerializeField] private MoneyBox moneyBox;

        private readonly List<Mold> molds = new List<Mold>();

        /// <summary>지금 콤보 수 (0이면 없음)</summary>
        public int Combo { get; private set; }
        /// <summary>오늘 가장 높은 콤보</summary>
        public int BestToday { get; private set; }

        /// <summary>딱 좋게 뒤집음 (틀, 새 콤보 수, 이번 보너스 금액)</summary>
        public event Action<Mold, int, int> PerfectFlip;
        /// <summary>콤보가 끊김 (틀, 끊기기 전 콤보 수). 2콤보 이상일 때만</summary>
        public event Action<Mold, int> Broken;

        private void Start()
        {
            foreach (Mold m in FindObjectsByType<Mold>(FindObjectsInactive.Exclude))
            {
                molds.Add(m);
                m.Flipped += OnFlipped;
                m.SideBurnt += OnSideBurnt;
            }
            if (dayManager != null) dayManager.DayStarted += OnDayStarted;
        }

        private void OnDestroy()
        {
            foreach (Mold m in molds)
            {
                if (m == null) continue;
                m.Flipped -= OnFlipped;
                m.SideBurnt -= OnSideBurnt;
            }
            if (dayManager != null) dayManager.DayStarted -= OnDayStarted;
        }

        private void OnDayStarted(int day, int target)
        {
            Combo = 0;
            BestToday = 0;
        }

        private void OnFlipped(Mold m)
        {
            MoldSettings s = m.Settings;
            if (s == null || !s.comboEnabled || m.LastFlipByMachine) return; // 자동 기계가 뒤집은 것은 콤보에 안 셈
            // 뒤집은 뒤라서, 방금까지 아래였던 면은 지금 위에 있는 면
            float wasDown = m.FrontIsDown ? m.BackDoneness : m.FrontDoneness;
            if (s.GetCookLevel(wasDown) == CookLevel.Perfect)
            {
                Combo++;
                BestToday = Mathf.Max(BestToday, Combo);
                int bonus = Combo >= 2 ? Mathf.Min(s.comboMaxBonus, s.comboBonusPerStep * (Combo - 1)) : 0;
                if (bonus > 0 && moneyBox != null) moneyBox.AddDirect(bonus);
                PerfectFlip?.Invoke(m, Combo, bonus);
            }
            else
            {
                Break(m);
            }
        }

        private void OnSideBurnt(Mold m, bool front)
        {
            if (m.Settings != null && m.Settings.comboEnabled) Break(m);
        }

        private void Break(Mold m)
        {
            int lost = Combo;
            Combo = 0;
            if (lost >= 2) Broken?.Invoke(m, lost);
        }
    }
}
