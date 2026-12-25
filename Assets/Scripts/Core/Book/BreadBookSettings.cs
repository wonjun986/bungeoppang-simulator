using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>도감에 실리는 붕어빵. 에셋에 번호로 저장되니 새 것은 맨 뒤에 추가</summary>
    public enum BreadKind
    {
        RedBean,     // 팥
        Custard,     // 슈크림
        SweetPotato, // 고구마
        Perfect,     // 앞뒤 다 딱 좋음
        Crispy,      // 한쪽이라도 조금 더 구움 (타지는 않음)
        Undercooked, // 한쪽이라도 덜 익음
        Burnt,       // 한쪽이라도 탐
        Winged,      // 반죽이 넘침
        Golden       // 황금
    }

    /// <summary>도감 한 칸</summary>
    [Serializable]
    public class BreadEntry
    {
        public BreadKind kind;
        public string name;
        [Tooltip("만든 뒤에 보이는 설명")]
        [TextArea(1, 2)] public string text;
        [Tooltip("아직 못 만들었을 때 보이는 귀띔")]
        [TextArea(1, 2)] public string hint;
        [Tooltip("붕어빵 색 (벽과 창 둘 다)")]
        public Color body = Color.white;
        [Tooltip("붕어빵 뒤 판 색")]
        public Color plate = Color.gray;

        public BreadEntry(BreadKind kind, string name, string text, string hint, Color body, Color plate)
        {
            this.kind = kind;
            this.name = name;
            this.text = text;
            this.hint = hint;
            this.body = body;
            this.plate = plate;
        }
    }

    /// <summary>붕어빵 도감. 에셋은 Assets/Data/BreadBookSettings (Create > Bungeoppang > Bread Book Settings). 칸을 바꾸면 "게임 씬에 적용"으로 벽도 다시 만들기</summary>
    [CreateAssetMenu(fileName = "BreadBookSettings", menuName = "Bungeoppang/Bread Book Settings")]
    public class BreadBookSettings : ScriptableObject
    {
        private static readonly Color Baked = new Color(0.95f, 0.65f, 0.2f);

        public bool bookEnabled = true;
        [Tooltip("새 칸이 채워졌다는 알림이 떠 있는 시간 (초)")]
        public float toastSeconds = 3.2f;
        [Tooltip("집에 오면 새 붕어빵이 벽에 하나씩 붙는 간격 (초)")]
        public float popGap = 0.3f;
        [Tooltip("붙을 때 톡 커지는 시간 (초)")]
        public float popSeconds = 0.35f;
        [Tooltip("벽에는 3칸씩 이 순서로 걸림")]
        public BreadEntry[] entries =
        {
            new BreadEntry(BreadKind.RedBean, "팥 붕어빵", "꼬리 끝까지 팥이 가득!", "팥을 넣어서 구워 봐요", Baked, new Color(0.62f, 0.27f, 0.22f)),
            new BreadEntry(BreadKind.Custard, "슈크림 붕어빵", "한 입에 노란 크림이 주르륵", "슈크림을 넣어서 구워 봐요", Baked, new Color(1f, 0.86f, 0.42f)),
            new BreadEntry(BreadKind.SweetPotato, "고구마 붕어빵", "보랏빛 속에 노란 고구마가 콕콕", "새 메뉴가 나오는 날을 기다려요", Baked, new Color(0.62f, 0.4f, 0.68f)),
            new BreadEntry(BreadKind.Perfect, "딱 좋은 붕어빵", "앞도 뒤도 노릇노릇. 이 맛에 굽지!", "초록 불일 때 뒤집고 꺼내요", new Color(0.93f, 0.6f, 0.18f), new Color(0.55f, 0.76f, 0.45f)),
            new BreadEntry(BreadKind.Crispy, "바삭한 붕어빵", "조금 더 구워서 겉이 바사삭", "초록 불보다 조금 더 기다려요", new Color(0.62f, 0.36f, 0.14f), new Color(0.93f, 0.62f, 0.32f)),
            new BreadEntry(BreadKind.Undercooked, "덜 익은 붕어빵", "말랑말랑… 아직 반죽 맛이 나요", "성격이 급하면 만들 수 있어요", new Color(1f, 0.91f, 0.64f), new Color(0.5f, 0.68f, 0.82f)),
            new BreadEntry(BreadKind.Burnt, "탄 붕어빵", "새까맣지만 길고양이는 좋아해요", "깜빡 잊고 놔두면…?", new Color(0.17f, 0.13f, 0.12f), new Color(0.76f, 0.72f, 0.68f)),
            new BreadEntry(BreadKind.Winged, "날개 붕어빵", "넘친 반죽이 바삭한 날개가 됐어요", "반죽을 넘치게 부으면…?", new Color(0.95f, 0.65f, 0.2f), new Color(0.46f, 0.62f, 0.7f)),
            new BreadEntry(BreadKind.Golden, "황금 붕어빵", "만나면 복이 온다는 전설의 맛", "딱 좋게 구우면 가끔 나와요", new Color(1f, 0.72f, 0.12f), new Color(0.72f, 0.25f, 0.28f)),
        };
    }
}
