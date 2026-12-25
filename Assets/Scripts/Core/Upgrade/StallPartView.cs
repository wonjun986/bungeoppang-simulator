using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>강화 단계만큼 장식을 켬 (포장마차에 붙는 장식, 방 설계도의 단계 불빛). 모델은 WorkshopBuilder가 만듦</summary>
    public class StallPartView : MonoBehaviour
    {
        [SerializeField] private StallWorkshop workshop;
        [SerializeField] private StallPart part;
        [Tooltip("0번 = 1단계부터 보임, 1번 = 2단계부터 …")]
        [SerializeField] private GameObject[] levels = new GameObject[0];

        private void OnEnable()
        {
            if (workshop == null) return;
            workshop.Upgraded += OnUpgraded;
            Refresh();
        }

        private void OnDisable()
        {
            if (workshop != null) workshop.Upgraded -= OnUpgraded;
        }

        private void OnUpgraded(StallPart upgraded, int level, int price)
        {
            if (upgraded == part) Refresh();
        }

        private void Refresh()
        {
            int level = workshop.LevelOf(part);
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i] != null) levels[i].SetActive(i < level);
            }
        }
    }
}
