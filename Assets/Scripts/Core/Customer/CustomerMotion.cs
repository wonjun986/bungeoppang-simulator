using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 손님 움직임 (애니메이션 파일 없이 코드로 관절을 돌림). Customer의 상태와 이벤트만 읽고, 몸 모델만 움직임.
    /// - 걸어오기: 길 끝에서 인도를 따라 걸어와 자리에서 가판대를 봄 / 떠나기: 반응한 뒤 돌아서 걸어 나감
    /// - 기다리기: 숨쉬기, 몸 흔들기, 두리번거리기, 눈 깜빡임, 가끔 손 비비기·틀 들여다보기. 인내심이 적으면 발 구르기
    /// - 반응: 붕어빵 받기(손 내밀고 끄덕), 황금(폴짝폴짝), 안 받음(고개 젓기), 떠날 때 기쁨(손 흔들기) / 화남(발 구르고 몸을 숙여 빨리 걸음)
    /// 관절: 팔·다리는 아래로 늘어진 모양이 0도, X축 +가 앞(가판대 쪽, -Z)으로 듦.
    /// </summary>
    public class CustomerMotion : MonoBehaviour
    {
        private enum Gesture { None, RubHands, Peek }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Customer customer;
        [Header("관절")]
        [SerializeField] private Transform model;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform eyes;
        [SerializeField] private Transform armL;
        [SerializeField] private Transform armR;
        [SerializeField] private Transform legL;
        [SerializeField] private Transform legR;
        [Tooltip("받은 붕어빵 (오른손)")]
        [SerializeField] private Renderer heldBread;
        [SerializeField] private Color goldenBreadColor = new Color(1f, 0.78f, 0.2f);

        [Header("걷기")]
        [Tooltip("걸어오는 길 (자리에서 길 쪽으로 떨어진 거리). 나갈 때는 조금 더 바깥")]
        [SerializeField] private float laneIn = 0.85f;
        [SerializeField] private float laneOut = 1.3f;
        [SerializeField] private float stepLength = 0.62f;
        [SerializeField] private float legSwing = 30f;
        [SerializeField] private float armSwing = 26f;
        [SerializeField] private float walkBob = 0.045f;
        [Tooltip("떠나기 전에 자리에서 반응하는 시간 (초)")]
        [SerializeField] private float reactSeconds = 0.65f;

        [Header("기다리기")]
        [SerializeField] private float lookYaw = 30f;
        [Tooltip("인내심이 이보다 적으면 발을 구름")]
        [SerializeField, Range(0f, 1f)] private float hurryBelow = 0.4f;
        [Tooltip("손님마다 키가 조금씩 다름 (배율)")]
        [SerializeField] private Vector2 heightRange = new Vector2(0.94f, 1.03f);

        [Header("황금 붕어빵을 받았을 때 폴짝")]
        [SerializeField] private float hopHeight = 0.22f;
        [SerializeField] private float hopSeconds = 0.9f;
        [SerializeField] private int hopCount = 3;

        private float seed;
        private float height;
        private float walked;      // 걸은 거리 (걸음 위상)
        private float walkAmount;  // 걷는 정도 0~1
        private Vector3 lastPos;
        private float leaveTime = -1f;
        private Vector3 leaveFrom;
        private float leaveYawFrom;
        private float hopTime = -1f;
        private float serveTime = -1f;
        private float rejectTime = -1f;
        private float blinkAt;
        private float nextLook;
        private Vector2 lookTarget;
        private Vector2 lookNow;
        private Gesture gesture;
        private float gestureTime;
        private float gestureLength;
        private float nextGesture;
        private float armZ;
        private float eatAmount; // 붕어빵을 입에 가까이 든 정도

        private void Awake()
        {
            if (customer == null) customer = GetComponentInParent<Customer>();
            seed = Random.value * 50f;
            height = Random.Range(heightRange.x, heightRange.y);
            armZ = Mathf.Abs(Mathf.DeltaAngle(0f, armL.localEulerAngles.z));
            blinkAt = Random.Range(1f, 4f);
            nextLook = Random.Range(0.3f, 1.5f);
            nextGesture = Random.Range(3f, 7f);
            if (heldBread != null) heldBread.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (customer == null) return;
            customer.Served += OnServed;
            customer.Rejected += OnRejected;
            customer.Left += OnLeft;
        }

        private void OnDisable()
        {
            if (customer == null) return;
            customer.Served -= OnServed;
            customer.Rejected -= OnRejected;
            customer.Left -= OnLeft;
        }

        private void Start()
        {
            if (customer != null && customer.Regular != null) height = customer.Regular.height; // 단골은 늘 같은 키
            // 첫 프레임에 자리에 번쩍 보이지 않게
            if (customer != null && customer.State == CustomerState.Arriving) model.localPosition = ArrivePoint(0f);
            lastPos = model.localPosition;
        }

        private void OnServed(Customer c, BungeoppangData data, int price)
        {
            serveTime = 0f;
            gesture = Gesture.None;
            if (data.golden) hopTime = 0f;
            if (heldBread == null) return;
            heldBread.gameObject.SetActive(true);
            if (!data.golden) return;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, goldenBreadColor);
            heldBread.SetPropertyBlock(block);
        }

        private void OnRejected(Customer c, Bungeoppang b)
        {
            rejectTime = 0f;
            gesture = Gesture.None;
        }

        private void OnLeft(Customer c, CustomerResult r)
        {
            leaveTime = 0f;
            leaveFrom = FlatPosition(model.localPosition);
            leaveYawFrom = model.localEulerAngles.y;
            gesture = Gesture.None;
        }

        private void LateUpdate()
        {
            if (customer == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // 일시정지

            // 1. 몸이 있을 곳과 보는 방향
            Vector3 pos = Vector3.zero;
            float yaw = 0f, grow = 1f;
            if (customer.State == CustomerState.Arriving) Arriving(out pos, out yaw, out grow);
            else if (customer.State == CustomerState.Leaving && leaveTime >= 0f) Leaving(dt, out pos, out yaw, out grow);

            float moved = Vector3.Distance(pos, lastPos);
            lastPos = pos;
            walked += moved;
            walkAmount = Mathf.MoveTowards(walkAmount, Mathf.Clamp01(moved / dt / 1.4f), dt * 6f);

            // 2. 관절 자세
            bool leavingAngry = customer.State == CustomerState.Leaving && !IsHappy;
            Pose p = Walk(leavingAngry);
            float idle = 1f - walkAmount;
            Idle(ref p, idle, dt);
            React(ref p, dt);
            float hop = Hop(dt);

            // 3. 넣기
            float s = height * grow;
            float bob = walkBob * (leavingAngry ? 1.3f : 1f) * Mathf.Abs(Mathf.Cos(walked / stepLength * Mathf.PI)) * walkAmount;
            model.localPosition = new Vector3(pos.x, pos.y - (1f - s) + bob + hop + p.lift, pos.z); // 발(y -1)이 땅에 붙게
            model.localRotation = Quaternion.Euler(0f, yaw, 0f);
            model.localScale = Vector3.one * s;
            float breath = 1f + 0.012f * Mathf.Sin(Time.time * 2.3f + seed);
            torso.localScale = new Vector3(1f, breath, 1f);
            torso.localRotation = Quaternion.Euler(-p.lean, 0f, p.roll); // +lean = 앞(-Z)으로 숙임
            head.localRotation = Quaternion.Euler(-p.headPitch, p.headYaw, p.headRoll);
            armL.localRotation = Quaternion.Euler(p.armL, 0f, -armZ + p.inL);
            armR.localRotation = Quaternion.Euler(p.armR, 0f, armZ - p.inR);
            legL.localRotation = Quaternion.Euler(p.legL, 0f, 0f);
            legR.localRotation = Quaternion.Euler(p.legR, 0f, 0f);
            Blink(dt);
        }

        private struct Pose
        {
            public float lean, roll, lift, headPitch, headYaw, headRoll, armL, armR, inL, inR, legL, legR; // in: 팔을 몸 안쪽으로 모음 (-면 벌림)
        }

        private bool IsHappy => customer.Result != null && (customer.Result.completed || customer.Result.dismissed);

        // ---- 걸어 다니는 길 (자리 기준 좌표. 카메라 쪽이 -Z, 길이 +Z) ----
        private float EdgeX => customer.WalkSide * customer.Settings.walkEdgeX - customer.transform.position.x;

        private static Vector3 FlatPosition(Vector3 p) => new Vector3(p.x, 0f, p.z);

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, float t) =>
            Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);

        private Vector3 ArrivePoint(float t) =>
            Curve(new Vector3(EdgeX, 0f, laneIn), new Vector3(customer.WalkSide * 0.7f, 0f, laneIn), Vector3.zero, 0.6f * t + 0.4f * t * t);

        private void Arriving(out Vector3 pos, out float yaw, out float grow)
        {
            float t = customer.Arrive01;
            pos = ArrivePoint(t);
            float walkYaw = YawOf(ArrivePoint(Mathf.Min(1f, t + 0.02f)) - ArrivePoint(Mathf.Max(0f, t - 0.02f)));
            yaw = Mathf.LerpAngle(walkYaw, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 1f, t))); // 다 와서 가판대를 봄
            grow = Mathf.SmoothStep(0.4f, 1f, Mathf.Clamp01(t * customer.WalkSeconds / 0.25f));
        }

        private void Leaving(float dt, out Vector3 pos, out float yaw, out float grow)
        {
            leaveTime += dt;
            float walkSeconds = Mathf.Max(0.1f, customer.Settings.leaveDelay + customer.WalkSeconds - reactSeconds);
            float t = Mathf.Clamp01((leaveTime - reactSeconds) / walkSeconds);
            var edge = new Vector3(EdgeX, 0f, laneOut);
            var corner = new Vector3(Mathf.Lerp(leaveFrom.x, edge.x, 0.12f), 0f, laneOut);
            Vector3 At(float k) => Curve(leaveFrom, corner, edge, 1.35f * k - 0.35f * k * k);
            pos = At(t);
            float walkYaw = YawOf(At(Mathf.Min(1f, t + 0.02f)) - At(Mathf.Max(0f, t - 0.02f)));
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(reactSeconds - 0.15f, reactSeconds + 0.35f, leaveTime));
            yaw = Mathf.LerpAngle(leaveYawFrom, walkYaw, turn);
            grow = Mathf.SmoothStep(0.4f, 1f, Mathf.Clamp01((1f - t) * walkSeconds / 0.25f));
        }

        // 모델 앞이 -Z라서 반대로
        private static float YawOf(Vector3 dir) => dir.sqrMagnitude < 1e-8f ? 0f : Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;

        // ---- 자세 ----
        private Pose Walk(bool angry)
        {
            float phase = walked / stepLength * Mathf.PI;
            float swing = Mathf.Sin(phase) * walkAmount;
            var p = new Pose
            {
                legL = swing * legSwing,
                legR = -swing * legSwing,
                armL = -swing * armSwing * (angry ? 1.5f : 1f),
                armR = swing * armSwing * (angry ? 1.5f : 1f),
                lean = walkAmount * (angry ? 11f : 4f),
                roll = Mathf.Cos(phase) * 1.5f * walkAmount
            };
            if (angry) p.headPitch = 8f * walkAmount;
            return p;
        }

        private void Idle(ref Pose p, float amount, float dt)
        {
            bool waiting = customer.State == CustomerState.Waiting;
            float hurry = waiting ? Mathf.InverseLerp(hurryBelow, 0.1f, customer.Patience) : 0f;
            p.roll += Mathf.Sin(Time.time * 0.9f + seed) * 1.6f * amount;

            // 두리번거리기 (급할수록 자주)
            nextLook -= dt * (1f + hurry);
            if (nextLook <= 0f)
            {
                nextLook = Random.Range(1.6f, 4f);
                lookTarget = Random.value < 0.45f
                    ? new Vector2(Random.Range(-8f, 8f), Random.Range(6f, 14f)) // 틀·사장님 쪽
                    : new Vector2(Random.Range(-lookYaw, lookYaw), Random.Range(-6f, 6f));
            }
            Vector2 look = waiting ? lookTarget : Vector2.zero;
            lookNow = Vector2.Lerp(lookNow, look, 1f - Mathf.Exp(-6f * dt));
            p.headYaw += lookNow.x;
            p.headPitch += lookNow.y;

            // 발 구르기
            if (hurry > 0f)
            {
                p.legR += Mathf.Max(0f, Mathf.Sin(Time.time * 13f)) * 14f * amount;
                p.inL -= 12f * hurry * amount;
                p.inR -= 12f * hurry * amount;
                p.headRoll += Mathf.Sin(Time.time * 3.1f + seed) * 5f * hurry * amount;
            }

            // 가끔 하는 몸짓
            if (!waiting) return;
            if (gesture == Gesture.None)
            {
                nextGesture -= dt;
                if (nextGesture > 0f || serveTime >= 0f || rejectTime >= 0f) return;
                nextGesture = Random.Range(4f, 9f);
                gesture = Random.value < 0.6f ? Gesture.RubHands : Gesture.Peek;
                gestureLength = gesture == Gesture.RubHands ? 2.2f : 1.7f;
                gestureTime = 0f;
            }
            gestureTime += dt;
            float k = Envelope(gestureTime / gestureLength, 0.2f) * amount;
            if (gesture == Gesture.RubHands)
            {
                // 두 손을 앞에 모아 비비기
                float rub = Mathf.Sin(gestureTime * 16f) * 6f;
                p.armL = Mathf.Lerp(p.armL, 62f + rub, k);
                p.armR = Mathf.Lerp(p.armR, 62f - rub, k);
                p.inL += 42f * k;
                p.inR += 42f * k;
                p.headPitch += 5f * k;
            }
            else
            {
                // 까치발로 틀 들여다보기
                p.lean += 12f * k;
                p.headPitch += 10f * k;
                p.lift += 0.04f * k;
            }
            if (gestureTime >= gestureLength) gesture = Gesture.None;
        }

        private void React(ref Pose p, float dt)
        {
            if (serveTime >= 0f)
            {
                serveTime += dt;
                float k = Envelope(serveTime / 0.75f, 0.25f);
                p.armR = Mathf.Lerp(p.armR, 82f, k);
                p.lean += 7f * k;
                p.headPitch += Mathf.Max(0f, Mathf.Sin(serveTime / 0.75f * Mathf.PI * 2f)) * 14f;
                if (serveTime >= 0.75f) serveTime = -1f;
            }
            else if (heldBread != null && heldBread.gameObject.activeSelf)
            {
                // 받은 붕어빵은 들고 있음. 기분 좋게 가는 길에는 입 가까이
                bool eating = customer.State == CustomerState.Leaving && IsHappy && leaveTime > reactSeconds;
                eatAmount = Mathf.MoveTowards(eatAmount, eating ? 1f : 0f, dt * 3f);
                p.armR = Mathf.Lerp(55f, 112f + Mathf.Sin(Time.time * 7f) * 5f, eatAmount);
                p.inR += 36f * eatAmount;
                p.headPitch += 6f * eatAmount;
            }

            if (rejectTime >= 0f)
            {
                rejectTime += dt;
                p.headYaw = Mathf.Sin(rejectTime * 17f) * 24f * Envelope(rejectTime / 0.9f, 0.15f);
                p.lean -= 5f * Envelope(rejectTime / 0.9f, 0.15f);
                if (rejectTime >= 0.9f) rejectTime = -1f;
            }

            if (leaveTime < 0f || leaveTime >= reactSeconds) return;
            float r = Envelope(leaveTime / reactSeconds, 0.2f);
            if (IsHappy)
            {
                // 왼손 흔들기
                p.armL = Mathf.Lerp(p.armL, 160f, r);
                p.inL -= (14f + Mathf.Sin(leaveTime * 20f) * 14f) * r;
                p.lift += 0.03f * Mathf.Abs(Mathf.Sin(leaveTime * 12f)) * r;
            }
            else
            {
                // 양팔을 내리치며 발 구르기
                float stomp = Mathf.Sin(leaveTime * 18f);
                p.legL += Mathf.Max(0f, stomp) * 28f * r;
                p.legR += Mathf.Max(0f, -stomp) * 28f * r;
                p.armL += (35f + stomp * 18f) * r;
                p.armR += (35f - stomp * 18f) * r;
                p.headYaw = Mathf.Sin(leaveTime * 16f) * 18f * r;
            }
        }

        private float Hop(float dt)
        {
            if (hopTime < 0f) return 0f;
            hopTime += dt;
            float k = Mathf.Clamp01(hopTime / Mathf.Max(0.01f, hopSeconds));
            if (k >= 1f) hopTime = -1f;
            return hopHeight * Mathf.Abs(Mathf.Sin(k * Mathf.PI * hopCount));
        }

        private void Blink(float dt)
        {
            blinkAt -= dt;
            const float close = 0.13f;
            if (blinkAt < -close) blinkAt = Random.Range(1.5f, 4.5f);
            eyes.localScale = new Vector3(1f, blinkAt < 0f ? 0.12f : 1f, 1f);
        }

        // 0 → 1 → 0 (양 끝 edge 비율만큼 부드럽게)
        private static float Envelope(float t, float edge) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / edge)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) / edge));
    }
}
