using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 가판대 위에 놓인 붕어빵 쌓기. 이미 붕어빵이 있는 자리에 놓으면 그 위에 올라감.
    /// 쌓인 것 중 아래 것을 빼면 위에 있던 것들이 내려앉음 (Settle).
    /// 보온통 안 붕어빵과 들고 있는 붕어빵은 계산에서 빠짐.
    /// </summary>
    public static class CounterStack
    {
        // 가장자리끼리 이만큼은 겹쳐도 쌓지 않음 (살짝 닿은 정도)
        private const float EdgeMargin = 0.06f;

        private static readonly List<Bungeoppang> buffer = new List<Bungeoppang>();

        /// <summary>
        /// b를 point(가로 위치)에 놓을 때의 높이(월드 Y). 겹치는 붕어빵이 없으면 floorY.
        /// belowY: 이 높이보다 아래에 있는 붕어빵만 받침으로 봄 (내려앉힐 때 위쪽 것을 무시하려고)
        /// </summary>
        public static float RestY(Bungeoppang b, Vector3 point, float floorY, Bungeoppang exclude = null,
            float belowY = float.PositiveInfinity)
        {
            Bounds self = BoundsOf(b);
            float bottomOffset = b.transform.position.y - self.min.y;
            self.center += new Vector3(point.x - b.transform.position.x, 0f, point.z - b.transform.position.z);

            float y = floorY;
            foreach (Bungeoppang other in LooseOnCounter(b, exclude))
            {
                if (other.transform.position.y >= belowY) continue;
                Bounds ob = BoundsOf(other);
                if (!OverlapXZ(self, ob)) continue;
                y = Mathf.Max(y, ob.max.y + bottomOffset);
            }
            return y;
        }

        /// <summary>
        /// removed를 집어 든 뒤 호출: 그 위에 쌓여 있던 붕어빵들을 아래부터 차례로 내려앉힘
        /// </summary>
        public static void Settle(Bungeoppang removed, Bounds removedBounds, float floorY)
        {
            var above = new List<Bungeoppang>();
            foreach (Bungeoppang other in LooseOnCounter(removed, null))
            {
                Bounds ob = BoundsOf(other);
                if (ob.center.y > removedBounds.center.y && OverlapXZ(removedBounds, ob)) above.Add(other);
            }
            above.Sort((a, c) => a.transform.position.y.CompareTo(c.transform.position.y));

            // 아래 것부터 내려앉혀야 그 위의 것이 새 높이를 기준으로 내려앉음
            foreach (Bungeoppang b in above)
            {
                Vector3 p = b.transform.position;
                p.y = RestY(b, p, floorY, removed, p.y - 0.001f);
                b.transform.position = p;
            }
        }

        public static Bounds BoundsOf(Bungeoppang b)
        {
            Renderer[] renderers = b.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(b.transform.position, Vector3.zero);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static bool OverlapXZ(Bounds a, Bounds b)
        {
            return a.min.x + EdgeMargin < b.max.x && b.min.x + EdgeMargin < a.max.x &&
                   a.min.z + EdgeMargin < b.max.z && b.min.z + EdgeMargin < a.max.z;
        }

        // 가판대 위에 놓인 붕어빵 (보온통 안·자기 자신·제외 대상 빼고)
        private static List<Bungeoppang> LooseOnCounter(Bungeoppang self, Bungeoppang exclude)
        {
            buffer.Clear();
            foreach (Bungeoppang other in Object.FindObjectsByType<Bungeoppang>(FindObjectsSortMode.None))
            {
                if (other == self || other == exclude || other.Warmer != null) continue;
                buffer.Add(other);
            }
            return buffer;
        }
    }
}
