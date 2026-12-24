namespace BungeoppangSim.Core
{
    /// <summary>틀 상태. Empty → BatterBottom → Filled → BatterTop → Baking → Done</summary>
    public enum MoldState
    {
        Empty,        // 비어 있음
        BatterBottom, // 아래 반죽을 부음 (속 넣기 대기)
        Filled,       // 속을 넣음 (위 반죽 대기)
        BatterTop,    // 위 반죽을 붓는 중
        Baking,       // 굽는 중 (뒤집기 가능, 꺼내기 가능 = 덜 익음)
        Done          // 앞뒤 모두 익음 (계속 두면 탐)
    }

    public enum FillingType
    {
        None,
        RedBean,    // 팥
        Custard,    // 슈크림
        SweetPotato // 고구마 (새 메뉴, DaySettings.newMenuDay부터)
    }

    /// <summary>굽기 정도 판정. 0.7 미만 덜 익음 / 0.7~1.0 딱 좋음 / 1.0~1.2 진함 / 1.2 초과 탐</summary>
    public enum CookLevel
    {
        Undercooked,
        Perfect,
        Overcooked,
        Burnt
    }

    /// <summary>플레이어가 손에 든 도구. 반죽·속 통을 클릭해서 고름</summary>
    public enum HandTool
    {
        None,
        Batter,
        RedBean,
        Custard,
        SweetPotato
    }

    public static class HandToolExtensions
    {
        public static FillingType ToFilling(this HandTool tool)
        {
            switch (tool)
            {
                case HandTool.RedBean: return FillingType.RedBean;
                case HandTool.Custard: return FillingType.Custard;
                case HandTool.SweetPotato: return FillingType.SweetPotato;
                default: return FillingType.None;
            }
        }
    }
}
