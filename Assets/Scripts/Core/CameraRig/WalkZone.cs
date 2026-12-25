using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 가판대 밖에서 걸어 다닐 수 있는 곳 (집에 가는 길, 집 안). FirstPersonCamera.EnterZone에 넘김.
    /// 네모 칸(areas) 여러 개를 이어 붙인 모양: 어느 칸에든 들어 있으면 걸을 수 있고, 밖으로 나가려 하면 가장 가까운 칸 끝에서 멈춤
    /// → 가구·기둥 자리만 비워 두면 돌아서 걷게 됨.
    /// </summary>
    [Serializable]
    public class WalkZone
    {
        [Tooltip("눈높이 (기준점에서 위로)")]
        public float eyeHeight = 1.65f;
        [Tooltip("걷는 빠르기 배율 (CameraSettings.moveSpeed 기준)")]
        public float speedScale = 1f;
        [Tooltip("위로 볼 수 있는 최대 각도 (음수 = 위). 좌우는 제한 없음")]
        public float minPitch = -45f;
        [Tooltip("아래로 볼 수 있는 최대 각도")]
        public float maxPitch = 70f;
        [Tooltip("들어설 때 이보다 아래를 보고 있으면 이 각도까지 고개를 듦 (가판대를 내려다보던 채로 걷지 않게)")]
        public float enterPitch = 4f;
        [Tooltip("걸을 수 있는 네모 칸들 (x, z). 서로 겹치거나 맞닿아야 건너갈 수 있음")]
        public WalkArea[] areas = Array.Empty<WalkArea>();

        /// <summary>걸을 수 있는 곳 안으로 (x, z만). 이미 안이면 그대로</summary>
        public Vector3 Clamp(Vector3 local)
        {
            if (areas == null || areas.Length == 0) return local;
            Vector3 best = local;
            float bestSqr = float.MaxValue;
            foreach (WalkArea a in areas)
            {
                var p = new Vector3(Mathf.Clamp(local.x, a.min.x, a.max.x), local.y, Mathf.Clamp(local.z, a.min.y, a.max.y));
                float sqr = (p - local).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                best = p;
                bestSqr = sqr;
            }
            return best;
        }
    }

    /// <summary>걸을 수 있는 네모 칸 하나 (x, z)</summary>
    [Serializable]
    public struct WalkArea
    {
        public Vector2 min;
        public Vector2 max;

        public WalkArea(float minX, float minZ, float maxX, float maxZ)
        {
            min = new Vector2(minX, minZ);
            max = new Vector2(maxX, maxZ);
        }
    }
}
