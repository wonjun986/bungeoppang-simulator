using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>거스름돈 접시의 돈 더미 하나 (1,000원 지폐 / 500원 / 100원). 클릭하면 그만큼 거슬러 줌 (ChangeMaker). Collider 필요</summary>
    public class ChangeCoin : MonoBehaviour
    {
        [SerializeField] private int value = 100;

        public int Value => value;
    }
}
