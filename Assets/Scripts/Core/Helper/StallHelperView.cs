using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 조수 모습과 움직임 (코드로 관절을 돌림). StallHelper·HelperAdvice의 getter와 이벤트만 읽음.
    /// 서 있을 때는 사장님(카메라)을 보고, 걸을 때 팔다리를 흔들고, 돈을 집을 때 손을 뻗고, 말할 때 손을 들고, 신나면 만세.
    /// 관절: 팔·다리는 아래로 늘어진 모양이 0도, X축 +가 앞(-Z)으로 듦 (CustomerMotion과 같음).
    /// </summary>
    public class StallHelperView : MonoBehaviour
    {
        [SerializeField] private StallHelper helper;
        [SerializeField] private HelperAdvice advice;
        [Header("관절")]
        [Tooltip("움직이는 모델 전체 (발이 y 0)")]
        [SerializeField] private Transform model;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform eyes;
        [SerializeField] private Transform armL;
        [SerializeField] private Transform armR;
        [SerializeField] private Transform legL;
        [SerializeField] private Transform legR;

        [Header("움직임")]
        [SerializeField] private float stepLength = 0.46f;
        [SerializeField] private float legSwing = 34f;
        [SerializeField] private float armSwing = 30f;
        [SerializeField] private float walkBob = 0.04f;
        [Tooltip("서 있을 때 사장님 쪽으로 몸을 돌리는 범위 (도)")]
        [SerializeField] private Vector2 idleYaw = new Vector2(20f, 80f);
        [SerializeField] private float maxHeadYaw = 55f;
        [SerializeField] private float cheerSeconds = 0.9f;
        [SerializeField] private float talkSeconds = 1.3f;

        private Transform cam;
        private Vector3 lastPos;
        private float walked;
        private float walkAmount;
        private float yaw;
        private float headYaw, headPitch;
        private float reach;
        private float talkTime = -1f;
        private float cheerTime = -1f;
        private bool pointing; // 급한 말: 손을 더 크게 흔듦
        private float blinkAt = 2f;
        private float armZ;

        private void Awake()
        {
            armZ = Mathf.Abs(Mathf.DeltaAngle(0f, armL.localEulerAngles.z));
            yaw = idleYaw.x;
            if (helper.Settings != null && !helper.Settings.helperEnabled) model.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (advice == null) return;
            advice.Said += OnSaid;
            advice.Cheered += OnCheered;
        }

        private void OnDisable()
        {
            if (advice == null) return;
            advice.Said -= OnSaid;
            advice.Cheered -= OnCheered;
        }

        private void Start() => lastPos = helper.Position;

        private void OnSaid(string text, bool urgent)
        {
            talkTime = 0f;
            pointing = urgent;
        }

        private void OnCheered() => cheerTime = 0f;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !model.gameObject.activeSelf) return; // 일시정지
            if (cam == null && Camera.main != null) cam = Camera.main.transform;

            // 1. 있는 곳과 보는 방향
            Vector3 pos = helper.Position;
            Vector3 move = pos - lastPos;
            lastPos = pos;
            walked += move.magnitude;
            walkAmount = Mathf.MoveTowards(walkAmount, Mathf.Clamp01(move.magnitude / dt / 1.5f), dt * 7f);
            float toCam = cam != null ? YawOf(cam.position - pos) : idleYaw.x;
            float want = move.sqrMagnitude > 1e-7f ? YawOf(move)
                : helper.State == HelperState.Picking ? 0f // 가판대를 봄
                : Mathf.Clamp(Mathf.DeltaAngle(0f, toCam), idleYaw.x, idleYaw.y);
            yaw = Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-12f * dt));

            // 2. 자세
            float still = 1f - walkAmount;
            float phase = walked / stepLength * Mathf.PI;
            float swing = Mathf.Sin(phase) * walkAmount;
            float aL = -swing * armSwing, aR = swing * armSwing, inL = 0f, inR = 0f, lift = 0f;
            float lean = 5f * walkAmount, roll = Mathf.Cos(phase) * 2f * walkAmount + Mathf.Sin(Time.time * 1.1f) * 1.8f * still;

            reach = Mathf.MoveTowards(reach, helper.State == HelperState.Picking ? 1f : 0f, dt * 7f);
            aL = Mathf.Lerp(aL, 98f, reach);
            aR = Mathf.Lerp(aR, 98f, reach);
            inL += 10f * reach;
            inR += 10f * reach;
            lean += 9f * reach;

            if (talkTime >= 0f)
            {
                talkTime += dt;
                float k = Envelope(talkTime / talkSeconds, 0.18f);
                aR = Mathf.Lerp(aR, pointing ? 165f : 120f, k);
                inR -= (pointing ? 16f + Mathf.Sin(talkTime * 18f) * 16f : 8f) * k;
                if (talkTime >= talkSeconds) talkTime = -1f;
            }
            if (cheerTime >= 0f)
            {
                cheerTime += dt;
                float k = Envelope(cheerTime / cheerSeconds, 0.2f);
                aL = Mathf.Lerp(aL, 168f, k);
                aR = Mathf.Lerp(aR, 168f, k);
                inL -= 14f * k;
                inR -= 14f * k;
                lift = 0.09f * Mathf.Abs(Mathf.Sin(cheerTime / cheerSeconds * Mathf.PI * 3f)) * k;
                if (cheerTime >= cheerSeconds) cheerTime = -1f;
            }

            // 사장님 보기 (걸을 때는 앞, 집을 때는 돈)
            float lookYaw = 0f, lookPitch = 0f;
            if (helper.State == HelperState.Picking) lookPitch = 14f;
            else if (cam != null)
            {
                float amount = still;
                lookYaw = Mathf.Clamp(Mathf.DeltaAngle(yaw, toCam), -maxHeadYaw, maxHeadYaw) * amount;
                Vector3 d = cam.position - head.position;
                lookPitch = -Mathf.Clamp(Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -10f, 25f) * amount;
            }
            float ease = 1f - Mathf.Exp(-8f * dt);
            headYaw = Mathf.Lerp(headYaw, lookYaw, ease);
            headPitch = Mathf.Lerp(headPitch, lookPitch, ease);
            float nod = talkTime >= 0f ? Mathf.Sin(talkTime * 9f) * 4f : 0f;

            // 3. 넣기
            float bob = walkBob * Mathf.Abs(Mathf.Cos(phase)) * walkAmount;
            model.SetPositionAndRotation(pos + Vector3.up * (bob + lift), Quaternion.Euler(0f, yaw, 0f));
            torso.localScale = new Vector3(1f, 1f + 0.012f * Mathf.Sin(Time.time * 2.6f), 1f);
            torso.localRotation = Quaternion.Euler(-lean, 0f, roll);
            head.localRotation = Quaternion.Euler(-(headPitch + nod), headYaw, Mathf.Sin(Time.time * 0.8f) * 3f * still);
            armL.localRotation = Quaternion.Euler(aL, 0f, -armZ + inL);
            armR.localRotation = Quaternion.Euler(aR, 0f, armZ - inR);
            legL.localRotation = Quaternion.Euler(swing * legSwing, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-swing * legSwing, 0f, 0f);

            blinkAt -= dt;
            if (blinkAt < -0.13f) blinkAt = Random.Range(1.5f, 4.5f);
            eyes.localScale = new Vector3(1f, blinkAt < 0f ? 0.12f : 1f, 1f);
        }

        // 모델 앞이 -Z라서 반대로
        private static float YawOf(Vector3 dir) => Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;

        // 0 → 1 → 0 (양 끝 edge 비율만큼 부드럽게)
        private static float Envelope(float t, float edge) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / edge)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) / edge));
    }
}
