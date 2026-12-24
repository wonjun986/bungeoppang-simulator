using UnityEngine;
using UnityEngine.EventSystems;

namespace BungeoppangSim.Core
{
    /// <summary>마우스를 올리면 살짝 커지는 버튼 효과 (타이틀 버튼). 게임 시간과 상관없이 움직임</summary>
    public class UIHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("마우스를 올렸을 때 크기 배율")]
        public float hoverScale = 1.05f;
        [Tooltip("커지고 작아지는 빠르기")]
        public float speed = 14f;

        private bool over;

        public void OnPointerEnter(PointerEventData eventData) => over = true;
        public void OnPointerExit(PointerEventData eventData) => over = false;

        private void OnDisable()
        {
            over = false;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float target = over ? hoverScale : 1f;
            float k = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
            float scale = Mathf.Lerp(transform.localScale.x, target, k);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
