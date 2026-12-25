using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>자동 기계의 움직임: 반죽 줄기, 뒤집개, 집게, 표시등. AutoMachine의 상태만 읽음. 모델은 MachineBuilder가 만듦</summary>
    public class AutoMachineView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private AutoMachine machine;
        [Tooltip("붓는 동안 보이는 반죽 줄기")]
        [SerializeField] private GameObject stream;
        [Tooltip("뒤집개 회전 축 (Z로 돎)")]
        [SerializeField] private Transform flipper;
        [SerializeField] private float flipperRest = 75f;
        [SerializeField] private float flipperDown = -18f;
        [SerializeField] private float flipSeconds = 0.5f;
        [Tooltip("집게. 레일에 매달려 붕어빵을 따라감")]
        [SerializeField] private Transform claw;
        [Tooltip("집게에서 레일까지 줄 (집게 아래, 길이 1)")]
        [SerializeField] private Transform rope;
        [SerializeField] private Vector3 clawRest = new Vector3(-1.25f, 0.95f, 0f);
        [SerializeField] private float railY = 1.12f;
        [Tooltip("붕어빵 가운데에서 집게까지 높이")]
        [SerializeField] private float gripHeight = 0.09f;
        [Tooltip("표시등: 일하는 중 = 초록, 속을 기다리는 중 = 주황 깜빡임")]
        [SerializeField] private Renderer lamp;
        [SerializeField] private Color working = new Color(0.35f, 0.9f, 0.4f);
        [SerializeField] private Color waiting = new Color(1f, 0.55f, 0.1f);

        private MaterialPropertyBlock block;
        private float flipTimer = 10f;

        private void OnEnable()
        {
            block = new MaterialPropertyBlock();
            if (machine != null) machine.Flipped += OnFlipped;
        }

        private void OnDisable()
        {
            if (machine != null) machine.Flipped -= OnFlipped;
        }

        private void OnFlipped() => flipTimer = 0f;

        private void LateUpdate()
        {
            if (machine == null || machine.Level == 0) return;
            if (stream.activeSelf != machine.IsPouring) stream.SetActive(machine.IsPouring);

            flipTimer += Time.deltaTime;
            float swing = Mathf.Sin(Mathf.Clamp01(flipTimer / Mathf.Max(0.05f, flipSeconds)) * Mathf.PI);
            flipper.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(flipperRest, flipperDown, swing));

            Bungeoppang carried = machine.CarryingToWarmer ? machine.Carried : null;
            Vector3 want = carried != null ? transform.InverseTransformPoint(carried.transform.position) + Vector3.up * gripHeight : clawRest;
            claw.localPosition = carried != null ? want : Vector3.MoveTowards(claw.localPosition, want, 2.5f * Time.deltaTime);
            rope.localScale = new Vector3(1f, Mathf.Max(0.01f, railY - claw.localPosition.y), 1f);

            float blink = machine.NeedsFilling ? 0.55f + 0.45f * Mathf.Sin(Time.time * 6f) : 1f;
            Color c = (machine.NeedsFilling ? waiting : working) * blink;
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionId, c);
            lamp.SetPropertyBlock(block);
        }
    }
}
