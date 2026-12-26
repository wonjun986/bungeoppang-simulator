using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 강화 단계에 맞는 모델을 보여줌. 모델은 WorkshopBuilder가 만듦.
    /// - replace 켬: 지금 단계 모델 하나만 (포장마차 장비. 0번 = 강화 전, 없으면 비움)
    /// - replace 끔: 단계만큼 쌓임 (방 설계도의 불빛. 0번 = 1단계부터)
    /// </summary>
    public class StallPartView : MonoBehaviour
    {
        [SerializeField] private StallWorkshop workshop;
        [SerializeField] private StallPart part;
        [Tooltip("켜면 지금 단계 모델 하나만, 끄면 단계만큼 쌓임")]
        [SerializeField] private bool replace;
        [SerializeField] private GameObject[] levels = new GameObject[0];

        private void OnEnable()
        {
            if (workshop == null) return;
            workshop.Upgraded += OnUpgraded;
            workshop.Restored += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (workshop == null) return;
            workshop.Upgraded -= OnUpgraded;
            workshop.Restored -= Refresh;
        }

        private void OnUpgraded(StallPart upgraded, int level, int price)
        {
            if (upgraded == part) Refresh();
        }

        private void Refresh()
        {
            int level = workshop.LevelOf(part);
            int current = Mathf.Min(level, levels.Length - 1);
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i] != null) levels[i].SetActive(replace ? i == current : i < level);
            }
        }
    }
}
