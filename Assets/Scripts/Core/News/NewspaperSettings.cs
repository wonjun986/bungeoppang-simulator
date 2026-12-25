using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>신문 오른쪽 작은 기사의 내용</summary>
    public enum NewsTopic
    {
        CatFamily,  // 길고양이를 집에 데려옴 ({0} = 준 붕어빵 수)
        CatFriend,  // 마지막 날에 친구가 됨 (집에는 못 가 봄, {0} = 준 붕어빵 수)
        CatAlmost,  // 붕어빵을 줬지만 아직 친구는 아님 ({0} = 준 횟수)
        CatHungry,  // 왔는데 한 번도 못 줌
        Golden,     // 황금 붕어빵이 나옴 ({0} = 개수)
        GoldenNone, // 황금 붕어빵이 안 나옴
        Machine,    // 자동 기계가 있음 ({0} = 기계 이름)
        Burnt,      // 많이 태움 ({0} = 탄 개수)
        Combo,      // 뒤집기 콤보 ({0} = 가장 긴 콤보)
        Angry,      // 화나서 간 손님이 많음 ({0} = 손님 수)
        NoBurnt,    // 하나도 안 태움 ({0} = 구운 개수)
        Decor,      // 집을 꾸밈 ({0} = 가구 수)
        Upgrade,    // 장비를 올림 ({0} = 올린 단계)
        Calm,       // 쓸 기사가 모자랄 때
        Regulars    // 단골손님이 마지막 날 선물을 줌 ({0} = 단골 수, {1} = 선물 이름)
    }

    [Serializable]
    public class NewsStory
    {
        public NewsTopic topic;
        public string title;
        [TextArea(2, 4)] public string body;

        public NewsStory(NewsTopic topic, string title, string body)
        {
            this.topic = topic;
            this.title = title;
            this.body = body;
        }
    }

    [Serializable]
    public class NewsHeadline
    {
        [Tooltip("큰 제목. {0} = 장사한 날 수")]
        public string title;
        [Tooltip("작은 제목. {0} = 장사한 날 수")]
        public string subtitle;

        public NewsHeadline(string title, string subtitle)
        {
            this.title = title;
            this.subtitle = subtitle;
        }
    }

    /// <summary>신문 엔딩의 글과 기준. 에셋은 Assets/Data/NewspaperSettings (Create > Bungeoppang > Newspaper Settings)</summary>
    [CreateAssetMenu(fileName = "NewspaperSettings", menuName = "Bungeoppang/Newspaper Settings")]
    public class NewspaperSettings : ScriptableObject
    {
        [Tooltip("끄면 클리어했을 때 바로 가게 성적 화면")]
        public bool newspaperEnabled = true;
        [Tooltip("신문이 돌면서 나오는 시간 (초)")]
        public float spinSeconds = 0.9f;

        [Header("맨 위")]
        public string paperName = "붕어빵 일보";
        public string issue = "호외 · 1면";
        public string price = "값 붕어빵 한 개";

        [Header("큰 기사 (별 1개 ~ 5개)")]
        public NewsHeadline[] headlines =
        {
            new NewsHeadline("손님은 화났지만… 어쨌든 살아남았다", "목표 매출은 다 채운 수상한 포장마차"),
            new NewsHeadline("서툴러도 끝까지! {0}일 버틴 붕어빵집", "“내일은 더 잘할 것” 이웃들 응원 이어져"),
            new NewsHeadline("골목 포장마차, {0}일 장사 성공", "화려하진 않아도 꾸준한 맛… 단골이 하나둘"),
            new NewsHeadline("동네 명물 붕어빵집 탄생!", "소문 듣고 찾아온 손님들로 밤마다 북적"),
            new NewsHeadline("줄 서서 먹는 전설의 붕어빵집 탄생!", "“이 맛 보려고 퇴근길을 돌아왔다”"),
        };
        [Tooltip("{0} = 날 수, {1} = 판 붕어빵 수, {2} = 총매출")]
        [TextArea(2, 4)] public string lead = "골목 포장마차가 {0}일 동안 목표 매출을 하루도 빠짐없이 채웠다. 그동안 팔린 붕어빵은 {1}개, 총매출은 {2}이다.";
        [Tooltip("붕어빵을 하나도 안 팔고 끝났을 때 (발표자 단축키로 건너뜀). {0} = 날 수, {2} = 총매출")]
        [TextArea(2, 4)] public string leadNoSales = "골목 포장마차가 {0}일 동안 목표 매출을 하루도 빠짐없이 채웠다. 총매출은 {2}. 그런데 붕어빵을 샀다는 사람은 아직 찾지 못했다.";
        [Tooltip("{0} = 다녀간 손님 수, {1} = 만족한 손님 수, {2} = 평판 점수")]
        [TextArea(2, 4)] public string leadCustomers = "다녀간 손님 {0}명 가운데 {1}명이 웃으며 돌아갔고, 동네 평판은 {2}점을 기록했다.";

        [Header("사진 설명")]
        public string caption = "골목을 지킨 포장마차. 가운데가 조수";
        public string captionWithCat = "골목을 지킨 포장마차. 가운데가 조수, 앞은 새 식구 고양이";

        [Header("작은 기사 (황금 붕어빵, 고양이, 단골 선물, 그리고 가장 눈에 띄는 일 하나)")]
        [Tooltip("탄 붕어빵이 이만큼 있으면 기사")]
        public int burntMany = 8;
        [Tooltip("콤보가 이만큼 이어졌으면 기사")]
        public int comboMany = 10;
        [Tooltip("화나서 간 손님 비율이 이 이상이면 기사")]
        [Range(0f, 1f)] public float angryShare = 0.35f;
        [Tooltip("이만큼 굽고 하나도 안 태웠으면 기사")]
        public int noBurntAtLeast = 8;
        [Tooltip("가구를 이만큼 샀으면 기사")]
        public int decorMany = 3;
        public NewsStory[] stories =
        {
            new NewsStory(NewsTopic.CatFamily, "길고양이, 집이 생겼다", "가판대를 맴돌던 길고양이가 붕어빵집의 새 식구가 됐다. 붕어빵 {0}개로 맺은 인연이다. 요즘은 이불 위가 제일 좋다고."),
            new NewsStory(NewsTopic.CatFriend, "길고양이와 단짝 됐다", "가판대를 맴돌던 길고양이가 붕어빵 {0}개에 마음을 열었다. 장사가 끝나면 집까지 따라갈 눈치다."),
            new NewsStory(NewsTopic.CatAlmost, "길고양이 “조금만 더…”", "붕어빵을 {0}번 얻어먹은 길고양이가 아직 마음을 다 열지는 않았다. 이웃들은 “눈빛은 이미 넘어갔다”고 전했다."),
            new NewsStory(NewsTopic.CatHungry, "길고양이 “한 입만…”", "가판대에 놀러 온 길고양이가 끝내 붕어빵을 맛보지 못했다. 고양이는 “다음엔 꼭”이라는 눈빛을 남겼다."),
            new NewsStory(NewsTopic.Golden, "황금 붕어빵 {0}개 나왔다", "노릇하다 못해 번쩍이는 황금 붕어빵이 {0}개 구워졌다. 먹으면 복이 온다는 소문에 골목이 들썩였다."),
            new NewsStory(NewsTopic.GoldenNone, "황금 붕어빵, 전설로 남나", "앞뒤를 딱 좋게 구우면 가끔 나온다는 황금 붕어빵. 이번에는 아무도 보지 못했다."),
            new NewsStory(NewsTopic.Machine, "붕어빵도 자동화 시대", "포장마차에 ‘{0}’ 등장. 저절로 부어지는 반죽에 아이들이 발을 떼지 못했다. 그래도 속은 사장이 직접 넣는다."),
            new NewsStory(NewsTopic.Burnt, "골목에 탄내 소동", "새까맣게 탄 붕어빵이 {0}개. 놀라서 창문을 연 이웃이 배가 고파져 내려왔다고 한다."),
            new NewsStory(NewsTopic.Combo, "뒤집기 달인, {0}번 연속 성공", "딱 좋을 때만 골라 뒤집기를 {0}번 연달아 해냈다. 구경하던 손님들이 박수를 쳤다."),
            new NewsStory(NewsTopic.Angry, "기다리다 돌아선 손님 {0}명", "붕어빵을 기다리다 발길을 돌린 손님이 {0}명이나 됐다. 그래도 냄새는 잊지 못하겠다고."),
            new NewsStory(NewsTopic.NoBurnt, "탄 붕어빵 ‘0개’ 기록", "{0}개를 굽는 동안 태운 것이 하나도 없었다. 비결을 묻자 사장은 “초록불일 때”라고만 답했다."),
            new NewsStory(NewsTopic.Decor, "사장님 방도 화제", "장사로 번 돈으로 방에 들인 물건이 {0}개. 집들이 문의가 이어지고 있다."),
            new NewsStory(NewsTopic.Upgrade, "포장마차가 달라졌다", "장비를 {0}단계 올린 포장마차가 밤 골목에서 제일 반짝인다."),
            new NewsStory(NewsTopic.Regulars, "단골 {0}명의 깜짝 선물", "마지막 날, 단골손님이 선물을 들고 찾아왔다. {1}. 사장은 한참 말을 잇지 못했다고 한다."),
            new NewsStory(NewsTopic.Calm, "내일도 붕어빵 먹기 좋은 날", "내일도 춥겠다. 따뜻한 붕어빵 하나면 괜찮겠다는 예보다."),
        };

        [Header("맨 아래 한마디 (마지막 날 손님 후기, 후기가 없으면 아래 글)")]
        public string quoteTitle = "손님 한마디";
        public string noQuoteTitle = "조수 한마디";
        public string noQuote = "사장님, 내일도 일찍 나올게요!";

        public NewsStory Find(NewsTopic topic) => Array.Find(stories, s => s.topic == topic);
        public NewsHeadline HeadlineFor(int stars) => headlines[Mathf.Clamp(stars - 1, 0, headlines.Length - 1)];
    }
}
