using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 집 꾸미기 물건 한 자리 (트리, TV 등). 사기 전에는 자리 표시만, 사면 모델이 나타남.
    /// 돈 계산은 HomeShop이 하고, 여기는 샀는지와 켜고 끄기만 맡음. 자리와 모델은 HomeDecorBuilder가 만듦.
    /// </summary>
    public class HomeDecor : MonoBehaviour
    {
        [Tooltip("HomeSettings.decorItems의 id")]
        [SerializeField] private string id;
        [SerializeField] private ClickSpot spot;
        [Tooltip("누르는 영역. 산 뒤에는 꺼서 다른 것(이불 등)을 안 가리게")]
        [SerializeField] private Collider area;
        [SerializeField] private GameObject model;
        [Tooltip("사기 전 자리 표시")]
        [SerializeField] private GameObject placeholder;

        public string Id => id;
        public string Label => spot.Label;
        public ClickSpot Spot => spot;
        public bool Owned { get; private set; }

        /// <summary>사서 놓음</summary>
        public event Action<HomeDecor> Placed;

        internal void SetOpen(bool open, float clickDistance)
        {
            spot.MaxDistance = clickDistance;
            spot.Available = open && !Owned;
        }

        internal void HidePlaceholder()
        {
            placeholder.SetActive(false);
            area.enabled = false;
        }

        internal void Place()
        {
            if (Owned) return;
            Owned = true;
            spot.Available = false;
            HidePlaceholder();
            model.SetActive(true);
            Placed?.Invoke(this);
        }
    }
}
