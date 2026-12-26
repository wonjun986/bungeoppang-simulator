using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 작은 표시(돈 금액, 거스름돈 접시 금액, 조준 안내, 떠오르는 글자)가 다른 표시를 안 가리게 자리를 옮김 (GameUI가 매 프레임 Begin).
    /// - 틀 타이머·말풍선·손님 얼굴은 자기 자리를 그대로 씀 (Take). 나머지는 차례로 빈자리를 찾음 (Place): 먼저 놓은 것이 우선
    /// - 제자리가 비었으면 그대로. 막혔으면 가장 조금 움직이는 빈자리로, 위쪽을 먼저. 빈자리가 없으면 가장 덜 가리는 곳
    /// 화면 크기의 층에 있고 앵커가 화면 가운데인 표시만 넣을 수 있음
    /// </summary>
    internal class LabelLayout
    {
        private const float Space = 6f;         // 표시 사이 틈
        private const float Reach = 260f;       // 이보다 멀리는 안 옮김 (무엇의 표시인지 모르게 되어서)
        private const float SideCost = 1.2f;    // 옆보다 위로 먼저
        private const float DownCost = 2f;
        private const float CoverCost = 6f;     // 가리는 것은 옮기는 것보다 훨씬 나쁨
        private const float StickToPlace = 14f; // 이만큼은 더 나아져야 다른 자리로 (왔다 갔다 하지 않게)
        private const float MoveSeconds = 0.2f;

        private readonly List<Rect> taken = new List<Rect>();
        private readonly List<Rect> near = new List<Rect>();
        private readonly List<float> xs = new List<float>(), ys = new List<float>();
        private readonly Dictionary<RectTransform, (Vector2 want, Vector2 now)> moves = new Dictionary<RectTransform, (Vector2, Vector2)>();

        public void Begin() => taken.Clear();

        /// <summary>이미 자리를 잡은 표시 (안 보이면 무시). above = 위로 튀어나온 이름표 높이</summary>
        public void Take(RectTransform rt, float above = 0f)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return;
            Rect box = BubbleLayout.BoxOf(rt);
            box.height += above * rt.localScale.y;
            taken.Add(box);
        }

        public void Take(Rect box) => taken.Add(box);

        /// <summary>제자리에 놓인 표시를 빈자리로 옮기고, 그 자리를 차지함. top = 이 위로는 안 올라감 (HUD). onlyUp = 옆으로는 안 옮김</summary>
        public void Place(RectTransform rt, float top, bool onlyUp = false)
        {
            if (!rt.gameObject.activeInHierarchy)
            {
                moves.Remove(rt); // 다시 보일 때는 옮겨 가지 않고 바로 빈자리에
                return;
            }
            Rect box = BubbleLayout.BoxOf(rt);
            moves.TryGetValue(rt, out (Vector2 want, Vector2 now) last);
            Vector2 want = Find(box, top, last.want, Reach, onlyUp);
            Move(rt, want);
            box.position += want;
            taken.Add(box);
        }

        /// <summary>조준 안내: 겹치면 막는 것들 아래로만 내려감. 너무 멀어지면 그대로</summary>
        public void PlaceBelow(RectTransform rt)
        {
            Rect box = BubbleLayout.BoxOf(rt), low = box;
            for (int again = 0; again < taken.Count; again++) // 내려간 자리에서 다른 것과 겹칠 수 있음
            {
                bool moved = false;
                foreach (Rect t in taken)
                {
                    if (BubbleLayout.Overlap(low, t) <= 0f) continue;
                    low.y = t.yMin - Space - low.height;
                    moved = true;
                }
                if (!moved) break;
            }
            float down = low.y - box.y;
            Move(rt, down < -Reach ? Vector2.zero : new Vector2(0f, down));
        }

        /// <summary>없어지거나 숨은 표시</summary>
        public void Forget(RectTransform rt) => moves.Remove(rt);

        /// <summary>떠오르는 글자가 지나갈 자리: 위든 아래든 가까운 빈자리로</summary>
        public Vector2 FindPath(Rect box, float top) => Find(box, top, Vector2.zero, Reach, downCost: 1f);

        // box를 얼마나 옮기면 되는지 (0 = 그대로 두면 됨). prefer = 지금 옮겨 둔 만큼
        private Vector2 Find(Rect box, float top, Vector2 prefer, float reach, bool onlyUp = false, float downCost = DownCost)
        {
            near.Clear();
            foreach (Rect t in taken)
            {
                if (t.xMin < box.xMax + reach && t.xMax > box.xMin - reach && t.yMin < box.yMax + reach && t.yMax > box.yMin - reach) near.Add(t);
            }
            float down = Mathf.Min(0f, top - box.yMax); // HUD에 걸리면 이만큼은 내려야 함
            if (down == 0f && Covered(box, Vector2.zero) <= 0f) return Vector2.zero;

            // 후보: 제자리와 막는 것들의 바로 위·아래·왼쪽·오른쪽 (가로와 세로를 섞어서)
            xs.Clear();
            ys.Clear();
            xs.Add(0f);
            ys.Add(down);
            foreach (Rect t in near)
            {
                if (!onlyUp)
                {
                    xs.Add(t.xMin - Space - box.xMax);
                    xs.Add(t.xMax + Space - box.xMin);
                }
                ys.Add(t.yMax + Space - box.yMin);
                ys.Add(t.yMin - Space - box.yMax);
            }
            Vector2 best = new Vector2(0f, down);
            float bestCost = float.MaxValue;
            foreach (float x in xs)
            foreach (float y in ys)
            {
                if (Mathf.Abs(x) > reach || Mathf.Abs(y) > reach || box.yMax + y > top + 0.5f) continue;
                var move = new Vector2(x, y);
                float cost = Mathf.Abs(x) * SideCost + (y > 0f ? y : -y * downCost);
                if ((move - prefer).sqrMagnitude > 900f) cost += StickToPlace;
                if (cost >= bestCost) continue;
                cost += Covered(box, move) * CoverCost;
                if (cost >= bestCost) continue;
                bestCost = cost;
                best = move;
            }
            return best;
        }

        // 부드럽게 옮겨 감. 처음 보이는 표시는 바로
        private void Move(RectTransform rt, Vector2 want)
        {
            Vector2 now = moves.TryGetValue(rt, out (Vector2 want, Vector2 now) last)
                ? Vector2.Lerp(last.now, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f / MoveSeconds))
                : want;
            moves[rt] = (want, now);
            rt.anchoredPosition += now;
        }

        // 옮긴 자리에서 다른 표시를 가리는 만큼
        private float Covered(Rect box, Vector2 move)
        {
            box.position += move;
            float sum = 0f;
            foreach (Rect t in near) sum += BubbleLayout.Overlap(box, t);
            return sum;
        }
    }
}
