using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>굽는 중인 틀에서 다음에 할 일</summary>
    public enum BakeAction
    {
        Flip,    // 뒤집기
        TakeOut  // 꺼내기
    }

    public enum BakeStage
    {
        Wait,  // 아직 (Seconds = 할 때까지 남은 초)
        Now,   // 지금 하면 딱 좋음 (Seconds = 딱 좋은 시간이 끝날 때까지)
        Late,  // 늦음, 꺼내면 조금 탐 (Seconds = 탈 때까지)
        Burnt  // 한 면이라도 탐
    }

    /// <summary>
    /// 굽기 정도를 남은 초로 바꾼 타이머. 틀의 굽기 규칙(MoldSettings)과 지금 굽는 빠르기(업그레이드·틀 강화)로 계산만 하고, 틀은 안 바꿈.
    /// 뒤집기의 "딱 좋음"은 지금 뒤집으면 꺼낼 때까지 두 면 다 딱 좋을 수 있는 동안
    /// (먼저 구운 면도 위에서 조금씩 더 익기 때문에, 아래 면이 딱 좋은 시간보다 조금 짧음).
    /// </summary>
    public readonly struct BakeTimer
    {
        public readonly BakeAction Action;
        public readonly BakeStage Stage;
        public readonly float Seconds;
        /// <summary>한 면이라도 딱 좋음을 넘어 조금 탐 (바삭하게 주문에 맞음)</summary>
        public readonly bool Overcooked;

        private BakeTimer(BakeAction action, BakeStage stage, float seconds, bool overcooked)
        {
            Action = action;
            Stage = stage;
            Seconds = seconds;
            Overcooked = overcooked;
        }

        /// <summary>굽는 중인 틀의 타이머. 굽는 중이 아니면 false</summary>
        public static bool TryGet(Mold mold, out BakeTimer timer)
        {
            timer = default;
            if (mold == null || mold.Settings == null || !mold.CanFlip) return false;

            MoldSettings s = mold.Settings;
            float down = mold.FrontIsDown ? mold.FrontDoneness : mold.BackDoneness;
            float up = mold.FrontIsDown ? mold.BackDoneness : mold.FrontDoneness;
            float downRate = s.bakeRateDown * GameModifiers.BakeSpeed;
            float upRate = s.bakeRateUp * GameModifiers.BakeSpeed;
            timer = Calculate(s, down, up, downRate, upRate, Mathf.Max(1f, GameModifiers.BakeHold));
            return true;
        }

        // hold = 다 익은 뒤로 몇 배 천천히 익는지 (틀 강화, 1 = 그대로)
        private static BakeTimer Calculate(MoldSettings s, float down, float up, float downRate, float upRate, float hold)
        {
            bool over = down > s.perfectMax || up > s.perfectMax;
            if (down > s.burntThreshold || up > s.burntThreshold) return new BakeTimer(BakeAction.TakeOut, BakeStage.Burnt, 0f, over);

            float cooked = s.cookedMin;
            float downReady = Until(down, cooked, downRate, cooked, hold);
            float upReady = Until(up, cooked, upRate, cooked, hold);
            // 위 면이 다 익었거나, 안 뒤집고 기다려도 두 면 다 딱 좋게 되면 꺼내기
            float bothReady = Mathf.Max(downReady, upReady);
            BakeAction action = upReady <= 0f || After(down, bothReady, downRate, cooked, hold) <= s.perfectMax ? BakeAction.TakeOut : BakeAction.Flip;

            float wait = action == BakeAction.TakeOut ? bothReady : downReady;
            if (wait > 0f) return new BakeTimer(action, BakeStage.Wait, wait, over);

            float good = Until(down, s.perfectMax, downRate, cooked, hold);
            if (action == BakeAction.TakeOut) good = Mathf.Min(good, Until(up, s.perfectMax, upRate, cooked, hold));
            else good = Mathf.Min(good, FlipLimit(s, down, up, downRate, upRate, hold));
            if (good > 0f) return new BakeTimer(action, BakeStage.Now, good, over);

            float burn = Mathf.Min(Until(down, s.burntThreshold, downRate, cooked, hold), Until(up, s.burntThreshold, upRate, cooked, hold));
            return new BakeTimer(action, BakeStage.Late, burn, over);
        }

        // 몇 초 안에 뒤집어야, 위 면(뒤집으면 아래)이 다 익을 때까지 지금 아래 면이 딱 좋음을 안 넘는지.
        // down + d/h·x + u/h·(cookedMin − up − u·x) / d ≤ perfectMax 를 x로 푼 것
        // (d·u = 아래·위 빠르기, h = hold. 아래 면은 이미 다 익어서 h배 천천히, 위 면은 아직 덜 익어서 그대로)
        private static float FlipLimit(MoldSettings s, float down, float up, float downRate, float upRate, float hold)
        {
            if (downRate <= upRate) return 0f;
            float left = s.perfectMax - down - upRate / hold * (s.cookedMin - up) / downRate;
            return left * hold / (downRate - upRate * upRate / downRate);
        }

        // 굽기 정도가 to가 될 때까지 몇 초 (cooked부터는 hold배 천천히)
        private static float Until(float from, float to, float rate, float cooked, float hold)
        {
            if (from >= to) return 0f;
            if (rate <= 0f) return float.PositiveInfinity;
            float fast = Mathf.Max(0f, Mathf.Min(to, cooked) - from);
            return (fast + (to - from - fast) * hold) / rate;
        }

        // seconds초 뒤의 굽기 정도 (Until과 반대 방향)
        private static float After(float from, float seconds, float rate, float cooked, float hold)
        {
            float amount = rate * seconds;
            float fast = Mathf.Clamp(cooked - from, 0f, amount);
            return from + fast + (amount - fast) / hold;
        }
    }
}
