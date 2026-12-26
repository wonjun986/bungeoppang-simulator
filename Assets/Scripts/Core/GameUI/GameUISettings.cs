using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 게임 화면 UI(HUD·타이틀·결과·업그레이드·엔딩) 수치와 색. 에셋은 Assets/Data/GameUISettings
    /// (Create > Bungeoppang > Game UI Settings). Play 중에 바꾼 색·글자는 다음 화면부터 반영.
    /// </summary>
    [CreateAssetMenu(fileName = "GameUISettings", menuName = "Bungeoppang/Game UI Settings")]
    public class GameUISettings : ScriptableObject
    {
        [Header("글꼴")]
        [Tooltip("비워두면 컴퓨터의 한글 글꼴(맑은 고딕 등)을 씀. 다른 글꼴을 쓰려면 .ttf를 Assets/Data/Fonts에 넣고 여기 연결")]
        public Font font;
        [Tooltip("원래 굵은 글꼴이면 켬 (주아처럼 굵기가 하나뿐인 글꼴). 굵게를 한 번 더 하지 않아서 글자가 안 뭉개짐")]
        public bool fontIsHeavy = true;
        [Tooltip("줄 간격")]
        [Range(0.8f, 1.5f)] public float fontLineSpacing = 1.02f;
        [Tooltip("화면 기준 해상도 (이 크기 기준으로 글자·패널 크기를 맞춤)")]
        public Vector2 referenceResolution = new Vector2(1920f, 1080f);

        [Header("타이틀")]
        public string gameTitle = "붕어빵 시뮬레이터";
        public string gameSubtitle = "포장마차에서 5일 동안 목표 매출을 채워요";
        [TextArea(4, 8)]
        public string howToPlay =
            "1. 반죽 통을 누르고, 틀을 꾹 눌러 반죽을 부어요\n" +
            "2. 팥·슈크림 통을 누르고 틀을 눌러 속을 넣은 뒤, 반죽을 한 번 더\n" +
            "3. 틀 위 타이머가 초록색이 되면 눌러서 뒤집고, 끌어서 꺼내요\n" +
            "4. 손님에게 끌어다 줘요. 돈은 조수가 챙기고, 거스름돈만 직접 줘요\n" +
            "5. 식으면 값이 떨어져요. 보온통에 넣으면 천천히 식어요";

        [Header("타이틀 꾸미기")]
        [Tooltip("타이틀 화면 맨 아래 한 줄")]
        public string titleFooter = "마우스: 둘러보기·조작  ·  WASD: 걷기  ·  휠: 가까이 보기  ·  Esc: 일시정지";
        [Tooltip("천막 줄무늬 진한 색")]
        public Color awning = new Color(0.8f, 0.2f, 0.16f);
        [Tooltip("천막 줄무늬 밝은 색")]
        public Color awningLight = new Color(1f, 0.95f, 0.86f);
        [Tooltip("하는 법 칸 바탕")]
        public Color titleStepsPanel = new Color(0.97f, 0.89f, 0.75f);
        [Tooltip("타이틀일 때 화면 어둡게 (가장자리는 따로 더 어두워짐)")]
        public Color titleDim = new Color(0f, 0f, 0f, 0.25f);
        [Tooltip("타이틀 뒤 눈송이 수 (0이면 안 내림)")]
        public int titleSnowflakes = 60;

        [Header("영업 중 화면")]
        [Tooltip("화면 아래 조작법 한 줄")]
        public bool showControlsHint = true;
        public string controlsHint = "마우스: 둘러보기  ·  WASD: 걷기  ·  왼쪽 꾹: 반죽 붓기  ·  클릭: 통·속 넣기·뒤집기·돈  ·  끌기: 꺼내기·보관·서빙  ·  휠: 가까이  ·  Esc: 일시정지";
        [Tooltip("집에 가는 길·집 안에서 화면 아래 조작법 한 줄")]
        public string homeControlsHint = "마우스: 둘러보기  ·  WASD: 걷기  ·  클릭: 문·이불 누르기  ·  Esc: 일시정지";
        [Tooltip("하루 시작·마감 등 가운데 알림이 떠 있는 시간 (초)")]
        public float bannerSeconds = 2.5f;
        [Tooltip("장사 도중 자주 뜨는 알림(오늘의 도전 성공)이 떠 있는 시간 (초). 손님 주문을 오래 안 가리게")]
        public float shortBannerSeconds = 1.5f;
        [Tooltip("남은 시간이 이 초 이하면 시계가 빨갛게")]
        public float hurrySeconds = 10f;

        [Header("틀 디버그 표시 (F3)")]
        [Tooltip("F3으로 틀 상태·반죽량·굽기 수치 표시를 켜고 끌 수 있음")]
        public bool allowMoldDebug = true;
        [Tooltip("Play하자마자 틀 디버그 표시를 켬")]
        public bool moldDebugOnAtStart = false;

        [Header("색")]
        public Color panel = new Color(0.17f, 0.11f, 0.08f, 0.82f);
        public Color card = new Color(1f, 0.96f, 0.88f, 0.97f);
        [Tooltip("업그레이드 카드 바탕")]
        public Color upgradeCard = new Color(0.42f, 0.26f, 0.16f);
        public Color cardText = new Color(0.25f, 0.16f, 0.1f);
        public Color text = new Color(1f, 0.96f, 0.88f);
        public Color accent = new Color(0.95f, 0.55f, 0.15f);
        public Color good = new Color(0.36f, 0.72f, 0.33f);
        public Color bad = new Color(0.86f, 0.3f, 0.25f);
        public Color dim = new Color(0f, 0f, 0f, 0.55f);
        public Color barBack = new Color(0f, 0f, 0f, 0.35f);
        [Tooltip("눈 오는 날 표시")]
        public Color snow = new Color(0.36f, 0.55f, 0.82f);

        [Tooltip("황금 붕어빵 글자")]
        public Color golden = new Color(1f, 0.82f, 0.25f);

        [Tooltip("단골손님 이름표와 ♥")]
        public Color regular = new Color(0.86f, 0.36f, 0.5f);

        [Header("도구 색 (손에 든 것 표시)")]
        public Color batterColor = new Color(1f, 0.93f, 0.72f);
        public Color redBeanColor = new Color(0.45f, 0.16f, 0.12f);
        public Color custardColor = new Color(1f, 0.86f, 0.42f);
        [Tooltip("고구마 (새 메뉴, 자색 고구마)")]
        public Color sweetPotatoColor = new Color(0.58f, 0.32f, 0.62f);

        /// <summary>속 종류 색 (주문 칸·손에 든 것)</summary>
        public Color FillingColor(FillingType f) =>
            f == FillingType.RedBean ? redBeanColor : f == FillingType.Custard ? custardColor : f == FillingType.SweetPotato ? sweetPotatoColor : batterColor;

        /// <summary>속 종류 이름</summary>
        public static string FillingName(FillingType f) =>
            f == FillingType.RedBean ? "팥" : f == FillingType.Custard ? "슈크림" : f == FillingType.SweetPotato ? "고구마" : "빈";
    }
}
