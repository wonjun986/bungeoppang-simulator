using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 로우폴리 모델 재료: 메시(Assets/Prefabs/LowPoly/Meshes)와 재질(Assets/Prefabs/LowPoly/Materials)을 코드로 만들어 저장.
    /// 다시 만들어도 같은 파일을 덮어써서 참조(GUID)가 유지됨. GameSceneBuilder가 사용.
    /// 나중에 진짜 모델(.fbx)로 바꿀 때는 여기 메시 대신 모델을 넣으면 됨 (로직·Collider는 그대로).
    /// </summary>
    public static class LowPolyModels
    {
        public const string Folder = "Assets/Prefabs/LowPoly";
        private const string MeshFolder = Folder + "/Meshes";
        private const string MaterialFolder = Folder + "/Materials";

        private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        // ---- 색 ----
        public static readonly Color Batter = new Color(1f, 0.93f, 0.72f);
        public static readonly Color RedBean = new Color(0.35f, 0.12f, 0.1f);
        public static readonly Color Custard = new Color(1f, 0.86f, 0.42f);
        public static readonly Color Iron = new Color(0.2f, 0.2f, 0.22f);
        public static readonly Color Cavity = new Color(0.08f, 0.08f, 0.09f);
        public static readonly Color Wood = new Color(0.55f, 0.36f, 0.2f);
        public static readonly Color CounterWood = new Color(0.66f, 0.47f, 0.3f);
        public static readonly Color CounterTop = new Color(0.5f, 0.34f, 0.21f);
        public static readonly Color Steel = new Color(0.72f, 0.74f, 0.77f);
        public static readonly Color WarmerInside = new Color(0.24f, 0.19f, 0.17f);
        public static readonly Color Ceramic = new Color(0.93f, 0.92f, 0.88f);
        public static readonly Color CashBox = new Color(0.27f, 0.5f, 0.33f);
        public static readonly Color CashBoxLid = new Color(0.34f, 0.6f, 0.4f);
        public static readonly Color Coin = new Color(1f, 0.78f, 0.22f);
        public static readonly Color Baked = new Color(0.95f, 0.65f, 0.2f);
        public static readonly Color Dark = new Color(0.07f, 0.06f, 0.06f);
        public static readonly Color Coat = new Color(0.6f, 0.75f, 0.95f);
        public static readonly Color Skin = new Color(0.96f, 0.8f, 0.66f);
        public static readonly Color Pants = new Color(0.22f, 0.24f, 0.32f);
        public static readonly Color Beanie = new Color(0.85f, 0.28f, 0.25f);
        public static readonly Color Scarf = new Color(0.95f, 0.85f, 0.4f);
        public static readonly Color Tarp = new Color(0.9f, 0.32f, 0.16f);
        public static readonly Color TarpLight = new Color(0.98f, 0.93f, 0.85f);
        public static readonly Color Pole = new Color(0.3f, 0.3f, 0.33f);
        public static readonly Color Asphalt = new Color(0.22f, 0.23f, 0.26f);
        public static readonly Color Sidewalk = new Color(0.58f, 0.57f, 0.55f);
        public static readonly Color Building = new Color(0.42f, 0.44f, 0.52f);
        public static readonly Color BuildingAlt = new Color(0.55f, 0.48f, 0.45f);
        public static readonly Color Window = new Color(1f, 0.84f, 0.5f);

        public static void BeginBuild()
        {
            cache.Clear();
            EnsureFolder("Assets/Prefabs", "LowPoly");
            EnsureFolder(Folder, "Meshes");
            EnsureFolder(Folder, "Materials");
        }

        // ---- 붙이기 ----
        /// <summary>메시 하나를 가진 자식 오브젝트 (Collider 없음)</summary>
        public static GameObject Part(string name, Transform parent, Mesh mesh, Material mat,
            Vector3 localPos = default, Vector3? euler = null, Vector3? scale = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = euler ?? Vector3.zero;
            go.transform.localScale = scale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public const string ToonShaderName = "BungeoppangSim/Toon";

        /// <summary>
        /// 툰 셰이더 재질. smoothness 0.3 이상이면 딱 떨어지는 하이라이트가 생김.
        /// outline: 외곽선 두께 배율 (0 = 외곽선 없음. 바닥·창문·안쪽 면처럼 선이 거슬리는 곳)
        /// </summary>
        public static Material Mat(string name, Color color, float smoothness = 0.15f, bool emissive = false, float outline = 1f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Shader toon = Shader.Find(ToonShaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(toon);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != toon)
            {
                mat.shader = toon;
                mat.shaderKeywords = new string[0]; // 예전 Lit 재질의 키워드 정리
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetColor("_EmissionColor", emissive ? color * 0.8f : Color.black);
            mat.SetFloat("_OutlineScale", emissive ? 0f : outline);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh Save(string name, System.Action<LowPolyMesh> build)
        {
            if (cache.TryGetValue(name, out Mesh cached)) return cached;
            var b = new LowPolyMesh();
            build(b);
            string path = $"{MeshFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = name };
                b.WriteTo(mesh);
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                b.WriteTo(mesh);
                EditorUtility.SetDirty(mesh);
            }
            cache[name] = mesh;
            return mesh;
        }

        // ---- 메시 ----
        /// <summary>
        /// 붕어빵 물고기: 길이 약 0.9 (머리 +Z, 꼬리 -Z), 폭 0.47, 높이 0.17, 가운데 기준.
        /// 붕어빵·틀 반죽·틀 홈이 같이 씀
        /// </summary>
        public static Mesh Fish => Save("Fish", m =>
        {
            var along = new LowPolyMesh(); // 세로(Y)로 만들고 눕힘
            along.Loft(new[]
            {
                new Vector3(-0.29f, 0.06f, 0.04f), new Vector3(-0.19f, 0.13f, 0.065f), new Vector3(-0.05f, 0.2f, 0.08f),
                new Vector3(0.1f, 0.235f, 0.085f), new Vector3(0.25f, 0.22f, 0.08f), new Vector3(0.36f, 0.16f, 0.065f),
                new Vector3(0.43f, 0.08f, 0.04f), new Vector3(0.46f, 0f, 0f),
            }, 8, Vector3.zero, capTop: false, angleOffsetDeg: 22.5f);
            // 꼬리지느러미: 납작하게 벌어짐
            along.Loft(new[]
            {
                new Vector3(-0.27f, 0.05f, 0.03f), new Vector3(-0.36f, 0.15f, 0.026f), new Vector3(-0.45f, 0.23f, 0.016f),
            }, 8, Vector3.zero, angleOffsetDeg: 22.5f);
            // 등지느러미 (작은 마름모). 눕히면 Loft의 -Z가 위쪽이 됨
            along.Loft(new[] { new Vector3(-0.12f, 0.015f, 0.05f), new Vector3(0.12f, 0.015f, 0.05f) }, 4,
                new Vector3(0f, 0f, -0.075f));
            m.Append(along, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one);
        });

        /// <summary>반지름 0.5 구 (기본 Sphere와 같은 크기라 스케일 그대로 교체 가능)</summary>
        public static Mesh Sphere => Save("Sphere", m => m.Sphere(Vector3.zero, Vector3.one * 0.5f, 8, 5));

        /// <summary>반지름 0.5, 높이 2 원기둥 (기본 Cylinder와 같은 크기)</summary>
        public static Mesh Cylinder10 => Save("Cylinder10", m => m.Cylinder(Vector3.zero, 0.5f, 2f, 10));

        /// <summary>반지름 0.5, 높이 1 육각 기둥 (막대·손잡이·다리)</summary>
        public static Mesh Rod6 => Save("Rod6", m => m.Cylinder(Vector3.zero, 0.5f, 1f, 6));

        /// <summary>1×1×1 상자</summary>
        public static Mesh Cube => Save("Cube", m => m.Box(Vector3.zero, Vector3.one));

        /// <summary>틀 쇠판: 1 × 0.1 × 1.4, 바닥 y 0</summary>
        public static Mesh MoldPlate => Save("MoldPlate", m =>
            m.TaperBox(Vector3.zero, new Vector2(1f, 1.4f), new Vector2(0.92f, 1.32f), 0.1f));

        /// <summary>보온통: 1.4 × 0.3 × 1.8, 바닥 y 0. 테두리가 있는 쟁반 모양</summary>
        public static Mesh WarmerBody => Save("WarmerBody", m =>
        {
            m.TaperBox(Vector3.zero, new Vector2(1.4f, 1.8f), new Vector2(1.36f, 1.76f), 0.26f);
            m.Box(new Vector3(0f, 0.28f, -0.86f), new Vector3(1.36f, 0.04f, 0.04f));
            m.Box(new Vector3(0f, 0.28f, 0.86f), new Vector3(1.36f, 0.04f, 0.04f));
            m.Box(new Vector3(-0.66f, 0.28f, 0f), new Vector3(0.04f, 0.04f, 1.76f));
            m.Box(new Vector3(0.66f, 0.28f, 0f), new Vector3(0.04f, 0.04f, 1.76f));
        });

        /// <summary>그릇: 바닥 y 0, 높이 0.3, 위 반지름 0.26 (양면이라 안쪽도 보임)</summary>
        public static Mesh Bowl => Save("Bowl", m =>
            m.Loft(new[] { new Vector3(0f, 0.17f, 0.17f), new Vector3(0.05f, 0.21f, 0.21f), new Vector3(0.3f, 0.26f, 0.26f) },
                8, Vector3.zero, capTop: false, doubleSided: true));

        /// <summary>그릇 속 내용물 (납작한 원판)</summary>
        public static Mesh BowlFill => Save("BowlFill", m => m.Cylinder(Vector3.zero, 0.24f, 0.02f, 8));

        /// <summary>돈통: 0.6 × 0.3 × 0.6, 바닥 y 0. 뚜껑·동전 구멍 포함</summary>
        public static Mesh CashBoxBody => Save("CashBoxBody", m =>
            m.TaperBox(Vector3.zero, new Vector2(0.6f, 0.6f), new Vector2(0.56f, 0.56f), 0.24f));
        public static Mesh CashBoxLidMesh => Save("CashBoxLid", m =>
            m.TaperBox(new Vector3(0f, 0.24f, 0f), new Vector2(0.62f, 0.62f), new Vector2(0.54f, 0.54f), 0.06f));

        /// <summary>손님 몸통(외투) + 팔. 발 y -1 기준 (Collider 캡슐 높이 2, 가운데 0)</summary>
        public static Mesh CustomerBody => Save("CustomerBody", m =>
        {
            m.Loft(new[]
            {
                new Vector3(-0.42f, 0.3f, 0.22f), new Vector3(0.05f, 0.28f, 0.21f), new Vector3(0.3f, 0.26f, 0.19f),
                new Vector3(0.38f, 0.12f, 0.1f),
            }, 8, Vector3.zero, angleOffsetDeg: 22.5f);
            var arm = new LowPolyMesh().Loft(new[]
            {
                new Vector3(-0.55f, 0.065f, 0.065f), new Vector3(0f, 0.085f, 0.085f),
            }, 6, Vector3.zero);
            m.Append(arm, new Vector3(-0.33f, 0.3f, 0f), new Vector3(0f, 0f, -10f), Vector3.one);
            m.Append(arm, new Vector3(0.33f, 0.3f, 0f), new Vector3(0f, 0f, 10f), Vector3.one);
        });

        public static Mesh CustomerLegs => Save("CustomerLegs", m =>
        {
            m.Loft(new[] { new Vector3(-1f, 0.09f, 0.1f), new Vector3(-0.38f, 0.11f, 0.11f) }, 6, new Vector3(-0.12f, 0f, 0f));
            m.Loft(new[] { new Vector3(-1f, 0.09f, 0.1f), new Vector3(-0.38f, 0.11f, 0.11f) }, 6, new Vector3(0.12f, 0f, 0f));
            m.Box(new Vector3(-0.12f, -0.97f, -0.04f), new Vector3(0.16f, 0.06f, 0.26f));
            m.Box(new Vector3(0.12f, -0.97f, -0.04f), new Vector3(0.16f, 0.06f, 0.26f));
        });

        public static Mesh CustomerHead => Save("CustomerHead", m => m.Sphere(new Vector3(0f, 0.6f, 0f), new Vector3(0.2f, 0.22f, 0.2f), 8, 5));

        public static Mesh CustomerBeanie => Save("CustomerBeanie", m =>
        {
            m.Loft(new[]
            {
                new Vector3(0f, 0.215f, 0.215f), new Vector3(0.08f, 0.205f, 0.205f), new Vector3(0.17f, 0.14f, 0.14f),
                new Vector3(0.21f, 0f, 0f),
            }, 8, new Vector3(0f, 0.64f, 0f), capTop: false);
            m.Sphere(new Vector3(0f, 0.87f, 0f), Vector3.one * 0.06f, 6, 4);
        });

        public static Mesh CustomerScarf => Save("CustomerScarf", m =>
        {
            m.Cylinder(new Vector3(0f, 0.4f, 0f), 0.17f, 0.09f, 8);
            m.Box(new Vector3(0.09f, 0.22f, -0.17f), new Vector3(0.09f, 0.3f, 0.03f));
        });

        public static Mesh CustomerEyes => Save("CustomerEyes", m =>
        {
            m.Box(new Vector3(-0.07f, 0.63f, -0.19f), new Vector3(0.04f, 0.05f, 0.02f));
            m.Box(new Vector3(0.07f, 0.63f, -0.19f), new Vector3(0.04f, 0.05f, 0.02f));
        });

        /// <summary>붕어빵 눈 (머리 양옆)</summary>
        public static Mesh FishEyes => Save("FishEyes", m =>
        {
            m.Sphere(new Vector3(-0.17f, 0.035f, 0.31f), Vector3.one * 0.028f, 6, 3);
            m.Sphere(new Vector3(0.17f, 0.035f, 0.31f), Vector3.one * 0.028f, 6, 3);
        });

        // ---- 포장마차·거리 ----
        /// <summary>천막 지붕: 가판대 위를 덮는 박공 지붕 (양면). 처마 앞 y 2.45</summary>
        public static Mesh TentRoof => Save("TentRoof", m =>
        {
            float x = 5.1f, ridgeY = 3.05f, eaveY = 2.45f, back = -2.8f, front = 1.9f, ridge = -0.45f;
            Vector3 bl = new Vector3(-x, eaveY, back), br = new Vector3(x, eaveY, back);
            Vector3 fl = new Vector3(-x, eaveY, front), fr = new Vector3(x, eaveY, front);
            Vector3 rl = new Vector3(-x, ridgeY, ridge), rr = new Vector3(x, ridgeY, ridge);
            m.DoubleQuad(bl, br, rr, rl, Vector3.up);
            m.DoubleQuad(rl, rr, fr, fl, Vector3.up);
            m.Tri(bl, rl, fl, Vector3.left); m.Tri(bl, rl, fl, Vector3.right);
            m.Tri(br, rr, fr, Vector3.left); m.Tri(br, rr, fr, Vector3.right);
        });

        /// <summary>천막 앞 처마 장식 (줄무늬 한 칸 0.85, 짝수 칸 / 홀수 칸 따로)</summary>
        public static Mesh TentValance(bool odd) => Save(odd ? "TentValanceB" : "TentValanceA", m =>
        {
            const float w = 0.85f, x0 = -5.1f, top = 2.45f, bottom = 2.15f, z = 1.9f;
            for (int i = odd ? 1 : 0; i * w < 10.2f - 0.01f; i += 2)
            {
                float a = x0 + i * w, b = Mathf.Min(x0 + (i + 1) * w, 5.1f);
                // 아래가 둥글게 처진 느낌: 가운데를 조금 더 내림
                Vector3 p0 = new Vector3(a, top, z), p1 = new Vector3(b, top, z);
                Vector3 p2 = new Vector3(b, bottom + 0.05f, z), p3 = new Vector3((a + b) * 0.5f, bottom, z), p4 = new Vector3(a, bottom + 0.05f, z);
                m.DoubleQuad(p0, p1, p2, p3, Vector3.back);
                m.Tri(p0, p3, p4, Vector3.back); m.Tri(p0, p3, p4, Vector3.forward);
            }
        });

        /// <summary>건너편 건물들 (창문은 따로)</summary>
        public static Mesh Buildings(bool alt) => Save(alt ? "BuildingsB" : "BuildingsA", m =>
        {
            for (int i = 0; i < BuildingSpecs.Length; i++)
            {
                if ((i % 2 == 1) != alt) continue;
                Vector4 s = BuildingSpecs[i];
                m.Box(new Vector3(s.x, -1f + s.w * 0.5f, s.y + s.z * 0.5f), new Vector3(s.z * 1.6f, s.w, s.z));
            }
        });

        public static Mesh BuildingWindows => Save("BuildingWindows", m =>
        {
            foreach (Vector4 s in BuildingSpecs)
            {
                float width = s.z * 1.6f, frontZ = s.y - 0.02f;
                int cols = Mathf.Max(2, Mathf.FloorToInt(width / 1.3f)), rows = Mathf.FloorToInt((s.w - 1.2f) / 1.4f);
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    if ((r * 7 + c * 3 + (int)s.x) % 5 == 0) continue; // 불 꺼진 창 몇 개
                    float x = s.x - width * 0.5f + (c + 0.5f) * width / cols;
                    float y = -1f + 1.6f + r * 1.4f;
                    m.Box(new Vector3(x, y, frontZ), new Vector3(0.55f, 0.7f, 0.04f));
                }
            }
        });

        // (가운데 x, 앞면 z, 깊이, 높이)
        private static readonly Vector4[] BuildingSpecs =
        {
            new Vector4(-14f, 12f, 4f, 9f), new Vector4(-7.5f, 12.5f, 3.5f, 6f), new Vector4(-1.5f, 12f, 4f, 11f),
            new Vector4(5f, 12.5f, 3.6f, 7f), new Vector4(11.5f, 12f, 4.2f, 10f), new Vector4(18f, 12.5f, 3.5f, 6.5f),
        };

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
