using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>계속 장사 모드: 하루 진행(Game)에 자릿세를 붙이고 화면에 연결 (GameSceneBuilder가 마지막에 부름)</summary>
    internal static class EndlessBuilder
    {
        public static StallRent Build(EndlessSettings settings, DayManager day, HomeShop shop, PresenterKeys presenter, GameUI ui)
        {
            GameSceneBuilder.Link(day, "endless", settings);
            var rent = day.gameObject.AddComponent<StallRent>();
            GameSceneBuilder.Link(rent, "settings", settings);
            GameSceneBuilder.Link(rent, "dayManager", day);
            GameSceneBuilder.Link(rent, "shop", shop);
            GameSceneBuilder.Link(presenter, "rent", rent);
            GameSceneBuilder.Link(ui, "rent", rent);
            return rent;
        }
    }
}
