using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 장사 끝나고 돌아가는 집 수치. 에셋은 Assets/Data/HomeSettings (Create > Bungeoppang > Home Settings).
    /// 걷는 범위는 집·가구 자리에 맞춘 것 → HomeBuilder에서 자리를 바꾸면 같이 고치기
    /// </summary>
    [CreateAssetMenu(fileName = "HomeSettings", menuName = "Bungeoppang/Home Settings")]
    public class HomeSettings : ScriptableObject
    {
        [Tooltip("끄면 집에 안 가고 마감 → 결과 → 바로 다음 날")]
        public bool homeEnabled = true;

        [Header("집에 가는 길 (가판대 뒤 → 오른쪽 골목 → 집 문)")]
        [Tooltip("칸 좌표는 월드 (x, z). 눈높이는 땅(y -1)에서")]
        public WalkZone street = new WalkZone
        {
            eyeHeight = 1.65f,
            speedScale = 1.3f,
            areas = new[]
            {
                new WalkArea(-4.2f, -5.6f, 4.3f, -1.55f), // 가판대 뒤
                new WalkArea(4.2f, -5.6f, 7.2f, -3.05f),  // 골목 (천막 뒤 기둥 옆으로 돌아서)
            }
        };
        [Tooltip("문·이불을 누를 수 있는 거리 (m)")]
        public float clickDistance = 2.4f;

        [Header("집 안")]
        [Tooltip("칸 좌표는 방 가운데 기준 (x, z). 밥상·이불·서랍장 자리를 비움")]
        public WalkZone room = new WalkZone
        {
            eyeHeight = 1.6f,
            speedScale = 0.85f,
            areas = new[]
            {
                new WalkArea(-2.6f, -2.0f, 2.6f, -0.45f), // 현관 쪽
                new WalkArea(0.1f, -0.6f, 0.75f, 2.1f),   // 밥상과 이불 사이
                new WalkArea(-2.0f, -0.6f, -1.65f, 2.1f), // 서랍장과 밥상 사이
                new WalkArea(-2.0f, 1.6f, 0.75f, 2.1f),   // 창문 앞
            }
        };
        [Tooltip("들어왔을 때 서 있는 자리 (방 가운데 기준 x, z)")]
        public Vector2 enterPosition = new Vector2(0.3f, -1.75f);
        [Tooltip("들어왔을 때 보는 방향 (좌우, 아래 각도)")]
        public Vector2 enterLook = new Vector2(0f, 14f);

        [Header("화면 전환")]
        [Tooltip("어두워지고 밝아지는 시간 (초)")]
        public float fadeSeconds = 0.45f;
        [Tooltip("집에 들어와 방을 둘러볼 틈 (초). 그다음 결과 화면")]
        public float resultDelay = 1f;
        [Tooltip("자는 동안 깜깜한 시간 (초)")]
        public float sleepSeconds = 1.3f;
        public string sleepText = "쿨쿨…";
    }
}
