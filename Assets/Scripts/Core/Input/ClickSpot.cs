using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 가까이 가서 누를 수 있는 곳 (집 문, 이불, 집 꾸미기 자리). Collider가 있는 오브젝트에 붙임.
    /// InteractionController가 조준·클릭을 판정하고, 무엇을 할지는 Clicked를 듣는 쪽(HomeTrip, HomeShop)이 정함.
    /// </summary>
    public class ClickSpot : MonoBehaviour
    {
        [Tooltip("위치 표시 글자 (예: 집, 이불)")]
        [SerializeField] private string label = "문";
        [Tooltip("조준했을 때 안내 (예: 문 열고 들어가기)")]
        [SerializeField] private string actionText = "누르기";
        [Tooltip("위치 표시가 뜨는 곳 (이 오브젝트 기준)")]
        [SerializeField] private Vector3 markerOffset = new Vector3(0f, 1f, 0f);

        public string Label => label;
        public string ActionText => actionText;
        public Vector3 MarkerPosition => transform.TransformPoint(markerOffset);
        /// <summary>이 거리 안에서 조준해야 눌림 (m)</summary>
        public float MaxDistance { get; set; } = 2.5f;
        /// <summary>false면 눌러도 반응 없음 (이미 눌러서 화면이 바뀌는 중 등)</summary>
        public bool Available { get; set; } = true;

        public event Action<ClickSpot> Clicked;

        public bool CanClickFrom(float distance) => isActiveAndEnabled && Available && distance <= MaxDistance;

        /// <summary>누름. 지금 누를 수 없으면 false</summary>
        public bool Click()
        {
            if (!isActiveAndEnabled || !Available) return false;
            Clicked?.Invoke(this);
            return true;
        }
    }
}
