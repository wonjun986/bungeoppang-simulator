using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>손님이 받은 붕어빵 품질 (평판에 씀, CustomerSettings.QualityOf)</summary>
    public enum BreadQuality
    {
        Perfect, // 앞뒤 딱 좋음 (또는 특이 주문대로)
        Okay,    // 조금 탐·넘침
        Cold,    // 식음
        Bad      // 덜 익음·탐
    }

    /// <summary>특이 주문 (손님 한 명의 모든 붕어빵에 해당)</summary>
    public enum SpecialRequest
    {
        None,
        Crispy, // 바삭하게: 앞뒤 모두 "조금 탐"(진하게 익음)
        Winged  // 날개 붙은 걸로: 반죽이 넘쳐 테두리가 바삭한 것
    }

    /// <summary>손님 주문: 속 종류별 주문 개수와 받은 개수</summary>
    public class Order
    {
        /// <summary>주문에 나올 수 있는 속 (UI는 이 순서로 칸을 그림)</summary>
        public static readonly FillingType[] AllFillings = { FillingType.RedBean, FillingType.Custard, FillingType.SweetPotato };
        private static readonly FillingType[] BasicMenu = { FillingType.RedBean, FillingType.Custard };

        private readonly int[] requested = new int[4]; // FillingType 순서 (None, RedBean, Custard, SweetPotato)
        private readonly int[] served = new int[4];
        private readonly FillingType[] menu; // 진상 손님이 주문을 바꿀 때 고를 수 있는 속

        public Order(int redBean, int custard) : this(redBean, custard, 0) { }

        public Order(int redBean, int custard, int sweetPotato)
            : this(redBean, custard, sweetPotato, sweetPotato > 0 ? AllFillings : BasicMenu) { }

        private Order(int redBean, int custard, int sweetPotato, FillingType[] menu)
        {
            requested[(int)FillingType.RedBean] = Mathf.Max(0, redBean);
            requested[(int)FillingType.Custard] = Mathf.Max(0, custard);
            requested[(int)FillingType.SweetPotato] = Mathf.Max(0, sweetPotato);
            this.menu = menu;
        }

        public int Requested(FillingType f) => requested[(int)f];
        public int Served(FillingType f) => served[(int)f];
        public int Remaining(FillingType f) => requested[(int)f] - served[(int)f];

        public int TotalRequested => requested[1] + requested[2] + requested[3];
        public int TotalServed => served[1] + served[2] + served[3];
        public bool IsComplete => TotalServed >= TotalRequested;

        internal void MarkServed(FillingType f)
        {
            served[(int)f]++;
        }

        /// <summary>
        /// 아직 안 받은 것 하나를 다른 속으로 바꿈 (진상 손님). 바꿨으면 true, from → to.
        /// 남은 게 있는 속 중에서 무작위로 고르고, 메뉴에 있는 다른 속으로 바꿈.
        /// </summary>
        internal bool ChangeOne(out FillingType from, out FillingType to)
        {
            from = to = FillingType.None;
            var left = new System.Collections.Generic.List<FillingType>();
            foreach (FillingType f in AllFillings)
            {
                if (Remaining(f) > 0) left.Add(f);
            }
            if (left.Count == 0) return false;
            from = left[Random.Range(0, left.Count)];
            var others = new System.Collections.Generic.List<FillingType>();
            foreach (FillingType f in menu)
            {
                if (f != from) others.Add(f);
            }
            if (others.Count == 0) return false;
            to = others[Random.Range(0, others.Count)];
            requested[(int)from]--;
            requested[(int)to]++;
            return true;
        }

        /// <summary>min~max개를 팥·슈크림 무작위로 섞어서 주문</summary>
        public static Order CreateRandom(int min, int max) => CreateRandom(min, max, false, 0f);

        /// <summary>
        /// min~max개 무작위 주문. sweetPotato(고구마가 메뉴에 있음)면 하나마다 sweetPotatoShare 확률로 고구마,
        /// 나머지는 팥·슈크림 반반.
        /// </summary>
        public static Order CreateRandom(int min, int max, bool sweetPotato, float sweetPotatoShare)
        {
            int count = Random.Range(Mathf.Max(1, min), Mathf.Max(min, max) + 1);
            int redBean = 0, potato = 0;
            for (int i = 0; i < count; i++)
            {
                if (sweetPotato && Random.value < sweetPotatoShare) potato++;
                else if (Random.value < 0.5f) redBean++;
            }
            return new Order(redBean, count - redBean - potato, potato, sweetPotato ? AllFillings : BasicMenu);
        }

        public override string ToString() =>
            $"팥 {Requested(FillingType.RedBean)}, 슈크림 {Requested(FillingType.Custard)}" +
            (Requested(FillingType.SweetPotato) > 0 ? $", 고구마 {Requested(FillingType.SweetPotato)}" : "");
    }

    /// <summary>손님이 떠날 때 결과 (다음 작업에서 돈·돈통으로 연결)</summary>
    public class CustomerResult
    {
        public int ordered;
        public int served;
        /// <summary>주문을 전부 받고 떠났는지 (false면 인내심이 다 떨어짐)</summary>
        public bool completed;
        /// <summary>발표자 단축키(F1)로 보낸 손님. 만족·화남 어느 쪽으로도 안 셈</summary>
        public bool dismissed;
        /// <summary>붕어빵 값 합계</summary>
        public int paid;
        public int tip;
        public int Total => paid + tip;
    }
}
