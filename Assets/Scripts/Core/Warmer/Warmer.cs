using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 보온통. 칸 수만큼 붕어빵을 넣을 수 있고, 안에서는 천천히 식음 (CoolingSettings).
    /// 칸 위치는 slotOrigin 기준 격자로 자동 배치, 한 층(slotsPerLayer)이 차면 위로 쌓음. 드롭 판정용 Collider 필요.
    /// </summary>
    public class Warmer : MonoBehaviour, IBungeoppangReceiver
    {
        [SerializeField] private CoolingSettings cooling;
        [Tooltip("첫 칸 위치 (비워두면 보온통 위치)")]
        [SerializeField] private Transform slotOrigin;
        [SerializeField] private int columns = 2;
        [Tooltip("칸 간격 (x = 가로, y = 세로/깊이)")]
        [SerializeField] private Vector2 slotSpacing = new Vector2(0.5f, 0.8f);
        [Tooltip("한 층에 놓는 개수. 칸이 늘어나면 통 밖으로 안 나가게 위로 쌓음")]
        [SerializeField] private int slotsPerLayer = 4;
        [SerializeField] private float layerHeight = 0.17f;

        private readonly List<Bungeoppang> items = new List<Bungeoppang>();

        public int Capacity { get; private set; }
        public int Count => items.Count;
        public bool IsFull => items.Count >= Capacity;
        public IReadOnlyList<Bungeoppang> Items => items;

        /// <summary>넣거나 뺐을 때</summary>
        public event Action<Warmer> ContentsChanged;
        /// <summary>꽉 차서 못 넣었을 때 (UI·FX 피드백용)</summary>
        public event Action<Warmer, Bungeoppang> Rejected;
        public event Action<Warmer> CapacityChanged;

        private void Awake()
        {
            if (cooling == null)
            {
                Debug.LogError($"[Warmer] {name}: CoolingSettings가 연결되지 않았습니다.", this);
                return;
            }
            Capacity = Mathf.Max(0, cooling.warmerStartCapacity);
        }

        public bool TryReceive(Bungeoppang b)
        {
            if (b == null || items.Contains(b)) return false;
            if (IsFull)
            {
                Rejected?.Invoke(this, b);
                return false;
            }

            items.Add(b);
            b.SetWarmer(this);
            LayoutSlots();
            ContentsChanged?.Invoke(this);
            return true;
        }

        /// <summary>붕어빵을 꺼냄 (드래그로 집을 때). 들어 있지 않으면 false</summary>
        public bool Remove(Bungeoppang b)
        {
            if (!items.Remove(b)) return false;

            b.SetWarmer(null);
            LayoutSlots();
            ContentsChanged?.Invoke(this);
            return true;
        }

        /// <summary>들어 있는 붕어빵을 전부 없앰 (하루 끝 정리)</summary>
        public void ClearAll()
        {
            if (items.Count == 0) return;
            foreach (Bungeoppang b in items)
            {
                if (b != null) Destroy(b.gameObject);
            }
            items.Clear();
            ContentsChanged?.Invoke(this);
        }

        /// <summary>칸 수 늘리기 (업그레이드용)</summary>
        public void AddCapacity(int amount)
        {
            if (amount <= 0) return;
            Capacity += amount;
            CapacityChanged?.Invoke(this);
        }

        private void LayoutSlots()
        {
            Transform origin = slotOrigin != null ? slotOrigin : transform;
            int cols = Mathf.Max(1, columns), perLayer = Mathf.Max(1, slotsPerLayer);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null) continue;
                int k = i % perLayer;
                var local = new Vector3((k % cols) * slotSpacing.x, (i / perLayer) * layerHeight, (k / cols) * slotSpacing.y);
                items[i].transform.position = origin.TransformPoint(local);
            }
        }
    }
}
