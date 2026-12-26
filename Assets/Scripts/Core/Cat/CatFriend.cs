using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    public enum CatFriendState
    {
        Hidden,  // 아직 친구가 아니거나 장사 중
        Walking, // 집에 가는 길: 앞장서서 가다가 돌아보며 기다림
        Awake,   // 이불 위에 앉아서 나를 봄
        Asleep   // 이불 위에서 잠
    }

    /// <summary>
    /// 길고양이 데려오기: 장사 중에 붕어빵을 몇 번 주면 친구가 되고, 그날부터 장사가 끝나면 같이 집에 가서 이불 위에서 잠.
    /// 방에서 누르면 일어나서 "야옹~". 낮에는 하던 대로 가판대에 놀러 옴 (StreetCat).
    /// 이 오브젝트가 고양이 자리로 움직임. 모습은 CatFriendView, 말풍선은 UI(CatMarkerView)가 Talk를 읽어서 그림. 수치는 CatSettings
    /// </summary>
    public class CatFriend : MonoBehaviour, ISaved
    {
        [SerializeField] private CatSettings settings;
        [SerializeField] private StreetCat cat;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private HomeTrip home;
        [Tooltip("플레이어 (걷는 자리)")]
        [SerializeField] private Transform player;
        [Tooltip("방에서 누르는 곳 (집에 있을 때만 켜짐)")]
        [SerializeField] private ClickSpot spot;
        [SerializeField] private Collider area;
        [Tooltip("이불 위 자리")]
        [SerializeField] private Transform bedPlace;
        [Tooltip("땅 높이 (월드 Y)")]
        [SerializeField] private float groundY = -1f;

        private float along;     // 집에 가는 길에서 온 거리
        private float talkTimer; // 말풍선·깨어 있는 시간
        private string line = "";
        private int petTurn;

        public CatSettings Settings => settings;
        /// <summary>지금까지 붕어빵을 준 횟수</summary>
        public int Feeds { get; private set; }
        /// <summary>친구가 되는 데 필요한 횟수 (시연 모드는 적음)</summary>
        public int FeedsNeeded => Mathf.Max(1, dayManager.IsDemo ? settings.demoFeedsToAdopt : settings.feedsToAdopt);
        public bool IsFriend => isActiveAndEnabled && settings.adoptEnabled && Feeds >= FeedsNeeded;
        /// <summary>집에 데려온 적이 있음 (같이 사는 중)</summary>
        public bool LivesAtHome { get; private set; }
        public CatFriendState State { get; private set; } = CatFriendState.Hidden;
        /// <summary>걷는 길에서 지금 움직이는 중</summary>
        public bool IsMoving { get; private set; }
        /// <summary>보는 쪽 (바닥 방향, 길이 1)</summary>
        public Vector3 Facing { get; private set; } = Vector3.back;
        /// <summary>지금 하는 말 (없으면 빈 글자)</summary>
        public string Talk => State == CatFriendState.Asleep ? settings.sleepText : State != CatFriendState.Hidden && talkTimer > 0f ? line : "";

        /// <summary>붕어빵을 받아먹음 (Feeds가 늘어난 뒤)</summary>
        public event Action<CatFriend> Fed;
        /// <summary>처음으로 집에 들어옴</summary>
        public event Action<CatFriend> MovedIn;
        /// <summary>쓰다듬음</summary>
        public event Action<CatFriend> Petted;

        private void Awake()
        {
            if (settings == null || cat == null || dayManager == null || home == null || player == null || spot == null || area == null || bedPlace == null ||
                settings.homePath == null || settings.homePath.Length < 2)
            {
                Debug.LogError($"[CatFriend] {name}: 연결 안 된 것이 있거나 집에 가는 길(CatSettings.homePath)이 비었습니다.", this);
                enabled = false;
                return;
            }
            spot.MaxDistance = settings.petDistance;
            SetClickable(false);
        }

        private void OnEnable()
        {
            cat.Fed += OnFed;
            home.Entered += OnEntered;
            spot.Clicked += OnPetted;
        }

        private void OnDisable()
        {
            if (cat != null) cat.Fed -= OnFed;
            if (home != null) home.Entered -= OnEntered;
            if (spot != null) spot.Clicked -= OnPetted;
        }

        private void OnFed(StreetCat c, BungeoppangData data)
        {
            Feeds++;
            Fed?.Invoke(this);
        }

        void ISaved.Save(SaveData d)
        {
            d.catFeeds = Feeds;
            d.catAtHome = LivesAtHome;
        }

        void ISaved.Load(SaveData d)
        {
            Feeds = Mathf.Max(0, d.catFeeds);
            LivesAtHome = d.catAtHome;
        }

        private void Update()
        {
            GamePhase phase = dayManager.Phase;
            bool atHome = phase == GamePhase.AtHome;
            SetClickable(atHome && home.Target != null && (State == CatFriendState.Awake || State == CatFriendState.Asleep));
            switch (State)
            {
                case CatFriendState.Hidden:
                    // 가판대에 와 있었으면 뛰어내린 다음에
                    if (phase == GamePhase.GoingHome && IsFriend && cat.State == CatState.Away) StartWalking();
                    break;
                case CatFriendState.Walking:
                    talkTimer -= Time.deltaTime;
                    Walk(Time.deltaTime);
                    break;
                case CatFriendState.Awake:
                    if (!atHome) break; // 하루 결과를 보는 동안은 기다림
                    talkTimer -= Time.deltaTime;
                    Facing = Flat(player.position - transform.position, Facing);
                    if (talkTimer <= 0f) State = CatFriendState.Asleep;
                    break;
            }
            if (phase == GamePhase.Open) State = CatFriendState.Hidden;
        }

        // ---- 집에 가는 길 ----
        private void StartWalking()
        {
            State = CatFriendState.Walking;
            along = 0f;
            Say(settings.followText, settings.followTalkSeconds);
            Walk(0f);
        }

        // 길을 따라 플레이어보다 조금 앞까지 가서 돌아보며 기다림. 뒤로는 안 감
        private void Walk(float dt)
        {
            float target = Mathf.Max(along, Mathf.Min(PathLength, Project(player.position) + settings.leadDistance));
            IsMoving = target - along > 0.01f;
            along = Mathf.MoveTowards(along, target, settings.walkSpeed * dt);
            transform.position = PointAt(along, out Vector3 direction);
            Facing = IsMoving ? direction : Flat(player.position - transform.position, Facing);
        }

        private Vector3 PathPoint(int i) => new Vector3(settings.homePath[i].x, groundY, settings.homePath[i].y);

        private float PathLength
        {
            get
            {
                float sum = 0f;
                for (int i = 1; i < settings.homePath.Length; i++) sum += Vector3.Distance(PathPoint(i - 1), PathPoint(i));
                return sum;
            }
        }

        private Vector3 PointAt(float distance, out Vector3 direction)
        {
            for (int i = 1; ; i++)
            {
                Vector3 a = PathPoint(i - 1), b = PathPoint(i);
                float length = Vector3.Distance(a, b);
                direction = (b - a) / Mathf.Max(0.001f, length);
                if (distance <= length || i == settings.homePath.Length - 1) return a + direction * Mathf.Min(distance, length);
                distance -= length;
            }
        }

        // 길에서 이 자리와 가장 가까운 곳까지의 거리
        private float Project(Vector3 p)
        {
            p.y = groundY;
            float best = float.MaxValue, result = 0f, start = 0f;
            for (int i = 1; i < settings.homePath.Length; i++)
            {
                Vector3 a = PathPoint(i - 1), ab = PathPoint(i) - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                float d = (a + ab * t - p).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    result = start + ab.magnitude * t;
                }
                start += ab.magnitude;
            }
            return result;
        }

        // ---- 집 ----
        private void OnEntered()
        {
            if (!IsFriend) return;
            transform.position = bedPlace.position;
            Facing = Flat(player.position - transform.position, Vector3.back);
            IsMoving = false;
            bool first = !LivesAtHome;
            LivesAtHome = true;
            State = first ? CatFriendState.Awake : CatFriendState.Asleep;
            if (!first) return;
            Say(settings.firstNightText, settings.firstNightSeconds);
            MovedIn?.Invoke(this);
        }

        private void OnPetted(ClickSpot s)
        {
            State = CatFriendState.Awake;
            string[] texts = settings.petTexts;
            Say(texts.Length > 0 ? texts[petTurn++ % texts.Length] : "", settings.awakeSeconds);
            Petted?.Invoke(this);
        }

        private void Say(string text, float seconds)
        {
            line = text;
            talkTimer = seconds;
        }

        private void SetClickable(bool on)
        {
            if (area.enabled != on) area.enabled = on;
            spot.Available = on;
        }

        private static Vector3 Flat(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : fallback;
        }
    }
}
