using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 업그레이드 3택 1. 하루를 통과하면(DayResult 단계, 마지막 날 제외) 아직 안 고른 것 중 3개를 뽑아 보여주고,
    /// 계속 장사 모드는 카드가 금방 떨어지지 않게 며칠에 한 번만 (EndlessSettings.cardEveryDays).
    /// 하나를 고르면(Choose) 효과를 적용하고 결과 화면을 끝냄 (집에서 쉬기, 집이 없으면 바로 다음 날). 같은 업그레이드는 한 번씩만.
    /// 카드 UI는 Codex 담당: OffersReady를 받아 카드 표시 → 클릭하면 Choose(index).
    /// </summary>
    public class UpgradeManager : MonoBehaviour, ISaved
    {
        [SerializeField] private UpgradeSettings settings;
        [SerializeField] private DayManager dayManager;

        private readonly List<UpgradeOption> offers = new List<UpgradeOption>();
        private readonly List<UpgradeOption> chosen = new List<UpgradeOption>();

        /// <summary>지금 고를 수 있는 카드 (없으면 비어 있음)</summary>
        public IReadOnlyList<UpgradeOption> Offers => offers;
        /// <summary>지금까지 고른 업그레이드</summary>
        public IReadOnlyList<UpgradeOption> Chosen => chosen;
        public bool IsChoosing => offers.Count > 0;

        /// <summary>카드가 준비됨 (하루 결과 단계)</summary>
        public event Action<IReadOnlyList<UpgradeOption>> OffersReady;
        /// <summary>업그레이드를 골라 적용함 (바로 다음에 DayManager.FinishResult)</summary>
        public event Action<UpgradeOption> UpgradeChosen;

        private void Awake()
        {
            GameModifiers.Reset();
            if (settings == null || dayManager == null)
            {
                Debug.LogError($"[UpgradeManager] {name}: UpgradeSettings 또는 DayManager가 연결되지 않았습니다.", this);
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

        private void OnDayEnded(DayResult result)
        {
            if (dayManager.Phase != GamePhase.DayResult) return; // 폐업·클리어면 고르지 않음

            offers.Clear();
            if (!dayManager.IsEndless || dayManager.Endless.IsCardDay(result.day)) RollOffers();
            dayManager.WaitingForUpgrade = offers.Count > 0;
            if (offers.Count > 0) OffersReady?.Invoke(offers);
        }

        /// <summary>카드 하나를 고름 → 효과 적용 → 결과 화면 끝 (DayManager.FinishResult). 잘못된 번호면 false</summary>
        public bool Choose(int index)
        {
            if (!enabled || index < 0 || index >= offers.Count) return false;

            UpgradeOption pick = offers[index];
            Apply(pick);
            chosen.Add(pick);
            offers.Clear();
            UpgradeChosen?.Invoke(pick);

            dayManager.WaitingForUpgrade = false;
            dayManager.FinishResult();
            return true;
        }

        /// <summary>테스트·시연용 (Inspector 우클릭): 첫 번째 카드 고르기</summary>
        [ContextMenu("첫 번째 업그레이드 고르기")]
        private void ChooseFirst() => Choose(0);

        private void RollOffers()
        {
            offers.Clear();
            var pool = new List<UpgradeOption>();
            foreach (UpgradeOption o in settings.options)
            {
                if (!chosen.Contains(o)) pool.Add(o);
            }

            int count = Mathf.Min(settings.choicesPerDay, pool.Count);
            for (int i = 0; i < count; i++)
            {
                int r = dayManager.Roll(pool.Count, 10 + i);
                offers.Add(pool[r]);
                pool.RemoveAt(r);
            }
        }

        void ISaved.Save(SaveData d)
        {
            foreach (UpgradeOption o in chosen) d.cards.Add(o.type.ToString());
        }

        void ISaved.Load(SaveData d)
        {
            foreach (UpgradeOption o in settings.options)
            {
                if (chosen.Contains(o) || !d.cards.Contains(o.type.ToString())) continue;
                chosen.Add(o);
                Apply(o);
            }
        }

        private static void Apply(UpgradeOption o)
        {
            switch (o.type)
            {
                case UpgradeType.WarmerSlots:
                    foreach (Warmer w in FindObjectsByType<Warmer>(FindObjectsInactive.Exclude))
                        w.AddCapacity(Mathf.RoundToInt(o.value));
                    break;
                case UpgradeType.WarmerInsulation: GameModifiers.WarmerCooldown *= o.value; break;
                case UpgradeType.BakeSpeed: GameModifiers.BakeSpeed *= o.value; break;
                case UpgradeType.PourSpeed: GameModifiers.PourSpeed *= o.value; break;
                case UpgradeType.Patience: GameModifiers.Patience *= o.value; break;
                case UpgradeType.CustomerRate: GameModifiers.CustomerInterval *= o.value; break;
            }
        }
    }
}
