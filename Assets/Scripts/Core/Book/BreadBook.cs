using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 붕어빵 도감: 틀에서 꺼낸 붕어빵(자동 기계가 꺼낸 것도)을 종류별로 세고, 처음 만든 종류를 알려줌.
    /// 하나를 꺼내면 속 하나 + 굽기 하나 + (넘쳤으면 날개) + (황금이면 황금)이 채워짐. 처음부터 다시 하면 비워짐.
    /// 벽에 거는 판은 BreadBoard·BreadBoardView, 화면은 UI(BreadBookView). 칸과 글은 BreadBookSettings
    /// </summary>
    public class BreadBook : MonoBehaviour, ISaved
    {
        [SerializeField] private BreadBookSettings settings;
        [SerializeField] private MoldSettings moldSettings;

        private readonly Dictionary<BreadKind, int> made = new Dictionary<BreadKind, int>();
        private readonly List<Mold> molds = new List<Mold>();

        public BreadBookSettings Settings => settings;
        public bool Enabled => isActiveAndEnabled && settings.bookEnabled;
        public IReadOnlyList<BreadEntry> Entries => settings.entries;
        /// <summary>채워진 칸 수</summary>
        public int Found
        {
            get
            {
                int n = 0;
                foreach (BreadEntry e in settings.entries)
                {
                    if (Has(e.kind)) n++;
                }
                return n;
            }
        }
        public int Total => settings.entries.Length;

        /// <summary>처음 만든 종류가 있음 (붕어빵 하나에서 여러 칸이 한꺼번에 채워질 수 있음)</summary>
        public event Action<IReadOnlyList<BreadEntry>> Added;

        /// <summary>지금까지 만든 개수</summary>
        public int CountOf(BreadKind kind) => made.TryGetValue(kind, out int n) ? n : 0;
        public bool Has(BreadKind kind) => CountOf(kind) > 0;

        private void Awake()
        {
            if (settings == null || moldSettings == null)
            {
                Debug.LogError($"[BreadBook] {name}: 설정이 연결 안 됐습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (settings == null || moldSettings == null) return;
            molds.AddRange(FindObjectsByType<Mold>(FindObjectsInactive.Exclude));
            foreach (Mold m in molds) m.TakenOut += OnTakenOut;
        }

        private void OnDisable()
        {
            foreach (Mold m in molds)
            {
                if (m != null) m.TakenOut -= OnTakenOut;
            }
            molds.Clear();
        }

        private void OnTakenOut(Mold m, BungeoppangData data, Bungeoppang bread)
        {
            if (!Enabled) return;
            List<BreadEntry> added = null;
            foreach (BreadEntry e in settings.entries)
            {
                if (!Matches(e.kind, data)) continue;
                int before = CountOf(e.kind);
                made[e.kind] = before + 1;
                if (before == 0) (added ??= new List<BreadEntry>()).Add(e);
            }
            if (added != null) Added?.Invoke(added);
        }

        void ISaved.Save(SaveData d)
        {
            foreach (KeyValuePair<BreadKind, int> m in made) d.breads.Add(new SaveData.Count { name = m.Key.ToString(), count = m.Value });
        }

        void ISaved.Load(SaveData d)
        {
            made.Clear();
            foreach (SaveData.Count c in d.breads)
            {
                if (c.count > 0 && Enum.TryParse(c.name, out BreadKind kind)) made[kind] = c.count;
            }
        }

        private bool Matches(BreadKind kind, BungeoppangData d)
        {
            switch (kind)
            {
                case BreadKind.RedBean: return d.filling == FillingType.RedBean;
                case BreadKind.Custard: return d.filling == FillingType.Custard;
                case BreadKind.SweetPotato: return d.filling == FillingType.SweetPotato;
                case BreadKind.Winged: return d.overflowed;
                case BreadKind.Golden: return d.golden;
                default: return kind == CookKind(d);
            }
        }

        // 굽기는 앞뒤 중 더 눈에 띄는 쪽 하나로: 탐 > 덜 익음 > 바삭 > 딱 좋음
        private BreadKind CookKind(BungeoppangData d)
        {
            CookLevel front = moldSettings.GetCookLevel(d.frontDoneness), back = moldSettings.GetCookLevel(d.backDoneness);
            if (front == CookLevel.Burnt || back == CookLevel.Burnt) return BreadKind.Burnt;
            if (front == CookLevel.Undercooked || back == CookLevel.Undercooked) return BreadKind.Undercooked;
            return front == CookLevel.Overcooked || back == CookLevel.Overcooked ? BreadKind.Crispy : BreadKind.Perfect;
        }
    }
}
