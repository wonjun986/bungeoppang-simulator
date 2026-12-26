using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>방 벽(이불 위)의 붕어빵 도감 판: 누르면 도감(BreadBook)을 자세히 보는 창이 열림. 화면은 UI(BreadBookView)</summary>
    public class BreadBoard : RoomWindow, ISaved
    {
        [SerializeField] private BreadBook book;
        [SerializeField] private HomeTrip home;

        private int seen; // 창에서 본 칸 수

        public BreadBook Book => book;
        public override bool CanOpen => isActiveAndEnabled && book.Enabled && home.IsInside && home.Target != null;
        /// <summary>채워졌는데 아직 창에서 안 본 칸 수</summary>
        public int New => Mathf.Max(0, book.Found - seen);
        protected override bool Linked => book != null && home != null;

        private void Start()
        {
            OpenChanged += open => seen = book.Found;
            if (!book.Enabled) Spot.gameObject.SetActive(false); // 도감을 끄면 벽에서도 치움
        }

        void ISaved.Save(SaveData d) => d.breadsSeen = seen;
        void ISaved.Load(SaveData d) => seen = d.breadsSeen;
    }
}
