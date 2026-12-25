using UnityEngine;
using C = BungeoppangSim.Core.EditorTools.LowPolyCounter;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 가판대 겉모습 (GameSceneBuilder.BuildStall이 재료 통까지 만든 뒤에 부름).
    /// 플레이어가 보는 앞면(-Z)에 천·공구 걸이·메뉴판·상자를 둠. 전부 꾸밈이라 Collider가 없어서 조준·클릭을 막지 않음.
    /// 플레이어는 z -1.55 뒤로만 걸으므로 소품은 그보다 안쪽에
    /// </summary>
    internal static class CounterBuilder
    {
        private static readonly Color[] Boards = { new Color(0.6f, 0.42f, 0.27f), new Color(0.67f, 0.48f, 0.31f), new Color(0.54f, 0.37f, 0.24f) };

        private static readonly Color ClothColor = new Color(0.27f, 0.42f, 0.48f);

        public static void Build(Transform counter, Transform sweetPotatoStation)
        {
            Material dark = L.Mat("CounterTop", L.CounterTop);
            L.Part("Body", counter, L.Cube, L.Mat("CounterGap", new Color(0.26f, 0.17f, 0.12f), outline: 0f), new Vector3(0f, -0.55f, 0f), scale: new Vector3(8.9f, 0.9f, 2.28f));
            L.Part("Top", counter, L.CounterPlanks, dark);
            for (int i = 0; i < Boards.Length; i++)
            {
                Material wood = L.Mat($"CounterBoard{i}", Boards[i], outline: 0.5f);
                L.Part("Boards", counter, C.Planks(i, false), wood);
                L.Part("BoardsBack", counter, C.Planks(i, true), wood);
            }
            L.Part("Frame", counter, C.Frame, dark);
            L.Part("Nails", counter, C.Nails, L.Mat("MoldIron", L.Iron, 0.35f), Vector3.zero);
            L.Part("ClothA", counter, C.Cloth(false), L.Mat("CounterClothA", ClothColor, outline: 0.7f));
            L.Part("ClothB", counter, C.Cloth(true), L.Mat("CounterClothB", new Color(0.93f, 0.87f, 0.75f), outline: 0.7f));

            BuildDrips(counter);
            BuildTools(GameSceneBuilder.Empty("Tools", counter, new Vector3(-0.64f, -0.4f, C.Front - 0.17f)));
            BuildMenu(GameSceneBuilder.Empty("Menu", counter, new Vector3(0.86f, -0.99f, -1.54f)), sweetPotatoStation);
            BuildSupplies(counter);
        }

        // 틀 사이와 반죽 통 앞에 조금씩
        private static void BuildDrips(Transform counter)
        {
            Material batter = L.Mat("CounterDrip", L.Batter, 0.3f, outline: 0f);
            (float x, int shape)[] drips = { (-1.4f, 0), (1.42f, 1), (3.2f, 2) };
            foreach ((float x, int shape) in drips) L.Part("Drip", counter, C.Drip(shape), batter, new Vector3(x, 0f, -1.243f));
        }

        // 가운데 칸 왼쪽: 봉에 수건과 도구
        private static void BuildTools(Transform t)
        {
            Material steel = L.Mat("WarmerSteel", L.Steel, 0.5f), wood = L.Mat("CounterToolWood", new Color(0.72f, 0.5f, 0.3f));
            L.Part("Rail", t, L.Rod6, steel, euler: new Vector3(0f, 0f, 90f), scale: new Vector3(0.035f, 1.54f, 0.035f));
            L.Part("RailEnds", t, C.RailEnds, L.Mat("MoldIron", L.Iron, 0.35f));
            Transform towel = GameSceneBuilder.Empty("Towel", t, new Vector3(-0.42f, 0f, 0f));
            L.Part("Cloth", towel, C.Towel(false), L.Mat("CounterTowel", new Color(0.95f, 0.93f, 0.88f), outline: 0.7f));
            L.Part("Stripe", towel, C.Towel(true), L.Mat("CounterClothA", ClothColor, outline: 0.7f));

            Transform Hang(string name, float x, float lean)
            {
                Transform h = GameSceneBuilder.Empty(name, t, new Vector3(x, 0f, 0f));
                L.Part("Hook", h, C.Hook, steel);
                Transform tool = GameSceneBuilder.Empty("Tool", h, new Vector3(0f, -0.075f, -0.034f));
                tool.localEulerAngles = new Vector3(0f, 0f, lean); // 조금씩 다르게 기울어져 걸림
                return tool;
            }
            Transform tongs = Hang("Tongs", -0.02f, 3f);
            L.Part("Steel", tongs, C.Tongs, steel);
            L.Part("Grip", tongs, C.TongsGrip, L.Mat("CounterGrip", new Color(0.72f, 0.26f, 0.22f)));
            Transform brush = Hang("Brush", 0.2f, -4f);
            L.Part("Handle", brush, C.Handle, wood);
            L.Part("Band", brush, C.BrushBand, steel);
            L.Part("Bristles", brush, C.Bristles, L.Mat("CounterBristle", new Color(0.95f, 0.84f, 0.55f)));
            Transform pick = Hang("Pick", 0.39f, 2f);
            L.Part("Handle", pick, C.Handle, wood);
            L.Part("Steel", pick, C.Pick, steel);
            L.Part("Steel", Hang("Ladle", 0.6f, -3f), C.Ladle, steel);
        }

        // 가운데 칸 오른쪽: 비스듬히 세운 칠판 메뉴판. 고구마 줄은 고구마 통의 자식이라 새 메뉴가 나오는 날 같이 나타남
        private static void BuildMenu(Transform t, Transform sweetPotatoStation)
        {
            t.localEulerAngles = new Vector3(24f, -4f, 0f);
            L.Part("Frame", t, C.MenuFrame, L.Mat("CounterToolWood", new Color(0.72f, 0.5f, 0.3f)));
            L.Part("Slate", t, L.Cube, L.Mat("CounterSlate", new Color(0.17f, 0.27f, 0.24f), outline: 0f), new Vector3(0f, C.MenuHeight * 0.5f, 0.01f),
                scale: new Vector3(C.MenuWidth - 0.06f, C.MenuHeight - 0.06f, 0.02f));
            Material chalk = L.Mat("CounterChalk", new Color(0.96f, 0.95f, 0.9f), outline: 0f);
            L.Part("Chalk", t, C.MenuChalk(false), chalk, new Vector3(0f, 0f, -0.004f));
            L.Part("Title", t, L.Fish, L.Mat("Bungeoppang", L.Baked, 0.3f), new Vector3(0f, 0.592f, -0.004f), EquipmentModels.FacingFish, new Vector3(0.13f, 0.08f, 0.13f));
            MenuFish(t, 0, new Color(0.7f, 0.28f, 0.24f));
            MenuFish(t, 1, L.Custard);

            Transform later = GameSceneBuilder.Empty("MenuRow", t, Vector3.zero);
            L.Part("Chalk", later, C.MenuChalk(true), chalk, new Vector3(0f, 0f, -0.004f));
            MenuFish(later, 2, new Color(0.72f, 0.47f, 0.78f));
            later.SetParent(sweetPotatoStation, true);
        }

        private static void MenuFish(Transform board, int row, Color color) =>
            L.Part("Fish", board, L.Fish, L.Mat($"CounterMenuFish{row}", color, outline: 0.6f), new Vector3(-0.29f, C.MenuRowY(row), -0.004f), EquipmentModels.FacingFish, new Vector3(0.16f, 0.08f, 0.16f));

        // 바닥: 왼쪽에 밀가루 포대와 가스통, 오른쪽에 봉투 상자와 팥 깡통
        private static void BuildSupplies(Transform counter)
        {
            Transform t = GameSceneBuilder.Empty("Supplies", counter, new Vector3(0f, -1f, -1.38f));
            Material paper = L.Mat("CounterSack", new Color(0.9f, 0.83f, 0.68f)), wood = L.Mat("CounterCrate", new Color(0.7f, 0.5f, 0.31f));
            void Sack(float x, float yaw, float size)
            {
                Transform s = GameSceneBuilder.Empty("Sack", t, new Vector3(x, 0f, 0f));
                s.localEulerAngles = new Vector3(0f, yaw, 0f);
                s.localScale = Vector3.one * size;
                L.Part("Bag", s, C.Sack, paper);
                L.Part("Tie", s, C.SackTie, L.Mat("CounterGrip", new Color(0.72f, 0.26f, 0.22f)));
                L.Part("Mark", s, L.Fish, L.Mat("CounterClothA", ClothColor, outline: 0.7f), new Vector3(0f, 0.2f, -0.172f), EquipmentModels.FacingFish, new Vector3(0.26f, 0.04f, 0.26f));
            }
            Sack(-2.0f, 10f, 0.95f);
            Sack(-2.52f, -12f, 1f);

            Transform gas = GameSceneBuilder.Empty("Gas", t, new Vector3(-3.25f, 0f, 0f));
            L.Part("Body", gas, C.GasBody, L.Mat("CounterGas", new Color(0.62f, 0.65f, 0.68f), 0.3f));
            L.Part("Top", gas, C.GasTop, L.Mat("CounterGasTop", new Color(0.42f, 0.44f, 0.48f), 0.3f));

            Transform crate = GameSceneBuilder.Empty("BagCrate", t, new Vector3(2.12f, 0f, 0f));
            crate.localEulerAngles = new Vector3(0f, 6f, 0f);
            L.Part("Crate", crate, C.Crate, wood);
            L.Part("Bags", crate, C.PaperBags, L.Mat("CounterPaperBag", new Color(0.95f, 0.82f, 0.6f)), new Vector3(0f, 0.03f, 0f));

            Material steel = L.Mat("WarmerSteel", L.Steel, 0.5f), label = L.Mat("CounterCanLabel", new Color(0.62f, 0.24f, 0.2f), outline: 0f);
            void Can(Vector3 at)
            {
                L.Part("Can", t, C.Can, steel, at);
                L.Part("CanLabel", t, C.CanLabel, label, at);
            }
            Can(new Vector3(2.85f, 0f, 0.02f));
            Can(new Vector3(3.16f, 0f, 0.05f));
            Can(new Vector3(3.01f, 0.34f, 0.04f));
        }
    }
}
