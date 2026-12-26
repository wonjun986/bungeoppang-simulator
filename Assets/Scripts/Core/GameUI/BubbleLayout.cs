using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 손님 말풍선 자리 (WorldMarkersView가 매 프레임 부름). 얼굴을 가리지 않게 얼굴 옆에 둠.
    /// - 오른쪽이 기본. 화면 밖으로 나가거나 다른 손님 얼굴·말풍선, 고양이·조수 말풍선을 가리면 왼쪽
    /// - 그래도 말풍선끼리 겹치면(옆에서 봐서 손님이 한 줄로 보일 때) 위아래로 떼어 놓음. 위로 먼저, HUD에 막히면 나머지는 아래로.
    ///   고양이·조수 말풍선과 겹치면 그 위로, HUD에 막혀 못 올라가면 그 말풍선이 아래나 옆으로
    /// - 손님이 많아야 세 명이라, 왼쪽·오른쪽과 위아래 순서를 고르는 모든 경우를 비교해서 가장 덜 가리는 것을 씀
    /// - 떠나는 손님은 지금 쪽을 그대로 (다른 말풍선이 따라 움직이지 않게)
    /// - 위쪽 HUD와 겹치면 그 아래로 내림 (고개를 숙여 얼굴이 화면 위로 나가도 주문은 보임)
    /// - 화면 옆으로 잘리면 얼굴을 안 가리는 만큼 안쪽으로 당김 (얼굴보다 아래에 있을 때는 많이)
    /// </summary>
    internal class BubbleLayout
    {
        public class Item
        {
            public RectTransform root, tail;
            public RectTransform tag;   // 말풍선 위 이름표 (없으면 null)
            public Vector3 face;        // 얼굴 가운데 (월드)
            public bool leaving;

            internal int side;          // 1 오른쪽, -1 왼쪽, 0 아직 안 정함
            internal float wantLift;    // 다른 말풍선을 피해 위(+)·아래(-)로 옮길 만큼
            internal float lift;        // 지금 옮겨진 만큼 (부드럽게 따라감)
            internal float slide;       // 지금 보이는 자리 (-1 왼쪽 ~ 1 오른쪽, 쪽을 바꿀 때 옮겨 감)
            internal bool visible, placed;
            internal float scale;
            internal Vector2 at;        // 얼굴 가운데 (화면)
            internal Rect faceBox;
            internal readonly Rect[] box = new Rect[2];     // 왼쪽에 둘 때, 오른쪽에 둘 때 (이름표까지)
            internal readonly float[] cost = new float[2];
        }

        private const float FaceHalfWidth = 0.3f, FaceHalfHeight = 0.34f; // 모자·귀마개까지 (미터)
        private const float Gap = 18f;          // 얼굴과 말풍선 사이 (꼬리 자리)
        private const float ScreenEdge = 12f;
        private const float LeftPenalty = 30f;  // 오른쪽이 이만큼 더 나쁘기 전에는 오른쪽
        private const float StickToSide = 20f;  // 이만큼은 더 나아져야 반대쪽으로 옮김 (경계에서 왔다 갔다 하지 않게)
        private const float ChinHeight = 0.21f; // 얼굴 가운데에서 턱까지 (미터)
        private const float SwapSeconds = 0.16f;
        private const float Space = 8f;         // 말풍선끼리 띄우는 간격
        private const float SpaceOverBlocked = 22f; // 고양이·조수 말풍선 위로 띄우는 간격 (조수 이름표가 위로 나와 있음)
        private const float StickToStack = 14f; // 위아래로 떼어 놓은 뒤에는 옆으로 이만큼 더 멀어져야 제자리로
        private const float UpCost = 0.4f, DownCost = 0.8f; // 1만큼 옮기는 값. 아래에는 틀과 돈이 있어서 위가 나음
        private const float StickToLift = 0.15f;
        private const float DownWayCost = 1.5f; // 고양이·조수 말풍선은 아래로 비키면 고양이·조수를 가려서 옆이 나음
        private const int MaxItems = 4;

        private readonly List<Item> choosing = new List<Item>();
        private readonly List<Rect> blocked = new List<Rect>(); // 다른 말풍선 (고양이, 조수)
        private readonly Dictionary<RectTransform, (int way, Vector2 move)> ways = new Dictionary<RectTransform, (int, Vector2)>(); // 그것이 비킨 쪽과 만큼
        private readonly Rect[] picked = new Rect[MaxItems];
        private readonly float[] bottoms = new float[MaxItems], lifts = new float[MaxItems];
        private static readonly List<int[]>[] Orders = MakeOrders();

        /// <param name="topMargin">화면 위쪽 HUD 높이</param>
        public void Place(RectTransform layer, Camera cam, List<Item> items, IReadOnlyList<RectTransform> avoid, float topMargin)
        {
            if (cam == null) return;
            Vector2 half = layer.rect.size * 0.5f;
            choosing.Clear();
            foreach (Item it in items)
            {
                Measure(layer, cam, it, half.x, half.y - topMargin);
                if (it.visible && !it.leaving) choosing.Add(it);
            }
            foreach (Item it in choosing)
            {
                for (int k = 0; k < 2; k++) it.cost[k] = SideCost(it, k, half.x);
            }
            blocked.Clear();
            for (int i = 0; i < avoid.Count; i++)
            {
                if (avoid[i] != null && avoid[i].gameObject.activeInHierarchy) blocked.Add(BoxOf(avoid[i]));
            }
            Choose(half.y - topMargin);
            for (int i = 0; i < avoid.Count; i++) MakeWay(avoid[i], half.x);
            foreach (Item it in items)
            {
                if (it.visible) Apply(it);
            }
        }

        private static void Measure(RectTransform layer, Camera cam, Item it, float halfWidth, float top)
        {
            Vector3 sp = cam.WorldToScreenPoint(it.face);
            it.visible = sp.z > 0.1f;
            if (it.root.gameObject.activeSelf != it.visible) it.root.gameObject.SetActive(it.visible);
            if (!it.visible)
            {
                it.placed = false; // 다시 보일 때는 옮겨 가지 않고 바로 제자리에
                return;
            }

            it.at = ToLayer(layer, sp);
            it.scale = WorldMarkersView.ScaleAt(sp.z);
            float w = Mathf.Abs(ToLayer(layer, cam.WorldToScreenPoint(it.face + cam.transform.right * FaceHalfWidth)).x - it.at.x), h = w * FaceHalfHeight / FaceHalfWidth;
            it.faceBox = new Rect(it.at.x - w, it.at.y - h, w * 2f, h * 2f);

            Vector2 size = it.root.sizeDelta * it.scale, all = size;
            if (it.tag != null) all = new Vector2(Mathf.Max(size.x, it.tag.sizeDelta.x * it.scale), size.y + WorldMarkersView.TagHeight * it.scale);
            float bottom = Mathf.Min(it.at.y - size.y * 0.5f, top - all.y), gap = Gap * it.scale;
            // 화면 옆으로 잘릴 때 안쪽으로 당길 수 있는 만큼: 얼굴 옆이면 꼬리 자리까지만, 턱보다 아래면 얼굴 바로 밑까지
            float under = Mathf.InverseLerp(-20f, 20f, it.at.y - w * ChinHeight / FaceHalfWidth - (bottom + all.y));
            float pull = Mathf.Lerp(gap, all.x * 0.5f + w + gap, under), edge = halfWidth - ScreenEdge;
            float left = it.faceBox.xMin - gap - all.x, right = it.faceBox.xMax + gap;
            it.box[0] = new Rect(left + Mathf.Clamp(-edge - left, 0f, pull), bottom, all.x, all.y);
            it.box[1] = new Rect(right - Mathf.Clamp(right + all.x - edge, 0f, pull), bottom, all.x, all.y);
        }

        // 이쪽에 두면 얼마나 나쁜지 (가리는 것은 CoverCost에서)
        private static float SideCost(Item it, int k, float halfWidth)
        {
            Rect r = it.box[k];
            float cost = Mathf.Max(0f, r.xMax - halfWidth + ScreenEdge) + Mathf.Max(0f, -halfWidth + ScreenEdge - r.xMin);
            if (k == 0) cost += LeftPenalty;
            if (it.side != 0 && k != (it.side > 0 ? 1 : 0)) cost += StickToSide;
            return cost;
        }

        // 여기 두면 다른 손님 얼굴과 고양이·조수 말풍선을 얼마나 가리는지
        private float CoverCost(Item it, Rect r)
        {
            float cost = 0f;
            foreach (Item other in choosing)
            {
                if (other != it) cost += Overlap(r, other.faceBox) * 1.5f;
            }
            foreach (Rect b in blocked) cost += Overlap(r, b);
            return cost;
        }

        private void Choose(float top)
        {
            int n = Mathf.Min(choosing.Count, MaxItems), best = 0;
            float bestCost = float.MaxValue;
            for (int mask = 0; mask < 1 << n; mask++)
            {
                float sides = 0f;
                for (int i = 0; i < n; i++)
                {
                    int k = (mask >> i) & 1;
                    picked[i] = choosing[i].box[k];
                    sides += choosing[i].cost[k];
                }
                bool crowded = Crowded(n);
                foreach (int[] order in Orders[n])
                {
                    float cost = sides + Stack(order, n, top);
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        best = mask;
                        for (int i = 0; i < n; i++) lifts[i] = bottoms[i] - picked[i].yMin;
                    }
                    if (!crowded) break; // 겹칠 것이 없으면 순서는 상관없음
                }
            }
            for (int i = 0; i < n; i++)
            {
                choosing[i].side = ((best >> i) & 1) == 1 ? 1 : -1;
                choosing[i].wantLift = lifts[i];
            }
        }

        /// <summary>order(아래 → 위) 순서로 안 겹치게 위아래로 떼어 놓음 (bottoms). 돌려주는 값은 그렇게 두는 게 얼마나 나쁜지</summary>
        private float Stack(int[] order, int n, float top)
        {
            for (int i = 0; i < n; i++) bottoms[i] = AboveBlocked(i);
            // 아래 것부터 차례로, 겹치는 것은 그 위로
            for (int a = 1; a < n; a++)
            for (int b = 0; b < a; b++)
            {
                if (Near(order[a], order[b])) bottoms[order[a]] = Mathf.Max(bottoms[order[a]], bottoms[order[b]] + picked[order[b]].height + Space);
            }
            // HUD에 막힌 만큼은 위의 것부터 아래로
            for (int a = n - 1; a >= 0; a--)
            {
                int low = order[a];
                bottoms[low] = Mathf.Min(bottoms[low], top - picked[low].height);
                for (int b = a + 1; b < n; b++)
                {
                    if (Near(low, order[b])) bottoms[low] = Mathf.Min(bottoms[low], bottoms[order[b]] - picked[low].height - Space);
                }
            }

            float cost = 0f;
            for (int i = 0; i < n; i++)
            {
                float move = bottoms[i] - picked[i].yMin;
                cost += move > 0f ? move * UpCost : -move * DownCost;
                cost += Mathf.Abs(move - choosing[i].wantLift) * StickToLift;
                Rect r = picked[i];
                r.y = bottoms[i];
                cost += CoverCost(choosing[i], r);
            }
            return cost;
        }

        // 고양이·조수 말풍선과 겹치면 그 위로 (움직일 수 있는 것은 손님 말풍선뿐이라서)
        private float AboveBlocked(int i)
        {
            Rect r = picked[i];
            float bottom = r.yMin, space = Space + (choosing[i].wantLift != 0f ? StickToStack : 0f);
            foreach (Rect b in blocked)
            {
                bool near = r.xMin < b.xMax + space && b.xMin < r.xMax + space;
                if (near && bottom < b.yMax + SpaceOverBlocked && b.yMin < bottom + r.height) bottom = b.yMax + SpaceOverBlocked;
            }
            return bottom;
        }

        // 손님 말풍선이 HUD에 막혀 못 올라가서 겹치면 고양이·조수 말풍선이 비킴: 아래·왼쪽·오른쪽 중 가장 조금 움직이는 쪽
        // (자리는 이 말풍선들의 View가 매 프레임 먼저 정해 두므로 거기서 옮기기만 함)
        private void MakeWay(RectTransform other, float halfWidth)
        {
            if (other == null) return;
            if (!other.gameObject.activeInHierarchy)
            {
                ways.Remove(other);
                return;
            }
            bool seen = ways.TryGetValue(other, out (int way, Vector2 move) last);
            Rect box = BoxOf(other);
            int way = 0;
            Vector2 want = Vector2.zero;
            if (!IsClear(box))
            {
                float bestCost = float.MaxValue;
                for (int k = 1; k <= 3; k++) // 1 아래, 2 왼쪽, 3 오른쪽
                {
                    Rect r = PushOut(box, k);
                    if (!IsClear(r)) continue;
                    Vector2 move = r.position - box.position;
                    float cost = move.magnitude * (k == 1 ? DownWayCost : 1f) + (k == last.way ? 0f : StickToSide);
                    cost += Mathf.Max(0f, r.xMax - halfWidth + ScreenEdge) + Mathf.Max(0f, -halfWidth + ScreenEdge - r.xMin);
                    foreach (Item it in choosing) cost += Overlap(r, it.faceBox) * 1.5f;
                    if (cost >= bestCost) continue;
                    bestCost = cost;
                    way = k;
                    want = move;
                }
            }
            Vector2 now = seen ? Vector2.Lerp(last.move, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f / SwapSeconds)) : want;
            ways[other] = (way, now);
            other.anchoredPosition += now;
        }

        private static Rect BoxNow(Item it)
        {
            Rect r = it.box[it.side > 0 ? 1 : 0];
            r.y += it.wantLift;
            return r;
        }

        // 손님 말풍선과 안 겹치는지
        private bool IsClear(Rect r)
        {
            foreach (Item it in choosing)
            {
                if (Overlap(r, BoxNow(it)) > 0f) return false;
            }
            return true;
        }

        // way 쪽으로 손님 말풍선 밖까지
        private Rect PushOut(Rect r, int way)
        {
            for (int again = 0; again < choosing.Count; again++) // 옮긴 자리에서 다른 손님 것과 겹칠 수 있음
            foreach (Item it in choosing)
            {
                Rect o = BoxNow(it);
                if (Overlap(r, o) <= 0f) continue;
                if (way == 1) r.y = o.yMin - Space - r.height;
                else r.x = way == 2 ? o.xMin - Space - r.width : o.xMax + Space;
            }
            return r;
        }

        private bool Crowded(int n)
        {
            for (int i = 0; i < n; i++)
            for (int j = 0; j < i; j++)
            {
                if (Near(i, j)) return true;
            }
            return false;
        }

        // 옆으로 겹치거나 거의 붙음 → 위아래로 떨어져 있어야 함
        private bool Near(int i, int j)
        {
            float space = Space + (choosing[i].wantLift != 0f || choosing[j].wantLift != 0f ? StickToStack : 0f);
            return picked[i].xMin < picked[j].xMax + space && picked[j].xMin < picked[i].xMax + space;
        }

        // 0 ~ MaxItems개를 늘어놓는 모든 순서
        private static List<int[]>[] MakeOrders()
        {
            var all = new List<int[]>[MaxItems + 1];
            all[0] = new List<int[]> { new int[0] };
            for (int n = 1; n <= MaxItems; n++)
            {
                all[n] = new List<int[]>();
                foreach (int[] shorter in all[n - 1])
                for (int at = 0; at < n; at++)
                {
                    var order = new List<int>(shorter);
                    order.Insert(at, n - 1);
                    all[n].Add(order.ToArray());
                }
            }
            return all;
        }

        private static void Apply(Item it)
        {
            if (it.side == 0) it.side = 1;
            it.slide = it.placed ? Mathf.MoveTowards(it.slide, it.side, 2f * Time.unscaledDeltaTime / SwapSeconds) : it.side;
            it.lift = it.placed ? Mathf.Lerp(it.lift, it.wantLift, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f / SwapSeconds)) : it.wantLift;
            it.placed = true;
            float near = it.slide > 0f ? 0f : 1f; // 얼굴 쪽 모서리
            Vector2 size = it.root.sizeDelta * it.scale;
            float bottom = it.box[0].yMin + it.lift;
            it.root.pivot = Vector2.zero;
            it.root.anchoredPosition = new Vector2(Mathf.Lerp(it.box[0].xMax - size.x, it.box[1].xMin, Mathf.SmoothStep(0f, 1f, (it.slide + 1f) * 0.5f)), bottom);
            it.root.localScale = Vector3.one * it.scale;
            it.tail.anchorMin = it.tail.anchorMax = new Vector2(near, Mathf.Clamp((it.at.y - bottom) / size.y, 0.25f, 0.75f)); // 꼬리는 얼굴 높이에
            it.tail.anchoredPosition = Vector2.zero;
            if (it.tag == null) return;
            it.tag.anchorMin = it.tag.anchorMax = new Vector2(near, 1f); // 이름표가 말풍선보다 넓어도 얼굴 반대쪽으로 뻗게
            it.tag.pivot = new Vector2(near, 0f);
        }

        private static Vector2 ToLayer(RectTransform layer, Vector3 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 local);
            return local;
        }

        internal static Rect BoxOf(RectTransform rt)
        {
            Vector2 size = rt.sizeDelta * rt.localScale.x;
            return new Rect(rt.anchoredPosition - Vector2.Scale(size, rt.pivot), size);
        }

        // 겹친 넓이를 길이로 바꾼 것 (화면 밖으로 나간 길이와 비교할 수 있게)
        internal static float Overlap(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w <= 0f || h <= 0f ? 0f : w * h / Mathf.Min(a.height, b.height);
        }
    }
}
