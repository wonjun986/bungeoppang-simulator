using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 3D 위치에 붙는 표시 (GameUI가 만들고 매 프레임 Tick). 매 프레임 카메라 기준 화면 위치로 옮기고, 카메라 뒤면 숨김.
    /// - 손님 말풍선 (자리에 도착하면, 얼굴 옆. 자리는 BubbleLayout): 주문(팥·슈크림 칸, 받은 건 흐리게) + 인내심 막대. 떠날 때 "고마워요! +금액" / "너무 늦어요…"
    /// - 가판대 위 돈: 금액 (지폐로 냈으면 낸 돈)
    /// - 떠오르는 글자 (AddFloater): 뒤집기 콤보 등, 위로 떠오르며 사라짐
    /// 돈 금액·접시 금액·떠오르는 글자는 틀 타이머·말풍선과 겹치지 않게 LabelLayout으로 비켜 놓음
    /// </summary>
    internal class WorldMarkersView
    {
        /// <summary>주문 한 칸: 속 아이콘 + 이름. 받으면 흐려지고 체크 표시</summary>
        private class Chip
        {
            public Image back, icon, check;
            public Text name;
            public FillingType filling;
            public int index;
        }

        private class Bubble
        {
            public Customer customer;
            public readonly BubbleLayout.Item place = new BubbleLayout.Item();
            public RectTransform root;
            public GameObject orderPart;
            public readonly List<Chip> chips = new List<Chip>();
            public Image patience, heart;
            public Text leaveText;
            public bool leaveShown;
            public bool chipsDirty; // 진상 손님이 주문을 바꿈 → 칸을 다시 그림
        }

        private class MoneyLabel
        {
            public Money money;
            public RectTransform root;
        }

        private class Floater
        {
            public RectTransform root;
            public CanvasGroup group;
            public Vector3 world;
            public Vector2 offset; // 다른 표시를 피해 옮긴 만큼 (처음 보일 때 정함)
            public bool placed;
            public float age;
        }

        private const float FloaterSeconds = 1.3f;
        private const float FloaterRise = 90f;
        private const float MoneyHeight = 0.2f; // 손님 말풍선 아래를 가리지 않게
        // 화면 위쪽 HUD(날짜·시간·매출) 높이: 말풍선이 그 밑으로만 오게
        internal const float TopHudMargin = 162f;
        private const float CoinLabelHeight = 0.26f; // 거스름돈 접시 금액
        private const float ChipWidth = 78f;
        private const float ChipHeight = 70f;
        internal const float TagHeight = 36f; // 진상 손님·특이 주문 이름표 (말풍선 위로 튀어나옴)

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly RectTransform layer;
        private readonly List<Bubble> bubbles = new List<Bubble>();
        private readonly BubbleLayout bubbleLayout = new BubbleLayout();
        private readonly List<BubbleLayout.Item> places = new List<BubbleLayout.Item>();
        private readonly IReadOnlyList<RectTransform> avoid; // 손님 말풍선이 피할 다른 말풍선
        private readonly List<MoneyLabel> moneyLabels = new List<MoneyLabel>();
        private readonly List<Floater> floaters = new List<Floater>();

        public WorldMarkersView(GameUI ui, RectTransform canvas, IReadOnlyList<RectTransform> avoid)
        {
            this.ui = ui;
            this.avoid = avoid;
            s = ui.Settings;
            layer = UIKit.Rect("WorldMarkers", canvas).Stretch();
        }

        public void AddCustomer(Customer c)
        {
            if (c == null || c.Order == null) return;
            var b = new Bubble { customer = c };
            Image bg = UIKit.Panel(layer, "Bubble", s.card);
            b.root = bg.rectTransform;
            b.root.anchorMin = b.root.anchorMax = new Vector2(0.5f, 0.5f);

            // 말풍선 꼬리 (45도 돌린 사각형). 얼굴 쪽 옆에 붙음
            Image tail = UIKit.Panel(bg.transform, "Tail", s.card, roundedCorners: false);
            tail.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));
            tail.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            tail.transform.SetAsFirstSibling();
            b.place.root = b.root;
            b.place.tail = tail.rectTransform;

            int total = c.Order.TotalRequested;
            float width = Mathf.Max(150f, total * (ChipWidth + 8f) + 26f);
            b.root.sizeDelta = new Vector2(width, ChipHeight + 46f);

            b.orderPart = UIKit.Rect("Order", bg.transform).Stretch().gameObject;
            BuildChips(b);
            b.patience = UIKit.Bar(b.orderPart.transform, "Patience", s.barBack, s.good);
            ((RectTransform)b.patience.transform.parent).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(16f, 13f),
                new Vector2(width - 60f, 12f));
            b.heart = UIKit.Icon(b.orderPart.transform, "Heart", UIIcons.Get(UIIcon.Heart));
            b.heart.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 4f), new Vector2(30f, 30f));

            b.leaveText = UIKit.Label(bg.transform, "Leave", "", 30, s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold);
            b.leaveText.rectTransform.Stretch(6f);
            b.leaveText.gameObject.SetActive(false);

            // 단골·진상 손님·특이 주문: 말풍선 위에 이름표, 퇴짜·주문 바꾸기·주문대로 받음 때 떠오르는 글자
            if (c.Regular != null) b.place.tag = AddTag(bg.transform, "단골 " + c.Regular.name, s.regular);
            else if (c.IsPicky) b.place.tag = AddTag(bg.transform, "까다로운 손님", s.bad);
            else if (c.Request != SpecialRequest.None) b.place.tag = AddTag(bg.transform, RequestName(c.Request), s.accent);
            c.RequestMet += (cu, data, price) =>
                AddFloater(cu.transform.position + Vector3.up * 0.45f, $"{RequestPraise(cu.Request)}\n+{UIKit.Won(price)}", s.good, 30);
            c.Served += (cu, data, price) =>
            {
                if (data.golden) AddFloater(cu.transform.position + Vector3.up * 0.6f, $"우와, 황금 붕어빵!\n+{UIKit.Won(price)}", s.golden, 38);
            };
            c.OrderChanged += (cu, from, to) =>
            {
                b.chipsDirty = true;
                AddFloater(cu.transform.position + Vector3.up * 0.45f, $"{FillingName(to)}으로 바꿔 주세요!", s.bad, 30);
            };
            c.Rejected += (cu, bread) =>
            {
                if (cu.LastRejectReason == RejectReason.BadQuality)
                    AddFloater(cu.transform.position + Vector3.up * 0.45f, "이건 안 먹어요!", s.bad, 30);
            };
            bubbles.Add(b);
        }

        private static string FillingName(FillingType f) => GameUISettings.FillingName(f);
        private static string RequestName(SpecialRequest r) => r == SpecialRequest.Crispy ? "바삭하게 (조금 탄 것)" : "날개 붙은 걸로 (넘친 것)";
        private static string RequestPraise(SpecialRequest r) => r == SpecialRequest.Crispy ? "바삭해요!" : "날개다!";

        // 말풍선 위 이름표
        private RectTransform AddTag(Transform bubble, string text, Color color)
        {
            Image tag = UIKit.Panel(bubble, "Tag", color);
            tag.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(Mathf.Max(170f, text.Length * 19f + 24f), TagHeight - 4f));
            UIKit.Label(tag.transform, "Text", text, 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Stretch(2f);
            return tag.rectTransform;
        }

        // 주문 칸: 팥 먼저, 그다음 슈크림
        private void BuildChips(Bubble b)
        {
            foreach (Chip old in b.chips) Object.Destroy(old.back.gameObject);
            b.chips.Clear();
            Order order = b.customer.Order;
            int total = order.TotalRequested;
            int n = 0;
            foreach (FillingType f in Order.AllFillings)
            {
                for (int i = 0; i < order.Requested(f); i++, n++)
                {
                    var chip = new Chip { filling = f, index = i, back = UIKit.Panel(b.orderPart.transform, "Chip", s.FillingColor(f)) };
                    float x = (n - (total - 1) * 0.5f) * (ChipWidth + 8f);
                    chip.back.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -12f), new Vector2(ChipWidth, ChipHeight));
                    chip.icon = UIKit.Icon(chip.back.transform, "Icon", UIIcons.Get(UIIcons.Of(f)));
                    chip.icon.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(46f, 46f));
                    chip.name = UIKit.Label(chip.back.transform, "Text", FillingName(f), 20,
                        f != FillingType.Custard ? Color.white : s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold);
                    chip.name.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1f), new Vector2(ChipWidth, 24f));
                    chip.check = UIKit.Icon(chip.back.transform, "Check", UIIcons.Get(UIIcon.Check));
                    chip.check.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f));
                    chip.check.enabled = false;
                    b.chips.Add(chip);
                }
            }
        }

        public void AddMoney(Money m)
        {
            if (m == null) return;
            Image bg = UIKit.Panel(layer, "Money", s.panel);
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            if (m.NeedsChange)
            {
                // 지폐로 낸 돈: 낸 돈만 짧게. 거스름돈은 조준하면 안내에, 주는 동안은 아래쪽 칸에 나옴
                bg.color = new Color(s.accent.r * 0.55f, s.accent.g * 0.55f, s.accent.b * 0.55f, 0.92f);
                rt.sizeDelta = new Vector2(m.PaidWith >= 10000 ? 164f : 150f, 44f);
                UIKit.Label(bg.transform, "Text", $"{UIKit.Won(m.PaidWith)} 냄", 26, s.text, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Stretch(2f);
            }
            else
            {
                rt.sizeDelta = new Vector2(160f, 46f);
                UIKit.Icon(bg.transform, "Coin", UIIcons.Get(UIIcon.Coin)).rectTransform
                    .Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(5f, 0f), new Vector2(36f, 36f));
                UIKit.Label(bg.transform, "Text", UIKit.Won(m.Amount), 26, s.text, TextAnchor.MiddleCenter, FontStyle.Bold)
                    .rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(112f, 42f));
            }
            moneyLabels.Add(new MoneyLabel { money = m, root = rt });
        }

        /// <summary>3D 위치에서 위로 떠오르며 사라지는 글자 (콤보 등)</summary>
        public void AddFloater(Vector3 world, string text, Color color, int size = 34)
        {
            Text t = UIKit.Label(layer, "Floater", text, size, color, TextAnchor.MiddleCenter, FontStyle.Bold).WithShadow(3f);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(420f, 60f);
            rt.sizeDelta = new Vector2(Mathf.Min(420f, t.preferredWidth + 10f), t.preferredHeight); // 글자만큼만 (겹치는지 재는 크기)
            t.raycastTarget = false;
            floaters.Add(new Floater { root = rt, group = t.gameObject.AddComponent<CanvasGroup>(), world = world });
        }

        public void Tick(bool inDay)
        {
            if (layer.gameObject.activeSelf != inDay) layer.gameObject.SetActive(inDay);
            Camera cam = ui.Camera;

            places.Clear();
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                Bubble b = bubbles[i];
                if (b.customer == null)
                {
                    Object.Destroy(b.root.gameObject);
                    bubbles.RemoveAt(i);
                    continue;
                }
                if (b.customer.State == CustomerState.Arriving) // 아직 걸어오는 중: 주문 전
                {
                    if (b.root.gameObject.activeSelf) b.root.gameObject.SetActive(false);
                    continue;
                }
                UpdateBubble(b);
                b.place.face = b.customer.FacePosition;
                b.place.leaving = b.customer.State == CustomerState.Leaving;
                places.Add(b.place);
            }
            bubbleLayout.Place(layer, cam, places, avoid, TopHudMargin);
            LabelLayout labels = ui.Labels;
            foreach (BubbleLayout.Item place in places)
            {
                labels.Take(place.root, place.tag != null && !place.leaving ? TagHeight : 0f);
                if (place.visible) labels.Take(place.faceBox); // 얼굴도 안 가리게
            }
            foreach (RectTransform other in avoid) labels.Take(other);
            float top = layer.rect.height * 0.5f - TopHudMargin;

            // 거스름돈 주는 중: 접시의 돈 더미 위에 금액. 이걸 보고 고르니까 돈 금액보다 먼저 자리를 잡음
            ChangeMaker cm = ui.Input.ChangeMaker;
            bool changing = inDay && cm != null && cm.IsActive;
            if (coinLabels == null && cm != null) BuildCoinLabels(cm);
            if (coinLabels != null)
            {
                for (int i = 0; i < coinLabels.Count; i++)
                {
                    (ChangeCoin coin, RectTransform rt) = coinLabels[i];
                    if (rt.gameObject.activeSelf != changing)
                    {
                        rt.gameObject.SetActive(changing);
                        rt.SetAsLastSibling(); // 말풍선과 닿아도 금액은 보이게
                    }
                    if (changing && coin != null) Follow(cam, rt, coin.transform.position + Vector3.up * CoinLabelHeight);
                    labels.Place(rt, top, onlyUp: true); // 옆으로 가면 어느 더미인지 헷갈림
                }
            }

            for (int i = moneyLabels.Count - 1; i >= 0; i--)
            {
                MoneyLabel m = moneyLabels[i];
                if (m.money == null || m.money.IsCollecting)
                {
                    labels.Forget(m.root);
                    Object.Destroy(m.root.gameObject);
                    moneyLabels.RemoveAt(i);
                    continue;
                }
                // 거스름돈을 주는 동안 다른 지폐는 누를 수 없으니 표시도 잠깐 숨김
                if (changing && m.money.NeedsChange && !m.money.IsMakingChange)
                {
                    if (m.root.gameObject.activeSelf) m.root.gameObject.SetActive(false);
                }
                else Follow(cam, m.root, m.money.transform.position + Vector3.up * MoneyHeight);
                labels.Place(m.root, top);
                if (m.money.IsMakingChange) m.root.localScale *= 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 8f); // 지금 거스름돈 주는 돈
            }
        }

        /// <summary>떠오르는 글자. 다른 표시가 다 자리를 잡은 다음에 부름</summary>
        public void TickFloaters(bool inDay)
        {
            Camera cam = ui.Camera;
            for (int i = floaters.Count - 1; i >= 0; i--)
            {
                Floater f = floaters[i];
                f.age += Time.unscaledDeltaTime;
                if (f.age >= FloaterSeconds || !inDay)
                {
                    Object.Destroy(f.root.gameObject);
                    floaters.RemoveAt(i);
                    continue;
                }
                float k = f.age / FloaterSeconds;
                Follow(cam, f.root, f.world);
                Rect path = BubbleLayout.BoxOf(f.root); // 떠오르며 지나가는 자리까지
                path.height += FloaterRise * 0.7f;
                if (!f.placed && f.root.gameObject.activeSelf)
                {
                    f.placed = true;
                    f.offset = ui.Labels.FindPath(path, layer.rect.height * 0.5f - TopHudMargin);
                }
                path.position += f.offset;
                ui.Labels.Take(path);
                f.root.anchoredPosition += f.offset + new Vector2(0f, FloaterRise * k);
                f.group.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            }
        }

        private List<(ChangeCoin, RectTransform)> coinLabels;

        private void BuildCoinLabels(ChangeMaker cm)
        {
            coinLabels = new List<(ChangeCoin, RectTransform)>();
            var coins = new List<ChangeCoin>(Object.FindObjectsByType<ChangeCoin>(FindObjectsInactive.Exclude));
            coins.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            foreach (ChangeCoin coin in coins)
            {
                Image bg = UIKit.Panel(layer, "Coin", s.card);
                RectTransform rt = bg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(56f, 32f); // 더미 간격이 좁아서 작게, 쉼표 없이
                UIKit.Label(bg.transform, "Text", coin.Value.ToString(), 21, s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold)
                    .rectTransform.Stretch(2f);
                rt.gameObject.SetActive(false);
                coinLabels.Add((coin, rt));
            }
        }

        private void UpdateBubble(Bubble b)
        {
            Customer c = b.customer;
            if (c.State == CustomerState.Leaving)
            {
                if (b.leaveShown) return;
                b.leaveShown = true;
                b.root.SetAsFirstSibling(); // 걸어 나가면서 남은 손님 주문을 가리지 않게 뒤로
                b.orderPart.SetActive(false);
                b.leaveText.gameObject.SetActive(true);
                CustomerResult r = c.Result;
                bool happy = r != null && r.completed;
                string money = r != null && r.Total > 0 ? "\n<size=26>+" + UIKit.Won(r.Total) + "</size>" : "";
                bool dismissed = r != null && r.dismissed;
                string say = dismissed ? "또 올게요"
                    : c.IsPicky ? (happy ? "흠, 봐줄게요" : "다신 안 와요!")
                    : happy ? "고마워요!" : "너무 늦어요…";
                b.leaveText.text = say + money;
                b.leaveText.color = dismissed ? s.cardText : happy ? s.good : s.bad;
                b.root.sizeDelta = new Vector2(Mathf.Max(b.root.sizeDelta.x, 200f), r != null && r.Total > 0 ? 96f : 64f);
                return;
            }

            if (b.chipsDirty)
            {
                b.chipsDirty = false;
                BuildChips(b);
            }
            foreach (Chip chip in b.chips)
            {
                bool served = chip.index < c.Order.Served(chip.filling);
                chip.back.color = WithAlpha(chip.back.color, served ? 0.22f : 1f);
                chip.icon.color = WithAlpha(chip.icon.color, served ? 0.3f : 1f);
                chip.name.color = WithAlpha(chip.name.color, served ? 0.5f : 1f);
                chip.check.enabled = served;
            }

            float p = c.Patience;
            UIKit.SetFill(b.patience, p);
            Color bar = p > 0.5f ? Color.Lerp(s.accent, s.good, (p - 0.5f) * 2f) : Color.Lerp(s.bad, s.accent, p * 2f);
            if (p < 0.25f) bar = Color.Lerp(bar, Color.white, Mathf.PingPong(Time.time * 3f, 0.6f));
            b.patience.color = b.heart.color = bar;
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // 월드 위치 → 화면 위치. 카메라 뒤면 숨기고, 멀면 조금 작게
        private void Follow(Camera cam, RectTransform rt, Vector3 world) => Follow(layer, cam, rt, world);

        /// <summary>화면에서 표시 크기: 멀면 조금 작게</summary>
        internal static float ScaleAt(float distance) => Mathf.Clamp(5.5f / distance, 0.55f, 1.15f);

        internal static void Follow(RectTransform layer, Camera cam, RectTransform rt, Vector3 world, bool keepBelowHud = false)
        {
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(world);
            bool visible = sp.z > 0.1f;
            if (rt.gameObject.activeSelf != visible) rt.gameObject.SetActive(visible);
            if (!visible) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, sp, null, out Vector2 local);
            float scale = ScaleAt(sp.z);
            if (keepBelowHud)
            {
                float maxY = layer.rect.height * 0.5f - TopHudMargin - rt.sizeDelta.y * scale;
                local.y = Mathf.Min(local.y, maxY);
            }
            rt.anchoredPosition = local;
            rt.localScale = Vector3.one * scale;
        }
    }
}
