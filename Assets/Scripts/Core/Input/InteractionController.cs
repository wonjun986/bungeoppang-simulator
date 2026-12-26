using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 마우스 입력 → Raycast로 대상 판정 → Mold/ToolStation/Bungeoppang 처리. 씬에 하나만 둠.
    /// 1인칭 카메라(FirstPersonCamera)가 커서를 고정하면 화면 가운데(조준점)를 대상으로 함.
    /// - 통 클릭: 도구 선택 (반죽 / 팥 / 슈크림)
    /// - 반죽 도구로 틀 꾹 누르기: 반죽 붓기 (떼면 멈춤)
    /// - 속 도구로 틀 클릭: 속 넣기
    /// - 굽는 틀 클릭: 뒤집기 / 굽는 틀에서 드래그: 꺼내서 바로 들고 이동
    /// - 붕어빵 드래그: 보온통·손님(IBungeoppangReceiver)에 놓으면 들어감, 빈 곳이면 가판대 위에 놓임 (붕어빵이 있는 자리면 위에 쌓임).
    ///   대상이 거부하거나(틀린 속, 꽉 참) 가판대 밖에 놓으면 집었던 곳(보온통이면 보온통)으로 돌아감.
    ///   가판대를 볼 때는 조준한 자리 위에, 손님이나 옆·뒤를 볼 때는 손에 든 것처럼 눈앞에 보임
    /// - 돈 클릭: 돈통으로 날아감
    /// - 누르는 곳(ClickSpot: 집 문·이불) 클릭: 가까이 있을 때만. SpotsOnly면 이것만 반응 (집에 가는 길·집 안)
    /// </summary>
    public class InteractionController : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [Tooltip("있으면 커서가 고정됐을 때만 조작하고, 조준점(화면 가운데)을 대상으로 함")]
        [SerializeField] private FirstPersonCamera look;
        [SerializeField] private LayerMask interactableLayers = ~0;
        [SerializeField] private float maxRayDistance = 100f;
        [Tooltip("누른 채 마우스를 이 픽셀 이상 움직이면 클릭이 아니라 드래그(꺼내기)")]
        [SerializeField] private float dragThresholdPixels = 20f; // 마우스 빠르기 1배 기준 (고개가 돌아간 각도로는 늘 같게)
        [Tooltip("이 시간(초)보다 짧게 눌렀다 떼면 고개를 돌리는 중이어도 클릭 (뒤집으려다 꺼내지 않게)")]
        [SerializeField] private float clickSeconds = 0.12f;
        [Tooltip("거스름돈 미니게임 (없으면 지폐로 낸 돈도 바로 돈통으로)")]
        [SerializeField] private ChangeMaker changeMaker;

        [Header("붕어빵 드래그")]
        [Tooltip("가판대 윗면 높이 (월드 Y). 빈 곳에 놓으면 이 높이에 놓임 (붕어빵 중심 높이)")]
        [SerializeField] private float counterHeight = 0.1f;
        [Tooltip("들고 있을 때 가판대보다 띄우는 높이")]
        [SerializeField] private float holdLift = 0.4f;
        [Tooltip("붕어빵을 놓을 수 있는 가판대 크기의 절반 (x, z). 가판대 가운데 = 0")]
        [SerializeField] private Vector2 counterHalfSize = new Vector2(4.4f, 1.1f);
        [Tooltip("옆이나 뒤를 볼 때 눈앞에 들고 있는 거리 (m)")]
        [SerializeField] private float handReach = 2.4f;
        [Tooltip("눈앞에 들 때 조준점보다 아래로 내리는 만큼 (m, 조준한 손님이 보이게)")]
        [SerializeField] private float handDrop = 0.35f;
        [Tooltip("조준한 손님·고양이보다 이만큼 앞에 듦 (m)")]
        [SerializeField] private float handGap = 0.5f;
        [Tooltip("가판대 위 ↔ 눈앞으로 옮겨 가는 빠르기 (클수록 빠름)")]
        [SerializeField] private float handSmoothing = 18f;

        private Mold pouringMold;
        private Mold pressedMold;
        // 누른 뒤 마우스가 움직인 양 (커서가 고정돼도 쓸 수 있게 위치 대신 이동량)
        private Vector2 pressMove;
        private float pressTime;

        private Bungeoppang held;
        private Collider[] heldColliders;
        // 놓을 대상이 거부하면 돌아갈 곳
        private Vector3 pickupPosition;
        private Warmer pickupWarmer;
        // 들고 있는 자리: 가판대 위인지, 눈앞이면 얼마나 멀리, 자리를 바꾼 직후 남은 차이 (부드럽게 줄어듦)
        private bool heldOverCounter;
        private float handDistance;
        private Vector3 heldOffset;

        public HandTool CurrentTool { get; private set; } = HandTool.None;
        /// <summary>false면 마우스 입력을 무시 (영업 시간이 아닐 때, DayManager가 끔)</summary>
        public bool InputEnabled { get; set; } = true;
        /// <summary>true면 누르는 곳(ClickSpot)만 반응하고 틀·통·돈 등은 무시 (집에 가는 길·집 안, HomeTrip이 켜고 끔)</summary>
        public bool SpotsOnly { get; set; }
        public Bungeoppang Held => held;
        /// <summary>거스름돈 미니게임 (없으면 null)</summary>
        public ChangeMaker ChangeMaker => changeMaker;
        public bool IsDragging => held != null;
        /// <summary>
        /// 지금 조준점(커서) 아래에서 클릭·놓기로 무언가 할 수 있는 대상. 없으면 null.
        /// (통, 돈, 붕어빵, 지금 도구로 쓸 수 있는 틀 / 들고 있을 땐 보온통·손님)
        /// </summary>
        public Component AimTarget { get; private set; }
        public bool IsAimingAtTarget => AimTarget != null;

        public event Action<HandTool> ToolChanged;
        public event Action<Bungeoppang> DragStarted;
        /// <summary>(붕어빵, 받은 대상 또는 null = 가판대 위에 놓임)</summary>
        public event Action<Bungeoppang, IBungeoppangReceiver> DragEnded;
        /// <summary>조준 대상이 바뀜 (null = 대상 없음)</summary>
        public event Action<Component> AimTargetChanged;

        private void Awake()
        {
            if (cam == null) cam = Camera.main;
            if (look == null && cam != null) look = cam.GetComponent<FirstPersonCamera>();
        }

        private void OnDisable()
        {
            CancelInteraction();
        }

        /// <summary>붓기·누르기·드래그 중인 조작을 끝냄 (들고 있던 붕어빵은 가판대 위에 놓이고, 가판대 밖이었으면 집었던 곳으로)</summary>
        public void CancelInteraction()
        {
            if (pouringMold != null) pouringMold.EndPour();
            pouringMold = null;
            pressedMold = null;
            if (held != null)
            {
                Bungeoppang b = held;
                IBungeoppangReceiver receiver = null;
                if (heldOverCounter && IsOverCounter(b.transform.position)) PlaceOnCounter(b.transform.position);
                else receiver = PutBack();
                pickupWarmer = null;
                b.NotifyDropped();
                DragEnded?.Invoke(b, receiver);
            }
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (!InputEnabled || mouse == null || cam == null)
            {
                SetAimTarget(null);
                return;
            }

            Vector2 pos;
            if (look != null)
            {
                // 커서가 풀려 있으면(Esc) 조작 안 함. 다시 고정하려고 누른 클릭도 무시
                if (!look.CursorLocked)
                {
                    if (held != null || pouringMold != null || pressedMold != null) CancelInteraction();
                    SetAimTarget(null);
                    return;
                }
                pos = look.AimScreenPosition;
            }
            else pos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame && (look == null || look.LockedFrame != Time.frameCount))
            {
                pressMove = Vector2.zero;
                pressTime = Time.unscaledTime;
                OnPress(pos);
            }
            if (mouse.leftButton.isPressed) pressMove += mouse.delta.ReadValue() * (look != null ? look.LookSpeed : 1f);

            if (pressedMold != null && mouse.leftButton.isPressed &&
                pressMove.magnitude >= dragThresholdPixels && Time.unscaledTime - pressTime >= clickSeconds)
            {
                Bungeoppang b = pressedMold.TakeOut();
                pressedMold = null;
                if (b != null) StartDrag(b, null);
            }

            if (held != null) UpdateHeld(pos);

            if (mouse.leftButton.wasReleasedThisFrame) OnRelease(pos);

            SetAimTarget(FindAimTarget(pos));
        }

        // OnPress·Drop과 같은 기준으로 "지금 누르면/놓으면 반응하는 대상"을 찾음
        private Component FindAimTarget(Vector2 screenPos)
        {
            if (!TryRaycast(screenPos, out RaycastHit hit)) return null;
            Collider col = hit.collider;

            if (held != null)
                return col.GetComponentInParent<IBungeoppangReceiver>() as Component;

            var spot = col.GetComponentInParent<ClickSpot>();
            if (spot != null) return spot.CanClickFrom(hit.distance) ? spot : null;
            if (SpotsOnly) return null;

            var station = col.GetComponentInParent<ToolStation>();
            if (station != null) return station;

            // 거스름돈 접시: 거스름돈을 주는 중에만
            var coin = col.GetComponentInParent<ChangeCoin>();
            if (coin != null) return changeMaker != null && changeMaker.IsActive ? coin : null;

            var money = col.GetComponentInParent<Money>();
            if (money != null) return money.IsCollecting ? null : money;

            var bungeoppang = col.GetComponentInParent<Bungeoppang>();
            if (bungeoppang != null) return bungeoppang;

            var mold = col.GetComponentInParent<Mold>();
            if (mold == null || !mold.enabled) return null;
            if (mold == pouringMold) return mold;
            bool usable = (CurrentTool == HandTool.Batter && mold.CanPour) ||
                          (CurrentTool.ToFilling() != FillingType.None && mold.CanAddFilling) ||
                          mold.CanFlip;
            return usable ? mold : null;
        }

        private void SetAimTarget(Component target)
        {
            if (AimTarget == target) return;
            AimTarget = target;
            AimTargetChanged?.Invoke(target);
        }

        public void SetTool(HandTool tool)
        {
            if (CurrentTool == tool) return;
            CurrentTool = tool;
            ToolChanged?.Invoke(tool);
        }

        private void OnPress(Vector2 screenPos)
        {
            if (!TryRaycast(screenPos, out RaycastHit hit)) return;

            var spot = hit.collider.GetComponentInParent<ClickSpot>();
            if (spot != null)
            {
                if (spot.CanClickFrom(hit.distance)) spot.Click();
                return;
            }
            if (SpotsOnly) return;

            var station = hit.collider.GetComponentInParent<ToolStation>();
            if (station != null)
            {
                SetTool(station.Tool);
                return;
            }

            var coin = hit.collider.GetComponentInParent<ChangeCoin>();
            if (coin != null)
            {
                if (changeMaker != null) changeMaker.Give(coin.Value);
                return;
            }

            var money = hit.collider.GetComponentInParent<Money>();
            if (money != null)
            {
                // 지폐로 낸 돈: 거스름돈부터 (다른 손님 것을 하는 중이면 그것부터)
                if (money.NeedsChange && changeMaker != null && changeMaker.enabled)
                {
                    if (!changeMaker.IsActive) changeMaker.Begin(money);
                    return;
                }
                money.Collect();
                return;
            }

            var bungeoppang = hit.collider.GetComponentInParent<Bungeoppang>();
            if (bungeoppang != null)
            {
                Warmer from = bungeoppang.Warmer;
                if (from != null) from.Remove(bungeoppang);
                StartDrag(bungeoppang, from);
                return;
            }

            var mold = hit.collider.GetComponentInParent<Mold>();
            if (mold == null) return;

            if (CurrentTool == HandTool.Batter && mold.CanPour)
            {
                if (mold.BeginPour()) pouringMold = mold;
            }
            else if (CurrentTool.ToFilling() != FillingType.None && mold.CanAddFilling)
            {
                mold.AddFilling(CurrentTool.ToFilling());
            }
            else if (mold.CanFlip)
            {
                pressedMold = mold;
            }
        }

        private void OnRelease(Vector2 screenPos)
        {
            if (pouringMold != null)
            {
                pouringMold.EndPour();
                pouringMold = null;
            }

            if (pressedMold != null)
            {
                // 드래그 없이 뗌 = 클릭 → 뒤집기
                pressedMold.Flip();
                pressedMold = null;
            }

            if (held != null) Drop(screenPos);
        }

        // ---- 드래그 ----
        private void StartDrag(Bungeoppang b, Warmer from)
        {
            held = b;
            pickupPosition = b.transform.position;
            pickupWarmer = from;
            // 들고 있는 동안은 Raycast에 안 걸리게 (놓을 대상 판정용)
            heldColliders = b.GetComponentsInChildren<Collider>();
            SetHeldColliders(false);
            heldOverCounter = true;
            heldOffset = Vector3.zero;
            // 가판대에 쌓인 것 중 하나를 빼면 그 위의 붕어빵이 내려앉음
            if (from == null) CounterStack.Settle(b, CounterStack.BoundsOf(b), counterHeight);
            b.NotifyPickedUp();
            DragStarted?.Invoke(b);
        }

        /// <summary>들고 있는 붕어빵 자리: 가판대를 보면 조준한 곳 위, 손님이나 옆·뒤를 보면 눈앞</summary>
        private void UpdateHeld(Vector2 screenPos)
        {
            float t = 1f - Mathf.Exp(-handSmoothing * Time.unscaledDeltaTime);
            bool over = TryGetCounterPoint(screenPos, out Vector3 at) && IsOverCounter(at);
            if (over)
            {
                // 쌓인 붕어빵 위를 지날 때는 그 위로 띄움
                at.y = CounterStack.RestY(held, at, counterHeight) + holdLift;
            }
            else
            {
                Ray ray = cam.ScreenPointToRay(screenPos);
                float want = ReachAlong(ray);
                if (TryRaycast(screenPos, out RaycastHit hit)) want = Mathf.Min(want, hit.distance - handGap);
                want = Mathf.Max(want, 1f);
                handDistance = heldOverCounter ? want : Mathf.Lerp(handDistance, want, t);
                at = ray.GetPoint(handDistance) - cam.transform.up * handDrop;
            }

            if (over != heldOverCounter)
            {
                heldOverCounter = over;
                heldOffset = held.transform.position - at; // 튀지 않고 옮겨 가게
            }
            heldOffset *= 1f - t;
            held.transform.position = at + heldOffset;
        }

        /// <summary>눈앞에 들 거리: 가판대 너머를 보면 가판대 앞 끝까지, 옆이나 뒤를 보면 handReach</summary>
        private float ReachAlong(Ray ray)
        {
            // 위에서 본 가판대 네모를 조준 방향이 지나 나가는 곳
            float enter = 0f, exit = float.MaxValue;
            for (int i = 0; i < 2; i++)
            {
                float o = i == 0 ? ray.origin.x : ray.origin.z, d = i == 0 ? ray.direction.x : ray.direction.z, half = i == 0 ? counterHalfSize.x : counterHalfSize.y;
                if (Mathf.Abs(d) < 0.0001f)
                {
                    if (Mathf.Abs(o) > half) return handReach;
                    continue;
                }
                float a = (-half - o) / d, b = (half - o) / d;
                enter = Mathf.Max(enter, Mathf.Min(a, b));
                exit = Mathf.Min(exit, Mathf.Max(a, b));
            }
            return exit > enter && exit < float.MaxValue ? Mathf.Max(exit, handReach) : handReach;
        }

        private bool IsOverCounter(Vector3 p) => Mathf.Abs(p.x) <= counterHalfSize.x && Mathf.Abs(p.z) <= counterHalfSize.y;

        /// <summary>집었던 곳으로 돌려놓기. 보온통에 다시 들어가면 그 보온통, 가판대 위면 null</summary>
        private IBungeoppangReceiver PutBack()
        {
            if (pickupWarmer != null && pickupWarmer.TryReceive(held))
            {
                ReleaseHeld();
                return pickupWarmer;
            }
            PlaceOnCounter(pickupPosition);
            return null;
        }

        private void Drop(Vector2 screenPos)
        {
            Bungeoppang b = held;
            IBungeoppangReceiver receiver = null;
            bool rejected = false;

            if (TryRaycast(screenPos, out RaycastHit hit))
            {
                var target = hit.collider.GetComponentInParent<IBungeoppangReceiver>();
                rejected = target != null && !target.TryReceive(b);
                if (target != null && !rejected) receiver = target;
            }

            if (receiver != null) ReleaseHeld();
            else if (!rejected && TryGetCounterPoint(screenPos, out Vector3 point) && IsOverCounter(point)) PlaceOnCounter(point);
            else receiver = PutBack(); // 거부됨 (틀린 속, 꽉 찬 보온통 등) 또는 가판대 밖

            pickupWarmer = null;
            b.NotifyDropped();
            DragEnded?.Invoke(b, receiver);
        }

        private void PlaceOnCounter(Vector3 point)
        {
            // 이미 붕어빵이 있는 자리면 그 위에 쌓음
            point.y = CounterStack.RestY(held, point, counterHeight);
            held.transform.position = point;
            ReleaseHeld();
        }

        private void ReleaseHeld()
        {
            SetHeldColliders(true);
            held = null;
            heldColliders = null;
        }

        private void SetHeldColliders(bool on)
        {
            if (heldColliders == null) return;
            foreach (Collider c in heldColliders)
            {
                if (c != null) c.enabled = on;
            }
        }

        // ---- 판정 ----
        private bool TryRaycast(Vector2 screenPos, out RaycastHit hit)
        {
            Ray ray = cam.ScreenPointToRay(screenPos);
            return Physics.Raycast(ray, out hit, maxRayDistance, interactableLayers);
        }

        private bool TryGetCounterPoint(Vector2 screenPos, out Vector3 point)
        {
            var plane = new Plane(Vector3.up, new Vector3(0f, counterHeight, 0f));
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (plane.Raycast(ray, out float enter))
            {
                point = ray.GetPoint(enter);
                return true;
            }
            point = default;
            return false;
        }
    }
}
