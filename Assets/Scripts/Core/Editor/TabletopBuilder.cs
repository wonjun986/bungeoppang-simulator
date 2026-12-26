using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using T = BungeoppangSim.Core.EditorTools.LowPolyTabletop;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 가판대 위 물건의 겉모습 (GameSceneBuilder가 Collider와 스크립트를 단 뒤에 부름). 겉모습만 있고 Collider는 없음.
    /// 틀과 보온통은 단계마다 바뀌어서 EquipmentModels가 만듦
    /// </summary>
    internal static class TabletopBuilder
    {
        private static Material Wood() => L.Mat("CounterToolWood", new Color(0.72f, 0.5f, 0.3f));
        private static Material Steel() => L.Mat("WarmerSteel", L.Steel, 0.5f);
        private static Material Iron() => L.Mat("MoldIron", L.Iron, 0.35f);

        // ---- 재료 그릇 ----
        public static void Station(Transform root, HandTool tool)
        {
            (Color fill, Color band) = Colors(tool);
            L.Part("Bowl", root, T.Bowl, L.Mat("Ceramic", L.Ceramic, 0.45f));
            L.Part("Band", root, T.BowlBand, L.Mat($"BowlBand{tool}", band, 0.45f, outline: 0f));
            Material fillMat = L.Mat($"{tool}StationFill", fill, 0.3f, outline: 0f);
            Mesh fillMesh = tool == HandTool.Batter ? T.BatterFill : tool == HandTool.Custard ? T.CustardFill : T.PasteFill;
            L.Part("Fill", root, fillMesh, fillMat);
            if (tool == HandTool.RedBean) L.Part("Beans", root, T.Beans, L.Mat("BeanDark", L.BeanDark, 0.4f, outline: 0.5f));
            if (tool == HandTool.SweetPotato) L.Part("Chunks", root, T.PotatoCubes, L.Mat("SweetPotatoChunk", L.SweetPotatoChunk, 0.3f, outline: 0.6f));
            if (tool == HandTool.Batter)
            {
                L.Part("Drip", root, T.BatterDrip, L.Mat("CounterDrip", L.Batter, 0.3f, outline: 0f));
                Transform ladle = Utensil(root, new Vector3(0.024f, 0.262f, 0f), 12f);
                L.Part("Steel", ladle, T.Ladle, Steel());
                L.Part("Batter", ladle, T.LadleFill, fillMat);
            }
            else
            {
                Transform scoop = Utensil(root, new Vector3(0.05f, 0.285f, 0f), tool == HandTool.RedBean ? 24f : tool == HandTool.Custard ? -8f : 14f);
                L.Part("Steel", scoop, T.Scoop, Steel());
            }
        }

        // 손잡이는 돈통 쪽(+X)으로 기울여서 그릇 안과 틀을 안 가림
        private static Transform Utensil(Transform root, Vector3 pos, float yaw)
        {
            Transform t = GameSceneBuilder.Empty("Utensil", root, pos);
            t.localEulerAngles = new Vector3(0f, yaw, 0f);
            L.Part("Grip", t, T.ToolGrip, Wood());
            return t;
        }

        private static (Color fill, Color band) Colors(HandTool tool)
        {
            switch (tool)
            {
                case HandTool.RedBean: return (L.RedBean, new Color(0.66f, 0.22f, 0.2f));
                case HandTool.Custard: return (L.Custard, new Color(0.93f, 0.66f, 0.2f));
                case HandTool.SweetPotato: return (L.SweetPotato, new Color(0.56f, 0.36f, 0.68f));
                default: return (L.Batter, L.BowlBlue);
            }
        }

        // ---- 돈통 ----
        public static void CashBox(Transform t)
        {
            L.Part("Body", t, T.CashBoxBody, L.Mat("CashBox", L.CashBox, 0.3f));
            L.Part("Lid", t, T.CashBoxLid, L.Mat("CashBoxLid", L.CashBoxLid, 0.3f));
            L.Part("Trim", t, T.CashBoxTrim, Iron());
            L.Part("Slot", t, T.CashBoxHoles, L.Mat("Dark", L.Dark, outline: 0f));
            L.Part("Emblem", t, T.CashBoxEmblem, L.Mat("Coin", L.Coin, 0.55f, outline: 0.6f));
        }

        // ---- 돈 ----
        /// <summary>동전을 아래부터 하나씩 쌓음 (조금씩 어긋나게). 돌려주는 순서대로 금액만큼 보임</summary>
        public static GameObject[] Coins(Transform stack, int count)
        {
            Material gold = L.Mat("Coin", L.Coin, 0.55f, outline: 0.6f);
            var rnd = new System.Random(4);
            var coins = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 slip = i == 0 ? Vector3.zero : new Vector3((float)rnd.NextDouble() - 0.5f, 0f, (float)rnd.NextDouble() - 0.5f) * 0.05f;
                coins[i] = L.Part($"Coin{i + 1}", stack, T.Coin, gold, slip + Vector3.up * T.CoinHeight * i, new Vector3(0f, (float)rnd.NextDouble() * 50f - 25f, 0f));
            }
            return coins;
        }

        /// <summary>손님이 낸 지폐</summary>
        public static void Bill(Transform t)
        {
            var turn = new Vector3(0f, 12f, 0f);
            L.Part("Paper", t, T.BillPaper, L.Mat("Bill", L.Bill, 0.2f), euler: turn);
            L.Part("Ink", t, T.BillPrint(true), L.Mat("BillInk", L.BillInk, 0.2f, outline: 0f), euler: turn);
        }

        // ---- 거스름돈 접시 ----
        public static void ChangeTray(Transform t)
        {
            L.Part("Tray", t, T.ChangeTray, Wood());
            L.Part("Felt", t, T.ChangeTrayFelt, L.Mat("ChangeTrayFelt", new Color(0.2f, 0.34f, 0.3f), outline: 0f));
        }

        /// <summary>1,000원 지폐 더미</summary>
        public static void Bills(Transform t)
        {
            Material blue = L.Mat("BillBlue", L.BillBlue, 0.2f, outline: 0.6f);
            const int count = 5;
            const float size = 0.7f, lift = 0.018f;
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector3(0f, 0.024f + i * lift, 0f);
                var turn = new Vector3(0f, (i % 2 == 0 ? 1f : -1f) * (3f + i * 1.5f), 0f);
                var scale = new Vector3(size, 0.95f, size);
                L.Part("Bill", t, T.BillFlat, blue, pos, turn, scale);
                if (i == count - 1) L.Part("Ink", t, T.BillPrint(false), L.Mat("BillBlueInk", new Color(0.24f, 0.36f, 0.58f), outline: 0f), pos, turn, scale);
            }
        }

        /// <summary>은색 동전 두 줄 (500원은 크고 100원은 작음)</summary>
        public static void SilverCoins(Transform t, int each, float radius, float height)
        {
            Material silver = L.Mat("Silver", L.Silver, 0.6f, outline: 0.6f);
            var scale = new Vector3(radius / 0.18f, height / T.CoinHeight, radius / 0.18f);
            for (int side = 0; side < 2; side++)
            for (int i = 0; i < each - side; i++) // 뒷줄이 한 개 낮음
            {
                float s = side == 0 ? -1f : 1f;
                L.Part("Coin", t, T.Coin, silver, new Vector3(s * radius * 0.55f + (i % 2) * 0.006f, 0.023f + i * height, -s * radius * 1.02f), new Vector3(0f, (i * 37 + side * 23) % 50 - 25f, 0f), scale);
            }
        }

        // ---- 윗면 나무판 ----
        public static void CounterTop(Transform counter)
        {
            Color[] tones = { L.CounterTop, new Color(0.54f, 0.37f, 0.23f), new Color(0.46f, 0.31f, 0.19f) };
            for (int i = 0; i < tones.Length; i++)
                L.Part("Top", counter, T.CounterPlanks(i), L.Mat(i == 0 ? "CounterTop" : $"CounterTop{i}", tones[i]));
            L.Part("Grain", counter, T.CounterGrain, L.Mat("CounterGrain", new Color(0.38f, 0.25f, 0.155f), outline: 0f));
            L.Part("TopNails", counter, T.CounterTopNails, L.Mat("CounterTopNails", new Color(0.34f, 0.31f, 0.32f), 0.4f, outline: 0f));
        }
    }
}
