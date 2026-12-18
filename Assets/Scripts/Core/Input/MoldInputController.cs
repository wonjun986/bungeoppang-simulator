using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 마우스 입력 → Raycast로 대상 판정 → Mold/ToolStation 호출. 씬에 하나만 둠.
    /// - 통 클릭: 도구 선택 (반죽 / 팥 / 슈크림)
    /// - 반죽 도구로 틀 꾹 누르기: 반죽 붓기 (떼면 멈춤)
    /// - 속 도구로 틀 클릭: 속 넣기
    /// - 굽는 틀 클릭: 뒤집기 / 굽는 틀에서 드래그: 꺼내기
    /// </summary>
    public class MoldInputController : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private LayerMask interactableLayers = ~0;
        [SerializeField] private float maxRayDistance = 100f;
        [Tooltip("이 픽셀 이상 움직이면 클릭이 아니라 드래그(꺼내기)")]
        [SerializeField] private float dragThresholdPixels = 20f;

        private Mold pouringMold;
        private Mold pressedMold;
        private Vector2 pressPosition;

        public HandTool CurrentTool { get; private set; } = HandTool.None;
        public event Action<HandTool> ToolChanged;

        private void Awake()
        {
            if (cam == null) cam = Camera.main;
        }

        private void OnDisable()
        {
            if (pouringMold != null) pouringMold.EndPour();
            pouringMold = null;
            pressedMold = null;
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || cam == null) return;

            Vector2 pos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame) OnPress(pos);

            if (pressedMold != null && mouse.leftButton.isPressed &&
                Vector2.Distance(pos, pressPosition) >= dragThresholdPixels)
            {
                pressedMold.TakeOut();
                pressedMold = null;
            }

            if (mouse.leftButton.wasReleasedThisFrame) OnRelease();
        }

        public void SetTool(HandTool tool)
        {
            if (CurrentTool == tool) return;
            CurrentTool = tool;
            ToolChanged?.Invoke(tool);
        }

        private void OnPress(Vector2 screenPos)
        {
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, interactableLayers)) return;

            var station = hit.collider.GetComponentInParent<ToolStation>();
            if (station != null)
            {
                SetTool(station.Tool);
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
                pressPosition = screenPos;
            }
        }

        private void OnRelease()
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
        }
    }
}
