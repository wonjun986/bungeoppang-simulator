using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>벽의 도감 판 모습: 아직 못 만든 칸은 물음표, 만든 칸은 붕어빵. 집에 오면 새로 만든 것이 하나씩 톡톡 붙음. BreadBook의 getter만 읽음</summary>
    public class BreadBoardView : MonoBehaviour, ISaved
    {
        [Serializable]
        private class Slot
        {
            public BreadKind kind;
            public Transform found;
            public GameObject blank;
            [NonSerialized] public float age = -1f; // 0 이상이면 붙었음
        }

        [SerializeField] private BreadBook book;
        [SerializeField] private HomeTrip home;
        [SerializeField] private Slot[] slots = new Slot[0];

        private float wait;

        private void OnEnable()
        {
            wait = 0.6f; // 하루 결과 창이 닫히고 조금 뒤부터
            foreach (Slot s in slots)
            {
                if (s.age >= 0f) s.age = float.MaxValue; // 붙던 중에 자러 갔으면 다 붙은 것으로
                Apply(s);
            }
        }

        private void Update()
        {
            if (book == null || home == null) return;
            float dt = Time.deltaTime;
            foreach (Slot s in slots)
            {
                if (s.age < 0f || s.age >= book.Settings.popSeconds) continue;
                s.age += dt;
                Apply(s);
            }
            if (home.Target == null || home.Fade > 0.3f) return; // 방을 걸어 다닐 때만 새로 붙임
            wait -= dt;
            if (wait > 0f) return;
            foreach (Slot s in slots)
            {
                if (s.age >= 0f || !book.Has(s.kind)) continue;
                s.age = 0f;
                wait = book.Settings.popGap;
                Apply(s);
                return;
            }
        }

        void ISaved.Save(SaveData d)
        {
            foreach (Slot s in slots)
            {
                if (s.age >= 0f) d.breadsOnBoard.Add(s.kind.ToString());
            }
        }

        // 모습은 방이 켜질 때(OnEnable) 맞춤
        void ISaved.Load(SaveData d)
        {
            foreach (Slot s in slots) s.age = d.breadsOnBoard.Contains(s.kind.ToString()) ? float.MaxValue : -1f;
        }

        private void Apply(Slot s)
        {
            bool on = s.age >= 0f;
            s.blank.SetActive(!on);
            s.found.gameObject.SetActive(on);
            if (!on) return;
            float t = book.Settings.popSeconds <= 0f ? 1f : Mathf.Clamp01(s.age / book.Settings.popSeconds);
            s.found.localScale = Vector3.one * (t >= 1f ? 1f : t + Mathf.Sin(t * Mathf.PI) * 0.35f); // 살짝 커졌다가 제자리
        }
    }
}
