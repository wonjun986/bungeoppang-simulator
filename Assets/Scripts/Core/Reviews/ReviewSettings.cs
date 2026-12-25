using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>후기 내용. 앞쪽은 가장 기억에 남은 일 하나, 뒤쪽(Cat부터)은 기분 좋은 손님이 덧붙이는 말</summary>
    public enum ReviewTopic
    {
        LeftHungry,    // 하나도 못 받고 화나서 감
        LeftHalf,      // 몇 개만 받고 화나서 감
        PickyAngry,    // 진상 손님이 화나서 감
        Burnt,         // 탄 것을 받음
        Raw,           // 덜 익은 것을 받음
        Cold,          // 식은 것을 받음
        Golden,        // 황금 붕어빵을 받음
        CrispyMet,     // "바삭하게" 부탁대로 받음
        WingedMet,     // "날개 붙은 걸로" 부탁대로 받음
        RequestMissed, // 부탁한 대로 못 받음
        PickyHappy,    // 진상 손님이 만족함
        Slow,          // 오래 기다렸다 받음
        SweetPotato,   // 고구마를 받음
        Overflow,      // 반죽이 넘친 것을 받음
        Dark,          // 조금 탄 것을 받음
        Fast,          // 금방 받음
        Perfect,       // 전부 딱 좋음
        Cat,           // 고양이를 봄
        Snow,          // 눈 오는 날
        Heater,        // 온열등이 있음
        Sign,          // 간판이 있음
        Machine        // 자동 기계가 있음
    }

    [Serializable]
    public class ReviewLines
    {
        public ReviewTopic topic;
        [Tooltip("이 중에서 돌아가며 씀. {0} = 주문한 개수, {1} = 받은 개수")]
        [TextArea(1, 3)] public string[] texts;

        public ReviewLines(ReviewTopic topic, params string[] texts)
        {
            this.topic = topic;
            this.texts = texts;
        }
    }

    /// <summary>손님 후기 문장과 기준. 에셋은 Assets/Data/ReviewSettings (Create > Bungeoppang > Review Settings)</summary>
    [CreateAssetMenu(fileName = "ReviewSettings", menuName = "Bungeoppang/Review Settings")]
    public class ReviewSettings : ScriptableObject
    {
        public bool reviewsEnabled = true;

        [Header("기준")]
        [Tooltip("떠날 때 인내심이 이만큼 남았으면 \"금방 나왔다\"")]
        [Range(0f, 1f)] public float fastPatience = 0.7f;
        [Tooltip("떠날 때 인내심이 이보다 적으면 \"오래 기다렸다\" (별 하나 깎임)")]
        [Range(0f, 1f)] public float slowPatience = 0.25f;
        [Tooltip("별 4개 이상일 때 고양이·눈·장비 이야기를 덧붙일 확률")]
        [Range(0f, 1f)] public float extraChance = 0.5f;

        [Header("별명")]
        public string[] authors =
        {
            "퇴근길김대리", "붕어빵사냥꾼", "겨울엔붕어빵", "동네주민3", "팥없인못살아", "꼬리부터먹는사람", "머리부터먹는사람", "붕세권입주민",
            "야식은필수", "주머니속삼천원", "새벽반학생", "슈크림한봉지", "호호불어먹기", "산책나온보리네", "따끈따끈해", "목도리두른곰"
        };
        [Tooltip("진상 손님 별명")]
        public string[] pickyAuthors = { "까칠한미식가", "입맛은소중해", "별점은냉정하게", "맛없으면말함" };

        [Header("문장")]
        public ReviewLines[] lines =
        {
            new ReviewLines(ReviewTopic.LeftHungry, "한참 기다렸는데 결국 못 먹고 갔어요.", "줄만 서다가 끝났어요. 발이 꽁꽁 얼었어요.", "냄새만 맡고 왔어요. 배고파요."),
            new ReviewLines(ReviewTopic.LeftHalf, "{0}개 시켰는데 {1}개만 받고 왔어요.", "맛은 봤는데 나머지를 기다리다 지쳤어요."),
            new ReviewLines(ReviewTopic.PickyAngry, "제 입맛을 맞추려면 아직 멀었어요.", "기다리다 화가 나서 그냥 왔어요."),
            new ReviewLines(ReviewTopic.Burnt, "탄 맛이 났어요. 붕어빵이 아니라 숯인 줄 알았어요.", "겉이 새까매요. 이건 붕어가 아니라 흑돔이에요."),
            new ReviewLines(ReviewTopic.Raw, "덜 익어서 반죽 맛이 났어요.", "붕어가 아직 살아 있던데요? 조금만 더 구워 주세요."),
            new ReviewLines(ReviewTopic.Cold, "차가워요. 붕어가 얼음물에서 나온 줄 알았어요.", "식은 붕어빵이었어요. 보온통에 넣어 두면 좋겠어요."),
            new ReviewLines(ReviewTopic.Golden, "황금 붕어빵이 나왔어요!! 오늘 복권 사러 갑니다.", "번쩍번쩍 황금 붕어빵! 아까워서 못 먹겠어요."),
            new ReviewLines(ReviewTopic.CrispyMet, "바삭하게 해 달랬더니 진짜 바삭해요. 사장님 최고!", "바사삭 소리가 옆집까지 들렸어요."),
            new ReviewLines(ReviewTopic.WingedMet, "날개까지 바삭바삭! 날개 맛집이에요.", "날개 붙은 붕어빵이라니, 날아갈 것 같아요."),
            new ReviewLines(ReviewTopic.RequestMissed, "부탁한 대로는 아니었지만 먹을 만했어요.", "따로 부탁드렸는데 깜빡하셨나 봐요."),
            new ReviewLines(ReviewTopic.PickyHappy, "제가 입맛이 까다로운데 여기는 인정해요.", "까칠하게 굴어서 미안해요. 맛있었어요."),
            new ReviewLines(ReviewTopic.Slow, "맛은 있는데 오래 기다렸어요.", "기다리다 눈사람이 될 뻔했어요. 그래도 맛있어요."),
            new ReviewLines(ReviewTopic.SweetPotato, "고구마 붕어빵 정말 달콤해요!", "고구마 붕어빵 먹으러 또 올 거예요."),
            new ReviewLines(ReviewTopic.Overflow, "반죽이 넘쳐서 모양이 재미있어요. 맛은 좋아요.", "통통한 붕어빵이네요. 배불러요."),
            new ReviewLines(ReviewTopic.Dark, "살짝 진하게 구워졌지만 고소했어요.", "조금 탄 듯하지만 이런 맛도 좋아요."),
            new ReviewLines(ReviewTopic.Fast, "주문하자마자 나왔어요. 손이 정말 빨라요!", "눈 깜짝할 새 나왔어요. 따끈따끈!", "바로 받아서 손난로 대신 꼭 쥐고 갔어요.", "기다릴 틈도 없이 주셨어요. 역시 달인!"),
            new ReviewLines(ReviewTopic.Perfect, "겉은 바삭, 속은 촉촉! 완벽해요.", "이 붕어빵 때문에 이사 오고 싶어요.", "한 입 먹고 바로 하나 더 살걸 후회했어요.", "색깔부터 황금빛. 굽기 달인이세요!"),
            new ReviewLines(ReviewTopic.Cat, "고양이가 귀여워서 또 올게요.", "가판대 고양이한테 인사하고 왔어요."),
            new ReviewLines(ReviewTopic.Snow, "눈 오는 날 붕어빵은 못 참죠."),
            new ReviewLines(ReviewTopic.Heater, "온열등이 있어서 따뜻하게 기다렸어요."),
            new ReviewLines(ReviewTopic.Sign, "간판 보고 홀린 듯이 들어왔어요."),
            new ReviewLines(ReviewTopic.Machine, "기계가 반죽 붓는 걸 구경하는 재미가 있어요."),
        };

        public string[] TextsFor(ReviewTopic topic)
        {
            foreach (ReviewLines l in lines)
            {
                if (l.topic == topic) return l.texts;
            }
            return null;
        }
    }
}
