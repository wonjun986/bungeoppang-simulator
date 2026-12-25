using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 장사 끝나고 돌아가는 집 수치. 에셋은 Assets/Data/HomeSettings (Create > Bungeoppang > Home Settings).
    /// 걷는 범위는 집·가구 자리에 맞춘 것 → HomeBuilder에서 자리를 바꾸면 같이 고치기
    /// </summary>
    [CreateAssetMenu(fileName = "HomeSettings", menuName = "Bungeoppang/Home Settings")]
    public class HomeSettings : ScriptableObject
    {
        [Tooltip("끄면 집에 안 가고 마감 → 결과 → 바로 다음 날")]
        public bool homeEnabled = true;

        [Header("집에 가는 길 (가판대 뒤 → 오른쪽 골목 → 집 문)")]
        [Tooltip("칸 좌표는 월드 (x, z). 눈높이는 땅(y -1)에서")]
        public WalkZone street = new WalkZone
        {
            eyeHeight = 1.65f,
            speedScale = 1.3f,
            areas = new[]
            {
                new WalkArea(-4.2f, -5.6f, 4.3f, -1.55f), // 가판대 뒤
                new WalkArea(4.2f, -5.6f, 7.2f, -3.05f),  // 골목 (천막 뒤 기둥 옆으로 돌아서)
            }
        };
        [Tooltip("문·이불을 누를 수 있는 거리 (m)")]
        public float clickDistance = 2.4f;

        [Header("집 안")]
        [Tooltip("칸 좌표는 방 가운데 기준 (x, z). 밥상·이불·서랍장 자리를 비움")]
        public WalkZone room = new WalkZone
        {
            eyeHeight = 1.6f,
            speedScale = 0.85f,
            areas = new[]
            {
                new WalkArea(-2.0f, -2.0f, 2.1f, -0.45f), // 현관 쪽 (트리·TV 자리 비움)
                new WalkArea(0.1f, -0.6f, 0.75f, 2.1f),   // 밥상과 이불 사이
                new WalkArea(-2.0f, -0.6f, -1.65f, 2.1f), // 서랍장과 밥상 사이
                new WalkArea(-2.0f, 1.6f, 0.75f, 2.1f),   // 창문 앞
            }
        };
        [Tooltip("들어왔을 때 서 있는 자리 (방 가운데 기준 x, z)")]
        public Vector2 enterPosition = new Vector2(0.3f, -1.75f);
        [Tooltip("들어왔을 때 보는 방향 (좌우, 아래 각도)")]
        public Vector2 enterLook = new Vector2(0f, 14f);

        [Header("집 꾸미기 (저금 = 목표를 채운 날 매출 합계)")]
        public bool decorEnabled = true;
        public DecorItem[] decorItems =
        {
            new DecorItem("bear", "곰인형", 3000),
            new DecorItem("lights", "꼬마전구", 4000),
            new DecorItem("aquarium", "금붕어 어항", 6000),
            new DecorItem("neon", "붕어빵 네온", 8000),
            new DecorItem("tree", "크리스마스 트리", 10000),
            new DecorItem("tv", "TV", 15000),
        };
        [Tooltip("시연 모드 값 배율 (시연은 목표 매출이 낮아서)")]
        [Range(0.05f, 1f)] public float demoPriceScale = 0.25f;
        [Tooltip("값은 이 단위로 반올림 (원)")]
        [Min(1)] public int priceUnit = 100;
        [Tooltip("살 물건을 누를 수 있는 거리 (m). 방 안 어디서나 눌리게 이불보다 멂")]
        public float decorClickDistance = 5.5f;

        [Header("화면 전환")]
        [Tooltip("어두워지고 밝아지는 시간 (초)")]
        public float fadeSeconds = 0.45f;
        [Tooltip("집에 들어와 방을 둘러볼 틈 (초). 그다음 결과 화면")]
        public float resultDelay = 1f;
        [Tooltip("자는 동안 깜깜한 시간 (초)")]
        public float sleepSeconds = 1.3f;
        public string sleepText = "쿨쿨…";

        /// <summary>물건 정보. 없으면 null</summary>
        public DecorItem FindDecor(string id) => Array.Find(decorItems, d => d.id == id);

        /// <summary>물건 값 (시연 모드 반영)</summary>
        public int DecorPrice(string id, bool demo)
        {
            DecorItem item = FindDecor(id);
            return item == null ? 0 : ScalePrice(item.price, demo);
        }

        /// <summary>저금으로 사는 것의 값: 시연 모드 배율 + priceUnit 단위로 반올림 (집 꾸미기, 포장마차 강화)</summary>
        public int ScalePrice(int price, bool demo)
        {
            float scaled = price * (demo ? demoPriceScale : 1f);
            return Mathf.Max(priceUnit, Mathf.RoundToInt(scaled / priceUnit) * priceUnit);
        }
    }

    /// <summary>집 꾸미기 물건 하나 (id는 HomeDecorBuilder가 만드는 자리와 같게)</summary>
    [Serializable]
    public class DecorItem
    {
        public string id;
        public string label;
        [Tooltip("일반 모드 값 (원)")]
        public int price;

        public DecorItem(string id, string label, int price)
        {
            this.id = id;
            this.label = label;
            this.price = price;
        }
    }
}
