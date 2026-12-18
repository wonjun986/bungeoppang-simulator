using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>클릭하면 해당 도구를 손에 드는 통 (반죽통, 팥통, 슈크림통). Collider 필요</summary>
    public class ToolStation : MonoBehaviour
    {
        [SerializeField] private HandTool tool = HandTool.Batter;

        public HandTool Tool => tool;
    }
}
