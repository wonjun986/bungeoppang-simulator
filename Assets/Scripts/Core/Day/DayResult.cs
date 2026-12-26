namespace BungeoppangSim.Core
{
    /// <summary>게임 단계</summary>
    public enum GamePhase
    {
        NotStarted, // 1일차 시작 전 (타이틀)
        Open,       // 영업 중: 시간이 흐르고 손님이 옴
        Closing,    // 마감: 새 손님 없음, 남은 손님·돈 정리 중
        GoingHome,  // 목표를 채운 날 장사 뒤: 걸어서 집에 가는 중 (HomeTrip, 문을 누르면 DayResult)
        DayResult,  // 하루 결과 (목표 달성, 집이 있으면 집 안에서). 업그레이드 고르기
        AtHome,     // 결과를 보고 집에서 쉬는 중: 집 안을 걸어 다님 (이불을 누르면 다음 날)
        Cleared,    // 마지막 날까지 목표 달성 → 클리어 엔딩
        Bankrupt    // 목표 매출 실패 → 폐업 엔딩
    }

    /// <summary>하루 장사 결과 (결과 화면용, 저장 파일에도 들어감)</summary>
    [System.Serializable]
    public class DayResult
    {
        public int day;
        public int sales;
        public int target;
        public bool passed;
        /// <summary>마지막 날까지 통과해서 게임 클리어인지</summary>
        public bool isFinalDay;
        /// <summary>돈통에 안 넣어서 사라진 돈</summary>
        public int uncollectedLost;
        /// <summary>주문을 다 받고 떠난 손님 수</summary>
        public int happyCustomers;
        /// <summary>인내심이 다 떨어져 떠난 손님 수</summary>
        public int angryCustomers;
    }
}
