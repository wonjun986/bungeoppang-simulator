using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 조준점 아래 안내 (GameUI가 만들고 매 프레임 Tick). 지금 누르면 무엇이 되는지 + 상태를 한두 줄로 보여줌.
    /// 예) 틀: "꾹: 반죽 붓기", 붓는 중 "반죽 85% · 적당", 굽는 중 "클릭: 뒤집기 · 끌기: 꺼내기" (굽기 정도는 틀 위 타이머 BakeTimerView)
    ///     통: "팥 들기", 붕어빵: "집기 / 팥 · 딱 좋음 · 따뜻함", 돈: "돈 걷기 1,200원", 들고 있을 때: "보온통에 넣기" / "건네기"
    ///     집 문·이불: "문 열고 들어가기" (멀면 "더 가까이 가요"), 집 꾸미기: "TV 사서 놓기 15,000원" / "3,000원 모자라요"
    /// 틀 타이머나 금액 표시와 겹치면 그 아래로 비킴 (LabelLayout).
    /// 틀에서 지금 도구로 할 게 없으면 다음에 할 일을 알려줌 ("팥·슈크림 통을 눌러 속을 들어요").
    /// </summary>
    internal class AimHintView
    {
        private const float MaxRayDistance = 100f;
        private static readonly Vector2 Home = new Vector2(0f, -34f); // 조준점 바로 아래

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly Image panel;
        private readonly Text text;

        public AimHintView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;
            panel = UIKit.Panel(canvas, "AimHint", new Color(0f, 0f, 0f, 0.55f));
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), Home, new Vector2(520f, 50f));
            text = UIKit.Label(panel.transform, "Text", "", 26, Color.white);
            text.rectTransform.Stretch(6f);
            var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = UIKit.Column(panel.gameObject, 0f, new RectOffset(22, 22, 8, 8), TextAnchor.MiddleCenter);
            layout.childForceExpandWidth = false;
            panel.gameObject.SetActive(false);
        }

        /// <summary>playing = 조작하는 중 (장사 중, 집에 가는 길, 집 안)</summary>
        public void Tick(bool playing)
        {
            FirstPersonCamera look = ui.Look;
            bool active = playing && ui.Input.InputEnabled && (look == null || look.CursorLocked);
            string hint = active ? BuildHint() : null;
            bool show = !string.IsNullOrEmpty(hint);
            if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            if (!show)
            {
                ui.Labels.Forget(panel.rectTransform);
                return;
            }
            if (text.text != hint)
            {
                text.text = hint;
                LayoutRebuilder.ForceRebuildLayoutImmediate(panel.rectTransform); // 비킬 자리를 새 크기로 재게
            }
            panel.rectTransform.anchoredPosition = Home;
            ui.Labels.PlaceBelow(panel.rectTransform);
            ui.Labels.Take(panel.rectTransform);
        }

        private string BuildHint()
        {
            InteractionController input = ui.Input;
            Component target = input.AimTarget;

            Bungeoppang held = input.Held;
            if (held != null)
            {
                string info = Describe(held);
                if (target is Warmer w) return (w.IsFull ? Bad("보온통이 꽉 찼어요") : "보온통에 넣기") + "\n" + info;
                if (target is StreetCat cat)
                {
                    if (held.IsGolden) return Bad("황금 붕어빵은 손님에게 팔아요") + "\n" + info;
                    if (!cat.Accepts(held)) return info;
                    return (IsSellable(held) ? "고양이에게 주기  ·  아직 팔 수 있는 붕어빵이에요" : "고양이에게 주기") + "\n" + info;
                }
                if (target is Customer c)
                {
                    if (c.Order != null && c.Order.Remaining(held.Filling) > 0) return "건네기\n" + info;
                    return Bad($"이 손님은 {Name(held.Filling)}을(를) 더 안 시켰어요") + "\n" + info;
                }
                return info;
            }

            if (input.SpotsOnly)
            {
                if (target is ClickSpot spot) return DecorHint(spot) ?? $"클릭: {spot.ActionText}";
                ClickSpot far = Raycast<ClickSpot>();
                return far != null && far.Available ? $"{far.Label}: 더 가까이 가요" : null;
            }

            switch (target)
            {
                case ToolStation station:
                    return station.Tool == input.CurrentTool ? $"{Name(station.Tool)} 들고 있음" : $"{Name(station.Tool)} 들기";
                case ChangeCoin coin:
                {
                    ChangeMaker cm = input.ChangeMaker;
                    int left = cm != null ? cm.Remaining : 0;
                    string give = $"클릭: {UIKit.Won(coin.Value)} 거슬러 주기";
                    return coin.Value > left
                        ? Bad($"{give} ({UIKit.Won(coin.Value - left)} 더 주게 돼요)") + $"\n남은 거스름돈 {UIKit.Won(left)}"
                        : $"{give}\n남은 거스름돈 {UIKit.Won(left)}";
                }
                case Money money:
                {
                    if (!money.NeedsChange) return $"돈 걷기  {UIKit.Won(money.Amount)}";
                    ChangeMaker cm = input.ChangeMaker;
                    if (cm == null) return $"돈 걷기  {UIKit.Won(money.Amount)}";
                    if (cm.Current == money) return "거스름돈 주는 중: 가운데 오른쪽 접시의 돈을 눌러요";
                    if (cm.IsActive) return Bad("다른 손님 거스름돈부터 줘요");
                    return $"클릭: 거스름돈 주기\n{UIKit.Won(money.PaidWith)} 냄  ·  거스름돈 {UIKit.Won(money.ChangeDue)}";
                }
                case Bungeoppang b:
                    return "집기\n" + Describe(b);
                case Mold mold:
                    return MoldHint(mold, input.CurrentTool);
            }

            if (Raycast<StreetCat>() != null) return "길고양이: 식거나 탄 붕어빵을 끌어다 주세요";

            // 조준한 틀에서 지금 도구로 할 게 없으면 다음 할 일
            Mold aimed = Raycast<Mold>();
            return aimed != null ? NextStep(aimed, input.CurrentTool) : null;
        }

        // 집 꾸미기 물건이면 이름·값, 아니면 null
        private string DecorHint(ClickSpot spot)
        {
            HomeShop shop = ui.Shop;
            HomeDecor item = shop != null ? spot.GetComponent<HomeDecor>() : null;
            if (item == null) return null;
            int missing = shop.MissingFor(item);
            string price = UIKit.Won(shop.PriceOf(item));
            return missing == 0 ? $"클릭: {item.Label} {spot.ActionText}  {price}" : $"{item.Label}  {price}\n" + Bad($"{UIKit.Won(missing)} 모자라요");
        }

        private string MoldHint(Mold m, HandTool tool)
        {
            MoldSettings ms = m.Settings;
            if (m.IsPouring) return $"반죽 {Mathf.RoundToInt(m.BatterAmount * 100f)}%  ·  {BatterLabel(m.BatterAmount, ms)}";
            if (tool == HandTool.Batter && m.CanPour)
            {
                switch (m.State)
                {
                    case MoldState.Empty: return "꾹: 반죽 붓기";
                    case MoldState.Filled: return "꾹: 위 반죽 붓기 (붓고 나면 굽기 시작)";
                    default: return $"꾹: 반죽 더 붓기  ·  지금 {BatterLabel(m.BatterAmount, ms)}";
                }
            }
            if (tool.ToFilling() != FillingType.None && m.CanAddFilling) return $"클릭: {Name(tool)} 넣기";
            return m.CanFlip ? "클릭: 뒤집기  ·  끌기: 꺼내기" : null;
        }

        private static string NextStep(Mold m, HandTool tool)
        {
            switch (m.State)
            {
                case MoldState.Empty: return tool != HandTool.Batter ? "반죽 통을 먼저 눌러요" : null;
                case MoldState.BatterBottom: return tool.ToFilling() == FillingType.None ? "속 통(팥·슈크림…)을 눌러 속을 들어요" : null;
                case MoldState.Filled: return tool != HandTool.Batter ? "반죽 통을 눌러 위 반죽을 부어요" : null;
                default: return null;
            }
        }

        private T Raycast<T>() where T : Component
        {
            Camera cam = ui.Camera;
            if (cam == null) return null;
            Vector2 aim = ui.Look != null ? ui.Look.AimScreenPosition : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (!Physics.Raycast(cam.ScreenPointToRay(aim), out RaycastHit hit, MaxRayDistance)) return null;
            return hit.collider.GetComponentInParent<T>();
        }

        // ---- 글자 ----
        private string Describe(Bungeoppang b)
        {
            MoldSettings ms = ui.MoldSettings;
            string cook = "";
            if (ms != null)
            {
                // 가격은 더 나쁜 면 기준
                CookLevel front = ms.GetCookLevel(b.FrontDoneness), back = ms.GetCookLevel(b.BackDoneness);
                CookLevel worse = Worse(front, back);
                cook = "  ·  " + Colored(CookName(worse), worse == CookLevel.Perfect ? s.good : worse == CookLevel.Overcooked ? s.accent : s.bad);
            }
            string temp = b.IsCold ? Colored("식음", s.bad) : b.Temperature > 0.8f ? "갓 구움" : "따뜻함";
            string overflow = b.Overflowed ? "  ·  " + Colored("넘침", s.accent) : "";
            string golden = b.IsGolden ? Colored("황금 붕어빵", s.golden) + "  ·  " : "";
            return $"{golden}{Name(b.Filling)}{cook}  ·  {temp}{overflow}";
        }

        // 안 식고, 덜 익거나 탄 면이 없음
        private bool IsSellable(Bungeoppang b)
        {
            MoldSettings ms = ui.MoldSettings;
            if (b.IsCold || ms == null) return !b.IsCold;
            CookLevel worse = Worse(ms.GetCookLevel(b.FrontDoneness), ms.GetCookLevel(b.BackDoneness));
            return worse == CookLevel.Perfect || worse == CookLevel.Overcooked;
        }

        private string BatterLabel(float amount, MoldSettings ms)
        {
            if (amount >= ms.overflowThreshold) return Colored("넘침!", s.bad);
            if (amount > ms.goodBatterMax) return Colored("많음", s.accent);
            if (amount >= ms.goodBatterMin) return Colored("적당", s.good);
            return "조금 더";
        }

        private static CookLevel Worse(CookLevel a, CookLevel b)
        {
            int Rank(CookLevel l) => l == CookLevel.Perfect ? 0 : l == CookLevel.Overcooked ? 1 : l == CookLevel.Undercooked ? 2 : 3;
            return Rank(a) >= Rank(b) ? a : b;
        }

        private static string CookName(CookLevel l)
        {
            switch (l)
            {
                case CookLevel.Undercooked: return "덜 익음";
                case CookLevel.Perfect: return "딱 좋음";
                case CookLevel.Overcooked: return "조금 탐";
                default: return "탐";
            }
        }

        private static string Name(FillingType f) => GameUISettings.FillingName(f);

        private static string Name(HandTool t)
        {
            switch (t)
            {
                case HandTool.Batter: return "반죽";
                case HandTool.RedBean: return "팥";
                case HandTool.Custard: return "슈크림";
                case HandTool.SweetPotato: return "고구마";
                default: return "빈손";
            }
        }

        private string Bad(string msg) => Colored(msg, s.bad);
        private static string Colored(string msg, Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{msg}</color>";
    }
}
