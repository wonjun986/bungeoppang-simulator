using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>단골손님 모습 (CustomerView.regularLooks와 같은 순서)</summary>
    public enum RegularLook
    {
        Grandma, // 할머니
        Student, // 학생
        Worker   // 회사원
    }

    /// <summary>하루치 이야기</summary>
    [Serializable]
    public class RegularTalk
    {
        [Tooltip("자리에 와서 하는 말")]
        [TextArea(1, 3)] public string hello;
        [Tooltip("다 받고 가면서 하는 말")]
        [TextArea(1, 3)] public string thanks;

        public RegularTalk(string hello, string thanks)
        {
            this.hello = hello;
            this.thanks = thanks;
        }
    }

    /// <summary>단골손님 한 명</summary>
    [Serializable]
    public class RegularProfile
    {
        public string name;
        public RegularLook look;
        [Tooltip("외투 색 (화면 프로필도 같은 색)")]
        public Color color = Color.gray;
        [Tooltip("키 배율")]
        public float height = 1f;
        [Tooltip("몸 폭 배율")]
        public float width = 1f;
        [Header("늘 같은 주문")]
        public int redBean = 1;
        public int custard = 1;
        [Tooltip("첫날부터 마지막 날까지 이어지는 이야기. 날 수가 적으면(시연 모드) 처음·가운데·끝을 골라 씀")]
        public RegularTalk[] talks;
        [Tooltip("계속 장사 모드에서 위 이야기가 다 끝난 뒤 돌아가며 하는 말")]
        public RegularTalk[] dailyTalks;
        [Tooltip("탔거나 덜 익은 것을 받았을 때 (♥ 없음)")]
        public string badBread;
        [Tooltip("못 받고 갈 때")]
        public string leftHungry;
        [Tooltip("지난번에 못 받고 갔으면 인사 앞에 붙임")]
        public string missedLast;
        [Header("선물 (5일 장사는 마지막 날, 계속 장사는 ♥를 다 모은 날)")]
        public string giftName;
        [TextArea(1, 3)] public string giftLine;
    }

    /// <summary>단골손님 수치와 이야기. 에셋은 Assets/Data/RegularSettings (Create > Bungeoppang > Regular Settings)</summary>
    [CreateAssetMenu(fileName = "RegularSettings", menuName = "Bungeoppang/Regular Settings")]
    public class RegularSettings : ScriptableObject
    {
        public bool regularsEnabled = true;
        [Tooltip("인내심 시간 배율 (클수록 오래 기다려 줌)")]
        public float patienceScale = 1.5f;
        [Tooltip("하루 중 오는 때 (0 = 문 열 때, 1 = 닫을 때). 이때 다음 손님 한 명 대신 옴. 순서는 날마다 바뀜")]
        [Range(0f, 1f)] public float[] arriveAt = { 0f, 0.33f, 0.62f };
        [Tooltip("♥가 이만큼 모이면 마지막 날 선물을 줌 (다 받고 간 날마다 ♥ 하나, 탔거나 덜 익은 것을 주면 없음)")]
        public int heartsForGift = 3;
        [Tooltip("시연 모드에서 필요한 ♥")]
        public int demoHeartsForGift = 2;
        [Tooltip("계속 장사 모드에서 필요한 ♥. 이만큼 모인 날 바로 선물을 줌 (이야기 수와 같으면 이야기가 끝나는 날)")]
        [Min(1)] public int endlessHeartsForGift = 5;
        [Tooltip("하는 말이 화면에 떠 있는 시간 (초)")]
        public float talkSeconds = 6f;

        public RegularProfile[] regulars =
        {
            new RegularProfile
            {
                name = "복순 할머니", look = RegularLook.Grandma, color = new Color(0.66f, 0.5f, 0.78f), height = 0.9f, width = 1.12f, redBean = 2, custard = 0,
                talks = new[]
                {
                    new RegularTalk("손주가 온다기에 붕어빵 좀 사러 왔지. 팥으로 두 개 줘요.", "고마워요. 손주가 좋아하겠네."),
                    new RegularTalk("손주가 붕어빵을 꼬리부터 먹더라고. 나 닮았어.", "따끈하네. 식기 전에 얼른 갖다줘야지."),
                    new RegularTalk("손주가 그러는데, 이 집 붕어빵이 동네에서 제일이래.", "내 입에도 제일이야. 허허."),
                    new RegularTalk("오늘 손주가 집에 갔어. 조용하니까 좀 적적하네.", "이거 먹으니까 기운이 나네. 고마워요."),
                    new RegularTalk("손주가 전화해서 붕어빵집 안부부터 묻지 뭐야.", "내년 겨울에도 여기 있을 거지? 또 올게요."),
                },
                dailyTalks = new[]
                {
                    new RegularTalk("늘 먹던 팥 두 개 줘요. 여기 오는 게 낙이야.", "따끈따끈하네. 내일 또 올게요."),
                    new RegularTalk("날이 차네. 손은 안 시려요?", "사장님도 따뜻하게 입고 장사해요."),
                    new RegularTalk("손주가 붕어빵집 잘 있냐고 또 묻더라고.", "잘 있다고 전해 줘야지. 고마워요."),
                },
                badBread = "어이구, 오늘 건 맛이 좀 이상하네. 그래도 잘 먹을게요.",
                leftHungry = "다리가 아파서 오늘은 그냥 갈게요. 다음에 봐요.",
                missedLast = "지난번엔 그냥 가서 서운했어.",
                giftName = "손뜨개 목도리", giftLine = "밤바람이 차요. 내가 뜬 목도리니까 꼭 두르고 장사해요.",
            },
            new RegularProfile
            {
                name = "지우 학생", look = RegularLook.Student, color = new Color(0.3f, 0.42f, 0.72f), height = 0.86f, width = 0.94f, redBean = 0, custard = 2,
                talks = new[]
                {
                    new RegularTalk("내일부터 시험이에요… 슈크림 두 개 먹고 힘낼래요!", "잘 먹겠습니다! 공부하러 갈게요."),
                    new RegularTalk("첫날 시험은 망했어요. 그래도 배는 고파요.", "맛있다… 내일은 잘 볼 수 있을 것 같아요."),
                    new RegularTalk("수학 시험에 붕어빵 값 계산하는 문제가 나왔어요!", "매일 사 먹은 덕분에 맞혔어요. 감사합니다!"),
                    new RegularTalk("시험 끝! 이제 미술 숙제만 남았어요.", "뭘 그릴지 방금 정했어요. 비밀이에요!"),
                    new RegularTalk("미술 숙제로 붕어빵 가게를 그렸는데, 상 받았어요!", "다음 시험 때도 먹으러 올게요!"),
                },
                dailyTalks = new[]
                {
                    new RegularTalk("오늘도 슈크림 두 개요! 이거 먹으려고 빨리 왔어요.", "역시 이 맛이에요!"),
                    new RegularTalk("친구들한테 여기 소문냈어요. 저 잘했죠?", "다음엔 친구도 데려올게요!"),
                    new RegularTalk("학원 가기 전에 슈크림 충전하러 왔어요.", "충전 완료! 다녀오겠습니다."),
                },
                badBread = "으, 오늘은 맛이 좀… 그래도 다 먹을 거예요.",
                leftHungry = "학원 늦었어요! 다음에 다시 올게요.",
                missedLast = "지난번엔 학원 때문에 못 먹고 갔어요.",
                giftName = "가게 그림", giftLine = "이 그림, 사장님 드릴게요. 제가 제일 좋아하는 가게예요!",
            },
            new RegularProfile
            {
                name = "김 대리", look = RegularLook.Worker, color = new Color(0.42f, 0.46f, 0.54f), height = 1.03f, redBean = 1, custard = 1,
                talks = new[]
                {
                    new RegularTalk("오늘도 야근이에요. 팥 하나, 슈크림 하나 주세요.", "이제 좀 살 것 같네요. 다시 들어가 볼게요."),
                    new RegularTalk("부장님이 어디서 붕어빵 냄새가 난다고 하셔서 뜨끔했어요.", "오늘은 봉투를 꼭 닫고 들어가야겠어요."),
                    new RegularTalk("부장님께 한 입 드렸더니 회의가 십 분 만에 끝났어요!", "붕어빵이 저보다 일을 잘하네요."),
                    new RegularTalk("내일 큰 발표가 있어요. 너무 떨려요.", "따뜻한 걸 먹으니까 좀 낫네요. 해볼게요!"),
                    new RegularTalk("발표 잘 끝났어요! 승진할지도 몰라요.", "오늘은 일찍 퇴근해요. 사장님도 힘내세요!"),
                },
                dailyTalks = new[]
                {
                    new RegularTalk("오늘은 야근이 없어요! 그래도 붕어빵은 먹어야죠.", "퇴근길 붕어빵이 최고예요."),
                    new RegularTalk("회의가 세 개나 있었어요. 팥 하나, 슈크림 하나요.", "이제야 하루가 끝난 것 같네요."),
                    new RegularTalk("부장님 것도 사 갈까 하다가 참았어요.", "제 건 식기 전에 먹을게요."),
                },
                badBread = "음… 오늘 붕어빵은 제 하루랑 맛이 비슷하네요.",
                leftHungry = "아, 회의 들어오래요. 다음에 올게요…",
                missedLast = "지난번엔 회의 때문에 못 먹었어요.",
                giftName = "보온 텀블러", giftLine = "따뜻한 커피 담아 왔어요. 사장님도 쉬엄쉬엄 하세요.",
            },
        };

        /// <summary>day일차(1부터)의 이야기. 날 수가 이야기보다 적으면 고르게 건너뛰고, 첫날은 늘 처음, 마지막 날은 늘 끝</summary>
        public static RegularTalk TalkFor(RegularProfile p, int day, int dayCount)
        {
            if (p.talks == null || p.talks.Length == 0) return null;
            float t = dayCount > 1 ? Mathf.Clamp01((day - 1f) / (dayCount - 1f)) : 1f;
            return p.talks[Mathf.RoundToInt(t * (p.talks.Length - 1))];
        }

        /// <summary>계속 장사 모드의 이야기. 잘해 준 날(♥)마다 다음 이야기로 넘어가고, 다 끝나면 dailyTalks를 돌아가며</summary>
        public static RegularTalk TalkFor(RegularProfile p, int hearts)
        {
            int stories = p.talks != null ? p.talks.Length : 0;
            if (hearts < stories) return p.talks[hearts];
            if (p.dailyTalks != null && p.dailyTalks.Length > 0) return p.dailyTalks[(hearts - stories) % p.dailyTalks.Length];
            return stories > 0 ? p.talks[stories - 1] : null;
        }
    }
}
