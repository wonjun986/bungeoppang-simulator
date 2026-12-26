using System;
using System.Collections.Generic;

namespace BungeoppangSim.Core
{
    /// <summary>이어서 하면 어디부터인지</summary>
    public enum SaveStage
    {
        DayDone, // 장사를 막 마침 → 집에 도착해서 하루 결과부터
        AtHome,  // 결과를 보고 집에서 쉬는 중 → 방 안부터
        Morning  // 이불을 누름 → 다음 날 장사부터
    }

    /// <summary>
    /// 저장 파일에 적는 것 전부 (JSON). 각 시스템이 ISaved로 자기 칸을 채우고 읽음.
    /// 목록 순서나 enum 번호가 바뀌어도 읽을 수 있게 종류는 이름으로 적음.
    /// 칸을 더할 때: 옛 파일에는 없으므로 처음 값이 "없음"을 뜻하게. 뜻이 달라지면 CurrentVersion을 올림
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        [Serializable]
        public class Count
        {
            public string name;
            public int count;
        }

        [Serializable]
        public class Regular
        {
            public string name;
            public int hearts;
            public bool missedLast, gaveGift;
        }

        public int version;
        public SaveStage stage;
        /// <summary>저장한 때 ("2026-12-27 21:30")</summary>
        public string savedAt = "";

        // 하루 진행 (DayManager). day는 마지막으로 장사한 날
        public int day, seed;
        public DayResult lastResult;

        // 돈·집·장비 (HomeShop, StallRent, StallWorkshop, UpgradeManager)
        public int savings, debt;
        public List<string> decor = new List<string>();
        public List<Count> equipment = new List<Count>();
        public List<string> cards = new List<string>();

        // 평판 (Reputation)
        public float reputation, reputationAtStart, customerScale = 1f, qualityPoints;
        public int happy, angry, breadsJudged, special, specialSatisfied;

        // 단골·고양이 (Regulars, CatFriend, StreetCatView)
        public List<Regular> regulars = new List<Regular>();
        public int catFeeds, catCoat = -1;
        public bool catAtHome;

        // 오늘의 도전 (DailyChallenge)
        public string challenge = "";
        public int challengeProgress, challengeStars, challengeEarned, totalStars, totalStarCount;
        public List<string> challengesDone = new List<string>();

        // 도감 (BreadBook, BreadBoard, BreadBoardView)
        public List<Count> breads = new List<Count>();
        public List<string> breadsOnBoard = new List<string>();
        public int breadsSeen;

        // 지금까지 기록 (NewsReporter)
        public int sold, baked, golden, burnt, bestCombo, totalSales, catVisits;

        // 오늘 후기 (ReviewBook, ReviewPhone)
        public List<Review> reviews = new List<Review>();
        public int reviewsRead;
    }

    /// <summary>저장할 것이 있는 시스템. GameSave가 씬에서 모아서 부름 (순서는 정해져 있지 않으니 자기 것만 다루기)</summary>
    public interface ISaved
    {
        /// <summary>지금 상태를 적음</summary>
        void Save(SaveData d);
        /// <summary>타이틀에서 이어서 하기를 눌렀을 때 적힌 상태로 되돌림. 소리·알림이 나오지 않게 조용히</summary>
        void Load(SaveData d);
    }
}
