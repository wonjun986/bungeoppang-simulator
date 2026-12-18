namespace BungeoppangSim.Core
{
    /// <summary>
    /// 드래그한 붕어빵을 놓을 수 있는 대상 (보온통, 나중에 손님).
    /// 받으면 true. false면 붕어빵은 가판대 위에 놓임.
    /// </summary>
    public interface IBungeoppangReceiver
    {
        bool TryReceive(Bungeoppang bungeoppang);
    }
}
