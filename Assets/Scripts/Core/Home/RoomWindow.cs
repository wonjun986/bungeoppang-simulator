using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 방에서 물건을 누르면 열리는 창 (포장마차 강화 = StallWorkshop, 손님 후기 = ReviewPhone, 붕어빵 도감 = BreadBoard).
    /// 열려 있는 동안은 조작을 꺼서 커서가 보이고, 닫으면 다시 걸어 다님. Esc로 닫기는 GamePause, 화면은 UI가 그림.
    /// </summary>
    public abstract class RoomWindow : MonoBehaviour
    {
        [SerializeField] private InteractionController input;
        [Tooltip("누르면 창이 열리는 곳")]
        [SerializeField] private ClickSpot spot;
        [Tooltip("누를 수 있는 거리 (m). 방 안 어디서나 눌리게")]
        [SerializeField] private float clickDistance = 5.5f;

        /// <summary>지금 열 수 있는 때 (집에서 쉬는 중이고, 자러 가는 중이 아님)</summary>
        public abstract bool CanOpen { get; }
        public bool IsOpen { get; private set; }
        public ClickSpot Spot => spot;

        /// <summary>true = 창이 열림</summary>
        public event Action<bool> OpenChanged;

        /// <summary>필요한 것이 다 연결됨</summary>
        protected abstract bool Linked { get; }

        private void Awake()
        {
            if (input == null || spot == null || !Linked)
            {
                Debug.LogError($"[{GetType().Name}] {name}: 씬에 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }
            spot.MaxDistance = clickDistance;
            spot.Available = false;
        }

        private void OnEnable()
        {
            if (spot != null) spot.Clicked += OnSpotClicked;
        }

        private void OnDisable()
        {
            if (spot != null) spot.Clicked -= OnSpotClicked;
        }

        private void Update()
        {
            bool can = CanOpen;
            if (IsOpen && !can) Close(); // 창을 연 채로 자러 감 (발표자 단축키 F7)
            spot.Available = can && !IsOpen;
        }

        private void OnSpotClicked(ClickSpot s) => Open();

        /// <summary>창 열기 (커서가 보임). 지금 열 수 없으면 false</summary>
        public bool Open()
        {
            if (IsOpen || !CanOpen) return false;
            IsOpen = true;
            input.InputEnabled = false;
            OpenChanged?.Invoke(true);
            return true;
        }

        /// <summary>창 닫기 (다시 걸어 다님)</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            input.InputEnabled = true;
            OpenChanged?.Invoke(false);
        }
    }
}
