using System.Collections.Generic;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>건너편 건물 한 채의 자리와 크기</summary>
    internal readonly struct Block
    {
        public readonly float x0, x1, front, depth;
        public readonly int floors; // 1층 가게 위로 몇 층
        public float X => (x0 + x1) * 0.5f;
        public float Top => LowPolyShops.Height + floors * LowPolyFacades.FloorHeight;

        public Block(float x, float width, float front, float depth, int floors)
        {
            x0 = x - width * 0.5f;
            x1 = x + width * 0.5f;
            this.front = front;
            this.depth = depth;
            this.floors = floors;
        }
    }

    /// <summary>
    /// 건물 조각을 재질 이름별로 모으는 도구. 한 줄에 선 건물을 재질마다 메시 하나로 합쳐서 그리는 횟수를 줄임.
    /// 높이(y)는 땅바닥에서 잰 값, 앞은 -Z
    /// </summary>
    internal class StreetParts
    {
        public const float Ground = -1f;
        private readonly Dictionary<string, LowPolyMesh> parts = new Dictionary<string, LowPolyMesh>();

        public LowPolyMesh this[string key]
        {
            get
            {
                if (!parts.TryGetValue(key, out LowPolyMesh m)) parts[key] = m = new LowPolyMesh();
                return m;
            }
        }

        public IEnumerable<string> Keys => parts.Keys;
        public Mesh Mesh(string row, string key) => L.Save(row + key, m => m.Append(parts[key], Matrix4x4.identity));

        public static Vector3 At(float x, float y, float z) => new Vector3(x, Ground + y, z);

        /// <summary>상자 (양 끝 좌표로)</summary>
        public void Box(string key, float x0, float x1, float y0, float y1, float z0, float z1) =>
            this[key].Box(At((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0));

        /// <summary>앞을 보는 동그란 판</summary>
        public void Disc(string key, float x, float y, float z, float radius, float depth = 0.05f, int sides = 12) =>
            this[key].Append(new LowPolyMesh().Cylinder(Vector3.zero, radius, depth, sides), At(x, y, z), new Vector3(90f, 0f, 0f), Vector3.one);

        public void Ball(string key, float x, float y, float z, float radius, int sides = 6, int rings = 4) =>
            this[key].Sphere(At(x, y, z), Vector3.one * radius, sides, rings);

        /// <summary>세워 둔 원기둥 (y0 = 바닥)</summary>
        public void Tube(string key, float x, float y0, float y1, float z, float bottom, float top, int sides = 8) =>
            this[key].Loft(new[] { new Vector3(y0, bottom, bottom), new Vector3(y1, top, top) }, sides, At(x, 0f, z));

        public void Bar(string key, Vector3 a, Vector3 b, float thick) => this[key].Bar(a, b, thick, thick);
    }
}
