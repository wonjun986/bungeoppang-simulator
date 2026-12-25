using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 손님 말풍선 자리 (WorldMarkersView가 매 프레임 부름). 얼굴을 가리지 않게 얼굴 옆에 둠.
    /// - 오른쪽이 기본. 화면 밖으로 나가거나 다른 손님 얼굴·말풍선, 고양이·조수 말풍선을 가리면 왼쪽
    /// - 손님이 많아야 세 명이라, 왼쪽·오른쪽을 고르는 모든 경우를 비교해서 가장 덜 가리는 것을 씀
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

        private readonly List<Item> choosing = new List<Item>();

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
                for (int k = 0; k < 2; k++) it.cost[k] = Cost(it, k, half.x, avoid);
            }
            Choose();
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

        // 이쪽에 두면 얼마나 나쁜지 (다른 말풍선과 겹치는 것은 Choose에서)
        private float Cost(Item it, int k, float halfWidth, IReadOnlyList<RectTransform> avoid)
        {
            Rect r = it.box[k];
            float cost = Mathf.Max(0f, r.xMax - halfWidth + ScreenEdge) + Mathf.Max(0f, -halfWidth + ScreenEdge - r.xMin);
            foreach (Item other in choosing)
            {
                if (other != it) cost += Overlap(r, other.faceBox) * 1.5f;
            }
            for (int i = 0; i < avoid.Count; i++)
            {
                if (avoid[i] != null && avoid[i].gameObject.activeInHierarchy) cost += Overlap(r, BoxOf(avoid[i]));
            }
            if (k == 0) cost += LeftPenalty;
            if (it.side != 0 && k != (it.side > 0 ? 1 : 0)) cost += StickToSide;
            return cost;
        }

        private void Choose()
        {
            int n = Mathf.Min(choosing.Count, 6), best = 0;
            float bestCost = float.MaxValue;
            for (int mask = 0; mask < 1 << n; mask++)
            {
                float cost = 0f;
                for (int i = 0; i < n; i++)
                {
                    int k = (mask >> i) & 1;
                    cost += choosing[i].cost[k];
                    for (int j = 0; j < i; j++) cost += Overlap(choosing[i].box[k], choosing[j].box[(mask >> j) & 1]);
                }
                if (cost >= bestCost) continue;
                bestCost = cost;
                best = mask;
            }
            for (int i = 0; i < n; i++) choosing[i].side = ((best >> i) & 1) == 1 ? 1 : -1;
        }

        private static void Apply(Item it)
        {
            if (it.side == 0) it.side = 1;
            it.slide = it.placed ? Mathf.MoveTowards(it.slide, it.side, 2f * Time.unscaledDeltaTime / SwapSeconds) : it.side;
            it.placed = true;
            float near = it.slide > 0f ? 0f : 1f; // 얼굴 쪽 모서리
            Vector2 size = it.root.sizeDelta * it.scale;
            float bottom = it.box[0].yMin;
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

        private static Rect BoxOf(RectTransform rt)
        {
            Vector2 size = rt.sizeDelta * rt.localScale.x;
            return new Rect(rt.anchoredPosition - Vector2.Scale(size, rt.pivot), size);
        }

        // 겹친 넓이를 길이로 바꾼 것 (화면 밖으로 나간 길이와 비교할 수 있게)
        private static float Overlap(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w <= 0f || h <= 0f ? 0f : w * h / Mathf.Min(a.height, b.height);
        }
    }
}
