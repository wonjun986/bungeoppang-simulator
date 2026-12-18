using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 틀에서 꺼낸 붕어빵 오브젝트. 지금은 결과 데이터만 들고 있음.
    /// 온도(식는 시스템)와 드래그는 다음 작업에서 추가.
    /// </summary>
    public class Bungeoppang : MonoBehaviour
    {
        [SerializeField] private BungeoppangData data;

        public BungeoppangData Data => data;
        public FillingType Filling => data.filling;
        public float FrontDoneness => data.frontDoneness;
        public float BackDoneness => data.backDoneness;
        public bool Overflowed => data.overflowed;

        public void Init(BungeoppangData result)
        {
            data = result;
        }
    }
}
