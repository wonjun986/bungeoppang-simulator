using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 데려온 고양이 모습. CatFriend의 getter만 읽음. 털 색은 가판대에 오는 고양이와 같음.
    /// 걸을 때 다리를 번갈아 움직이고 멈추면 앉아서 돌아봄, 앉아 있을 때 꼬리 살랑·고개 갸웃, 잘 때 웅크리고 숨쉬기. 일어나고 누울 때 살짝 눌렸다 펴짐
    /// </summary>
    public class CatFriendView : MonoBehaviour
    {
        [SerializeField] private CatFriend friend;
        [SerializeField] private StreetCatView street;
        [Tooltip("앉은 모델")]
        [SerializeField] private Transform sitting;
        [SerializeField] private Transform head;
        [SerializeField] private Transform tail;
        [Tooltip("걷는 모델 (없으면 앉은 모델이 깡충깡충)")]
        [SerializeField] private Transform walking;
        [SerializeField] private Transform walkHead;
        [SerializeField] private Transform walkTail;
        [Tooltip("다리 관절: 앞 왼쪽, 앞 오른쪽, 뒤 왼쪽, 뒤 오른쪽")]
        [SerializeField] private Transform[] legs = new Transform[0];
        [Tooltip("웅크리고 자는 모델")]
        [SerializeField] private Transform curled;
        [SerializeField] private Renderer[] furRenderers;
        [SerializeField] private Renderer[] markRenderers;
        [SerializeField] private float hopHeight = 0.13f;
        [SerializeField] private float turnSpeed = 420f;
        [Tooltip("발걸음 빠르기 (1초에 몇 라디안) / 다리가 흔들리는 각도")]
        [SerializeField] private Vector2 stride = new Vector2(17f, 34f);
        [Tooltip("멈춘 뒤 앉기까지 (초). 짧게 멈칫할 때마다 앉지 않게")]
        [SerializeField] private float sitDelay = 0.25f;

        private CatFriendState lastState = CatFriendState.Hidden;
        private float poseTime; // 앉거나 일어선 뒤 지난 시간
        private float hop;
        private float walkLeft; // 멈춰도 이만큼은 걷는 자세
        private Vector3 sittingScale, walkingScale, curledScale;

        private void Awake()
        {
            sittingScale = sitting.localScale;
            curledScale = curled.localScale;
            sitting.gameObject.SetActive(false);
            if (walking != null)
            {
                walkingScale = walking.localScale;
                walking.gameObject.SetActive(false);
            }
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
                    walkLeft = 0f;
                }
                curled.gameObject.SetActive(state == CatFriendState.Asleep);
                lastState = state;
                poseTime = 0f;
            }
            walkLeft = friend.IsMoving ? sitDelay : walkLeft - Time.deltaTime;
            bool walks = walking != null && state == CatFriendState.Walking && walkLeft > 0f;
            bool sits = !walks && (state == CatFriendState.Walking || state == CatFriendState.Awake);
            if (sitting.gameObject.activeSelf != sits) SetPose(sitting, sits);
            if (walking != null && walking.gameObject.activeSelf != walks) SetPose(walking, walks);
            if (state == CatFriendState.Hidden) return;
            poseTime += Time.deltaTime;
            float t = Time.time;
            float pop = 1f - 0.35f * Mathf.Exp(-poseTime * 9f) * Mathf.Cos(poseTime * 22f);

            if (state == CatFriendState.Asleep)
            {
                float breath = 1f + 0.05f * Mathf.Sin(t * 1.9f);
                curled.localScale = new Vector3(curledScale.x, curledScale.y * breath * pop, curledScale.z);
                return;
            }

            sitting.rotation = Quaternion.RotateTowards(sitting.rotation, Look, turnSpeed * Time.deltaTime);
            if (walks)
            {
                Stride(t, pop);
                return;
            }
            hop = friend.IsMoving ? hop + Time.deltaTime * 10f : Mathf.MoveTowards(hop % Mathf.PI, 0f, Time.deltaTime * 10f);
            sitting.localPosition = Vector3.up * (hopHeight * Mathf.Abs(Mathf.Sin(hop)));
            sitting.localScale = new Vector3(sittingScale.x, sittingScale.y * pop, sittingScale.z);
            tail.localEulerAngles = new Vector3(0f, 14f * Mathf.Sin(t * 3.4f), 6f * Mathf.Sin(t * 1.7f));
            head.localEulerAngles = friend.IsMoving ? Vector3.zero : new Vector3(8f, 6f * Mathf.Sin(t * 0.9f), 9f * Mathf.Sin(t * 1.5f)); // 올려다봄
        }

        // 대각선 다리끼리 같이 움직임. 발이 바뀔 때마다 몸이 살짝 떴다 내려옴
        private void Stride(float t, float pop)
        {
            float step = t * stride.x;
            walking.rotation = sitting.rotation;
            walking.localPosition = Vector3.up * (0.025f * Mathf.Abs(Mathf.Cos(step)));
            walking.localScale = new Vector3(walkingScale.x, walkingScale.y * Mathf.Lerp(1f, pop, 0.5f), walkingScale.z);
            for (int i = 0; i < legs.Length; i++)
            {
                float side = i == 0 || i == 3 ? 1f : -1f;
                legs[i].localEulerAngles = new Vector3(side * stride.y * Mathf.Sin(step), 0f, 0f);
            }
            walkHead.localEulerAngles = new Vector3(3f * Mathf.Sin(step * 2f), 0f, 0f);
            walkTail.localEulerAngles = new Vector3(6f * Mathf.Sin(step), 0f, 9f * Mathf.Sin(step * 0.5f));
        }

        private void SetPose(Transform pose, bool on)
        {
            pose.gameObject.SetActive(on);
            if (on) poseTime = 0f;
        }

        // 모델은 얼굴이 -Z
        private Quaternion Look => Quaternion.LookRotation(-friend.Facing);
    }
}
