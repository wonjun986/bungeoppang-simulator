using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>방 밥상 위 휴대폰: 누르면 오늘 손님 후기(ReviewBook)를 읽는 창이 열림. 화면은 UI(ReviewView)</summary>
    public class ReviewPhone : RoomWindow, ISaved
    {
        [SerializeField] private ReviewBook book;
        [SerializeField] private HomeTrip home;

        private int read; // 오늘 후기 중 읽은 개수

        public ReviewBook Book => book;
        public override bool CanOpen => isActiveAndEnabled && book.Enabled && home.IsInside && home.Target != null;
        /// <summary>아직 안 읽은 후기 수</summary>
        public int Unread => Mathf.Max(0, book.Today.Count - read);
        protected override bool Linked => book != null && home != null;

        private void Start()
        {
            OpenChanged += open => read = book.Today.Count;
        }

        void ISaved.Save(SaveData d) => d.reviewsRead = read;
        void ISaved.Load(SaveData d) => read = d.reviewsRead;

        private void LateUpdate()
        {
            if (read > book.Today.Count) read = 0; // 다음 날: 후기가 비워짐
        }
    }
}
