using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 데려온 고양이 모습. CatFriend의 getter만 읽음. 털 색은 가판대에 오는 고양이와 같음.
    /// 걸을 때 깡충깡충, 앉아 있을 때 꼬리 살랑·고개 갸웃, 잘 때 웅크리고 숨쉬기. 일어나고 누울 때 살짝 눌렸다 펴짐
    /// </summary>
    public class CatFriendView : MonoBehaviour
    {
        [SerializeField] private CatFriend friend;
        [SerializeField] private StreetCatView street;
        [Tooltip("앉은 모델 (걸을 때도 씀)")]
        [SerializeField] private Transform sitting;
        [SerializeField] private Transform head;
        [SerializeField] private Transform tail;
        [Tooltip("웅크리고 자는 모델")]
        [SerializeField] private Transform curled;
        [SerializeField] private Renderer[] furRenderers;
        [SerializeField] private Renderer[] markRenderers;
        [SerializeField] private float hopHeight = 0.13f;
        [SerializeField] private float turnSpeed = 420f;

        private CatFriendState lastState = CatFriendState.Hidden;
        private float stateTime;
        private float hop;
        private Vector3 sittingScale, curledScale;

        private void Awake()
        {
            sittingScale = sitting.localScale;
            curledScale = curled.localScale;
            sitting.gameObject.SetActive(false);
            curled.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            CatFriendState state = friend.State;
            if (state != lastState)
            {
                if (lastState == CatFriendState.Hidden)
                {
                    street.Paint(furRenderers, markRenderers);
                    sitting.rotation = Look;
                }
                sitting.gameObject.SetActive(state == CatFriendState.Walking || state == CatFriendState.Awake);
                curled.gameObject.SetActive(state == CatFriendState.Asleep);
                lastState = state;
                stateTime = 0f;
            }
            if (state == CatFriendState.Hidden) return;
            stateTime += Time.deltaTime;
            float t = Time.time;
            float pop = 1f - 0.35f * Mathf.Exp(-stateTime * 9f) * Mathf.Cos(stateTime * 22f);

            if (state == CatFriendState.Asleep)
            {
                float breath = 1f + 0.05f * Mathf.Sin(t * 1.9f);
                curled.localScale = new Vector3(curledScale.x, curledScale.y * breath * pop, curledScale.z);
                return;
            }

            sitting.rotation = Quaternion.RotateTowards(sitting.rotation, Look, turnSpeed * Time.deltaTime);
            hop = friend.IsMoving ? hop + Time.deltaTime * 10f : Mathf.MoveTowards(hop % Mathf.PI, 0f, Time.deltaTime * 10f);
            sitting.localPosition = Vector3.up * (hopHeight * Mathf.Abs(Mathf.Sin(hop)));
            sitting.localScale = new Vector3(sittingScale.x, sittingScale.y * pop, sittingScale.z);
            tail.localEulerAngles = new Vector3(0f, 14f * Mathf.Sin(t * 3.4f), 6f * Mathf.Sin(t * 1.7f));
            head.localEulerAngles = friend.IsMoving ? Vector3.zero : new Vector3(8f, 6f * Mathf.Sin(t * 0.9f), 9f * Mathf.Sin(t * 1.5f)); // 올려다봄
        }

        // 모델은 얼굴이 -Z
        private Quaternion Look => Quaternion.LookRotation(-friend.Facing);
    }
}
