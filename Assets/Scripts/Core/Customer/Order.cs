using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>손님 주문: 속 종류별 주문 개수와 받은 개수</summary>
    public class Order
    {
        private readonly int[] requested = new int[3]; // FillingType 순서 (None, RedBean, Custard)
        private readonly int[] served = new int[3];

        public Order(int redBean, int custard)
        {
            requested[(int)FillingType.RedBean] = Mathf.Max(0, redBean);
            requested[(int)FillingType.Custard] = Mathf.Max(0, custard);
        }

        public int Requested(FillingType f) => requested[(int)f];
        public int Served(FillingType f) => served[(int)f];
        public int Remaining(FillingType f) => requested[(int)f] - served[(int)f];

        public int TotalRequested => requested[1] + requested[2];
        public int TotalServed => served[1] + served[2];
        public bool IsComplete => TotalServed >= TotalRequested;

        internal void MarkServed(FillingType f)
        {
            served[(int)f]++;
        }

        /// <summary>min~max개를 팥·슈크림 무작위로 섞어서 주문</summary>
        public static Order CreateRandom(int min, int max)
        {
            int count = Random.Range(Mathf.Max(1, min), Mathf.Max(min, max) + 1);
            int redBean = 0;
            for (int i = 0; i < count; i++)
            {
                if (Random.value < 0.5f) redBean++;
            }
            return new Order(redBean, count - redBean);
        }

        public override string ToString() => $"팥 {Requested(FillingType.RedBean)}, 슈크림 {Requested(FillingType.Custard)}";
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
