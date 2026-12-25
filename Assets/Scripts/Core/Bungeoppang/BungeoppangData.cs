namespace BungeoppangSim.Core
{
    /// <summary>틀에서 꺼낸 순간의 붕어빵 결과</summary>
    [System.Serializable]
    public class BungeoppangData
    {
        public FillingType filling;
        public float batterAmount;
        public bool overflowed;
        public float frontDoneness;
        public float backDoneness;
        /// <summary>황금 붕어빵 (양면 딱 좋게 구우면 가끔, MoldSettings.goldenChance)</summary>
        public bool golden;
    }
}
