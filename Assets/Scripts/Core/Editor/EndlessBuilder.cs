using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>계속 장사 모드: 하루 진행(Game)에 자릿세와 저장을 붙이고 화면에 연결 (GameSceneBuilder가 마지막에 부름)</summary>
    internal static class EndlessBuilder
    {
        public static void Build(EndlessSettings settings, DayManager day, HomeTrip home, HomeShop shop, StallWorkshop workshop, PresenterKeys presenter, GameUI ui)
        {
            GameSceneBuilder.Link(day, "endless", settings);
            var rent = day.gameObject.AddComponent<StallRent>();
            GameSceneBuilder.Link(rent, "settings", settings);
            GameSceneBuilder.Link(rent, "dayManager", day);
            GameSceneBuilder.Link(rent, "shop", shop);
            GameSceneBuilder.Link(presenter, "rent", rent);
            GameSceneBuilder.Link(ui, "rent", rent);

            var save = day.gameObject.AddComponent<GameSave>();
            GameSceneBuilder.Link(save, "dayManager", day);
            GameSceneBuilder.Link(save, "home", home);
            GameSceneBuilder.Link(save, "shop", shop);
            GameSceneBuilder.Link(save, "workshop", workshop);
            GameSceneBuilder.Link(ui, "save", save);
        }
    }
}
