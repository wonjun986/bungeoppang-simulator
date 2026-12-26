using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>오늘의 도전 종류 (무엇을 세는지)</summary>
    public enum ChallengeKind
    {
        PerfectBread,    // 두 면 다 딱 좋게 구워 꺼낸 붕어빵
        Combo,           // 뒤집기 콤보
        HappyCustomers,  // 주문을 다 받고 간 손님
        Golden,          // 황금 붕어빵
        NoBurn,          // 태우지 않고 이어서 꺼낸 붕어빵 (타면 0부터, 덜 익은 것은 안 셈)
        ExactChange      // 딱 맞게 준 거스름돈
    }

    /// <summary>도전 하나: 이름, 할 일, 단계마다 채울 수</summary>
    [Serializable]
    public class ChallengeGoal
    {
        public ChallengeKind kind;
        [Tooltip("화면 왼쪽 아래 칸에 나오는 짧은 이름")]
        public string label;
        [Tooltip("알림에 나오는 할 일. {0} = 채울 수")]
        public string task;
        [Tooltip("별 하나 / 둘 / 셋에 필요한 수")]
        public int[] steps;
        [Tooltip("시연 모드에서 필요한 수 (비우면 시연 모드에는 안 나옴)")]
        public int[] demoSteps;
        [Tooltip("이 날부터 나옴 (1부터)")]
        [Min(1)] public int fromDay = 1;

        public int[] StepsFor(bool demo) => demo ? demoSteps : steps;
    }

    /// <summary>
    /// 오늘의 도전 수치. 에셋은 Assets/Data/ChallengeSettings (Create > Bungeoppang > Challenge Settings).
    /// 날마다 하나를 골라 별 셋까지 도전. 별마다 저금(rewards)과 평판(ReputationSettings.challengeStar)을 받음.
    /// </summary>
    [CreateAssetMenu(fileName = "ChallengeSettings", menuName = "Bungeoppang/Challenge Settings")]
    public class ChallengeSettings : ScriptableObject
    {
        public bool challengeEnabled = true;
        [Tooltip("첫날 도전 (가장 쉬운 것으로). 둘째 날부터는 안 나온 것 중에서 무작위")]
        public ChallengeKind firstDay = ChallengeKind.PerfectBread;

        [Header("별마다 받는 저금 (원). 마지막 날은 저금을 쓸 데가 없어서 평판만")]
        public int[] rewards = { 2000, 3000, 5000 };
        public int[] demoRewards = { 300, 500, 700 };

        [Header("도전")]
        public ChallengeGoal[] goals =
        {
            new ChallengeGoal { kind = ChallengeKind.PerfectBread, label = "딱 좋은 붕어빵", task = "딱 좋은 붕어빵 {0}개 굽기", steps = new[] { 4, 12, 22 }, demoSteps = new[] { 2, 5, 9 } },
            new ChallengeGoal { kind = ChallengeKind.Combo, label = "뒤집기 콤보", task = "뒤집기 콤보 {0} 잇기", steps = new[] { 4, 10, 20 }, demoSteps = new[] { 3, 5, 8 } },
            new ChallengeGoal { kind = ChallengeKind.HappyCustomers, label = "만족한 손님", task = "손님 {0}명 만족시키기", steps = new[] { 4, 8, 13 }, demoSteps = new[] { 2, 3, 5 } },
            new ChallengeGoal { kind = ChallengeKind.NoBurn, label = "안 태우고 이어 굽기", task = "태우지 않고 {0}개 이어 굽기", steps = new[] { 5, 12, 22 }, demoSteps = new[] { 3, 6, 9 }, fromDay = 2 },
            new ChallengeGoal { kind = ChallengeKind.Golden, label = "황금 붕어빵", task = "황금 붕어빵 {0}개 굽기", steps = new[] { 1, 2, 4 }, demoSteps = new int[0], fromDay = 2 },
            new ChallengeGoal { kind = ChallengeKind.ExactChange, label = "딱 맞는 거스름돈", task = "거스름돈 {0}번 딱 맞게 주기", steps = new[] { 1, 2, 4 }, demoSteps = new int[0], fromDay = 2 }
        };

        public ChallengeGoal GoalOf(ChallengeKind kind)
        {
            foreach (ChallengeGoal g in goals)
            {
                if (g.kind == kind) return g;
            }
            return null;
        }

        /// <summary>step번째 별(1부터)의 저금</summary>
        public int RewardFor(int step, bool demo)
        {
            int[] r = demo ? demoRewards : rewards;
            return r == null || r.Length == 0 ? 0 : r[Mathf.Clamp(step - 1, 0, r.Length - 1)];
        }
    }
}
