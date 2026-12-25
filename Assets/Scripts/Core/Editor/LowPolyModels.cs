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
        public static readonly Color SweetPotato = new Color(0.6f, 0.35f, 0.65f);
        public static readonly Color SweetPotatoChunk = new Color(0.95f, 0.78f, 0.38f); // 자색 고구마 사이 노란 덩어리
        public static readonly Color Iron = new Color(0.2f, 0.2f, 0.22f);
        public static readonly Color IronLight = new Color(0.3f, 0.3f, 0.33f);
        public static readonly Color BowlBlue = new Color(0.32f, 0.47f, 0.72f);
        public static readonly Color Cheek = new Color(1f, 0.62f, 0.6f);
        public static readonly Color BeanDark = new Color(0.25f, 0.07f, 0.06f);
        public static readonly Color Door = new Color(0.3f, 0.22f, 0.18f);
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
        public static readonly Color Bill = new Color(0.55f, 0.76f, 0.52f);      // 지폐 (연두)
        public static readonly Color BillInk = new Color(0.3f, 0.5f, 0.32f);
        public static readonly Color BillBlue = new Color(0.5f, 0.66f, 0.85f);   // 1,000원 지폐
        public static readonly Color Silver = new Color(0.82f, 0.83f, 0.86f);    // 500원·100원
        public static readonly Color Baked = new Color(0.95f, 0.65f, 0.2f);
        public static readonly Color Dark = new Color(0.07f, 0.06f, 0.06f);
        public static readonly Color Coat = new Color(0.6f, 0.75f, 0.95f);
        public static readonly Color Skin = new Color(1f, 0.87f, 0.76f);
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
        /// outline: 외곽선 두께 배율 (0 = 외곽선 없음. 바닥·창문·안쪽 면처럼 선이 거슬리는 곳).
        /// emission: 발광 세기 (발광 재질만)
        /// </summary>
        public static Material Mat(string name, Color color, float smoothness = 0.15f, bool emissive = false, float outline = 1f,
            float emission = 0.8f)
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
            // emission 1 이상이면 HDR: Bloom으로 빛 번짐 (전구)
            mat.SetColor("_EmissionColor", emissive ? color * emission : Color.black);
            mat.SetFloat("_OutlineScale", emissive ? 0f : outline);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public const string ParticleShaderName = "BungeoppangSim/Particle";

        /// <summary>
        /// 파티클 재질 (김·연기·반짝임). additive: 더하기(빛나는 것) / 아니면 반투명.
        /// star: 네 갈래 별 모양 (아니면 동그라미). softness: 가장자리 흐림
        /// </summary>
        public static Material ParticleMat(string name, bool additive, bool star, float softness)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Shader shader = Shader.Find(ParticleShaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Star", star ? 1f : 0f);
            mat.SetFloat("_Softness", softness);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>메시를 만들어 저장 (같은 이름이면 덮어써서 참조 유지). LowPolyHome도 씀</summary>
        internal static Mesh Save(string name, System.Action<LowPolyMesh> build)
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
        // 붕어빵 몸통 단면: (몸 길이 방향 z, 폭 반지름, 두께 반지름). 머리 +Z, 꼬리 -Z. 윗면 무늬 높이 계산에도 씀
        private static readonly Vector3[] FishBody =
        {
            new Vector3(-0.30f, 0.05f, 0.035f), new Vector3(-0.25f, 0.09f, 0.05f), new Vector3(-0.18f, 0.14f, 0.066f),
            new Vector3(-0.10f, 0.18f, 0.076f), new Vector3(-0.02f, 0.21f, 0.082f), new Vector3(0.06f, 0.228f, 0.086f),
            new Vector3(0.14f, 0.235f, 0.087f), new Vector3(0.22f, 0.225f, 0.084f), new Vector3(0.29f, 0.2f, 0.078f),
            new Vector3(0.35f, 0.165f, 0.068f), new Vector3(0.40f, 0.12f, 0.054f), new Vector3(0.44f, 0.07f, 0.036f),
            new Vector3(0.465f, 0.02f, 0.012f), new Vector3(0.47f, 0f, 0f),
        };

        /// <summary>몸통 윗면 높이 (몸 가운데 y 0 기준). 몸통 밖이면 0</summary>
        private static float FishTop(float x, float z)
        {
            for (int i = 0; i < FishBody.Length - 1; i++)
            {
                Vector3 a = FishBody[i], b = FishBody[i + 1];
                if (z < a.x || z > b.x) continue;
                float t = (z - a.x) / Mathf.Max(1e-5f, b.x - a.x);
                float rx = Mathf.Lerp(a.y, b.y, t), rz = Mathf.Lerp(a.z, b.z, t);
                float k = rx > 0f ? 1f - (x / rx) * (x / rx) : 0f;
                return k > 0f ? rz * Mathf.Sqrt(k) : 0f;
            }
            return 0f;
        }

        /// <summary>
        /// 붕어빵 물고기: 길이 약 0.97 (머리 +Z, 꼬리 -Z), 폭 약 0.55(지느러미 포함), 높이 0.17, 가운데 기준.
        /// 몸통 + 두 갈래 꼬리 + 등·배 지느러미 + 윗면·아랫면 무늬(아가미 곡선, 비늘 반달, 꼬리 줄).
        /// 붕어빵·틀 반죽·틀 홈이 같이 씀
        /// </summary>
        public static Mesh Fish => Save("Fish", m =>
        {
            var along = new LowPolyMesh(); // 세로(Y)로 만들고 눕힘
            along.Loft(FishBody, 12, Vector3.zero, capTop: false, angleOffsetDeg: 15f);
            m.Append(along, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one);

            // 꼬리지느러미: 가운데가 파인 두 갈래 판
            m.Slab(new[]
            {
                new Vector2(-0.06f, -0.26f), new Vector2(0.06f, -0.26f), new Vector2(0.2f, -0.44f), new Vector2(0.22f, -0.5f),
                new Vector2(0.12f, -0.49f), new Vector2(0f, -0.42f), new Vector2(-0.12f, -0.49f), new Vector2(-0.22f, -0.5f),
                new Vector2(-0.2f, -0.44f),
            }, new Vector2(0f, -0.34f), 0f, 0.032f, 0.55f);
            // 등지느러미(+X 가장자리), 배지느러미(-X)
            m.Slab(new[] { new Vector2(0.17f, -0.16f), new Vector2(0.21f, 0.08f), new Vector2(0.27f, 0.03f), new Vector2(0.29f, -0.05f), new Vector2(0.25f, -0.14f) },
                new Vector2(0.22f, -0.04f), 0f, 0.02f, 0.55f);
            m.Slab(new[] { new Vector2(-0.15f, -0.14f), new Vector2(-0.19f, -0.02f), new Vector2(-0.25f, -0.07f), new Vector2(-0.24f, -0.15f) },
                new Vector2(-0.2f, -0.09f), 0f, 0.018f, 0.55f);
            m.Slab(new[] { new Vector2(-0.2f, 0.13f), new Vector2(-0.19f, 0.22f), new Vector2(-0.25f, 0.2f), new Vector2(-0.26f, 0.14f) },
                new Vector2(-0.22f, 0.17f), 0f, 0.016f, 0.55f);

            // 앞면·뒷면 무늬 (뒤집어도 같게)
            foreach (float sign in new[] { 1f, -1f })
            {
                const float w = 0.014f, h = 0.014f;
                Vector3 On(float x, float z, float lift = 0f) => new Vector3(x, sign * (FishTop(x, z) * 0.95f + h * 0.2f + lift), z);
                // 아가미: 머리 쪽으로 볼록한 곡선
                for (int i = 0; i < 6; i++)
                {
                    float x0 = -0.17f + 0.34f * i / 6f, x1 = -0.17f + 0.34f * (i + 1) / 6f;
                    m.Bar(On(x0, 0.235f - 1.3f * x0 * x0), On(x1, 0.235f - 1.3f * x1 * x1), w, h);
                }
                // 비늘: 머리 쪽으로 볼록한 작은 반달
                foreach (Vector2 c in FishScales)
                {
                    const float r = 0.05f;
                    for (int k = 0; k < 4; k++)
                    {
                        float a0 = Mathf.Lerp(-75f, 75f, k / 4f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-75f, 75f, (k + 1) / 4f) * Mathf.Deg2Rad;
                        Vector2 p0 = c + new Vector2(Mathf.Sin(a0), Mathf.Cos(a0) - 1f) * r;
                        Vector2 p1 = c + new Vector2(Mathf.Sin(a1), Mathf.Cos(a1) - 1f) * r;
                        m.Bar(On(p0.x, p0.y), On(p1.x, p1.y), w * 0.8f, h * 0.8f);
                    }
                }
                // 꼬리 줄
                foreach (float x in new[] { -0.13f, 0f, 0.13f })
                    m.Bar(new Vector3(x * 0.25f, sign * 0.03f, -0.29f), new Vector3(x, sign * 0.026f, -0.45f), w * 0.8f, h * 0.7f);
            }
        });

        // 비늘 반달 가운데 (x, z)
        private static readonly Vector2[] FishScales =
        {
            new Vector2(-0.08f, 0.12f), new Vector2(0.06f, 0.13f),
            new Vector2(-0.13f, 0.02f), new Vector2(0f, 0.03f), new Vector2(0.13f, 0.02f),
            new Vector2(-0.06f, -0.08f), new Vector2(0.07f, -0.08f),
        };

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
        {
            m.Loft(new[] { new Vector3(0f, 0.15f, 0.15f), new Vector3(0.02f, 0.17f, 0.17f), new Vector3(0.08f, 0.215f, 0.215f),
                new Vector3(0.2f, 0.25f, 0.25f), new Vector3(0.3f, 0.26f, 0.26f) }, 12, Vector3.zero, capTop: false, doubleSided: true);
            // 두툼한 테두리
            m.Loft(new[] { new Vector3(0.28f, 0.262f, 0.262f), new Vector3(0.3f, 0.275f, 0.275f), new Vector3(0.32f, 0.262f, 0.262f) },
                12, Vector3.zero, capBottom: false, capTop: false);
        });

        /// <summary>그릇 무늬 띠 (파란 줄)</summary>
        public static Mesh BowlBand => Save("BowlBand", m =>
            m.Loft(new[] { new Vector3(0.17f, 0.247f, 0.247f), new Vector3(0.21f, 0.256f, 0.256f) }, 12, Vector3.zero, false, false));

        /// <summary>팥 그릇 위 팥알</summary>
        public static Mesh BeanTopping => Save("BeanTopping", m =>
        {
            var rnd = new System.Random(7);
            for (int i = 0; i < 16; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rnd.NextDouble()) * 0.19f;
                m.Sphere(new Vector3(Mathf.Cos(a) * r, 0.012f, Mathf.Sin(a) * r), new Vector3(0.028f, 0.02f, 0.022f), 6, 3);
            }
        });

        /// <summary>그릇 속 내용물 (납작한 원판)</summary>
        public static Mesh BowlFill => Save("BowlFill", m => m.Cylinder(Vector3.zero, 0.24f, 0.02f, 12));

        /// <summary>돈통: 0.6 × 0.3 × 0.6, 바닥 y 0. 뚜껑·동전 구멍 포함</summary>
        public static Mesh CashBoxBody => Save("CashBoxBody", m =>
            m.TaperBox(Vector3.zero, new Vector2(0.6f, 0.6f), new Vector2(0.56f, 0.56f), 0.24f));
        public static Mesh CashBoxLidMesh => Save("CashBoxLid", m =>
            m.TaperBox(new Vector3(0f, 0.24f, 0f), new Vector2(0.62f, 0.62f), new Vector2(0.54f, 0.54f), 0.06f));

        /// <summary>손님 몸통(외투). 발 y -1 기준 (Collider 캡슐 높이 2, 가운데 0). 팔·다리는 움직이게 따로</summary>
        public static Mesh CustomerBody => Save("CustomerBody", m =>
        {
            m.Loft(new[]
            {
                new Vector3(-0.42f, 0.31f, 0.23f), new Vector3(-0.2f, 0.29f, 0.215f), new Vector3(0.05f, 0.28f, 0.21f),
                new Vector3(0.24f, 0.27f, 0.2f), new Vector3(0.32f, 0.22f, 0.17f), new Vector3(0.38f, 0.12f, 0.1f),
            }, 10, Vector3.zero, angleOffsetDeg: 18f);
            // 옷깃
            m.Loft(new[] { new Vector3(0.3f, 0.2f, 0.16f), new Vector3(0.38f, 0.17f, 0.14f), new Vector3(0.42f, 0.13f, 0.11f) },
                10, Vector3.zero, capBottom: false, capTop: false, angleOffsetDeg: 18f);
            // 주머니
            m.Box(new Vector3(-0.15f, -0.2f, -0.215f), new Vector3(0.14f, 0.1f, 0.02f));
            m.Box(new Vector3(0.15f, -0.2f, -0.215f), new Vector3(0.14f, 0.1f, 0.02f));
        });

        /// <summary>소매 (어깨 기준, 아래로 늘어짐. 어깨는 둥글게)</summary>
        public static Mesh CustomerArm => Save("CustomerArm", m =>
        {
            m.Loft(new[]
            {
                new Vector3(-0.55f, 0.07f, 0.07f), new Vector3(-0.47f, 0.075f, 0.075f), new Vector3(-0.2f, 0.08f, 0.08f),
                new Vector3(0f, 0.09f, 0.09f),
            }, 8, Vector3.zero);
            m.Sphere(Vector3.zero, new Vector3(0.09f, 0.075f, 0.09f), 8, 5);
        });

        /// <summary>다리 (엉덩이 y -0.4 기준, 아래로 늘어짐)</summary>
        public static Mesh CustomerLeg => Save("CustomerLeg", m =>
            m.Loft(new[] { new Vector3(-0.6f, 0.09f, 0.1f), new Vector3(0.04f, 0.11f, 0.11f) }, 7, Vector3.zero));

        /// <summary>신발 한 짝 (다리와 같은 기준)</summary>
        public static Mesh CustomerShoe => Save("CustomerShoe", m =>
        {
            m.TaperBox(new Vector3(0f, -0.6f, -0.02f), new Vector2(0.17f, 0.24f), new Vector2(0.15f, 0.2f), 0.07f);
            m.Sphere(new Vector3(0f, -0.565f, -0.13f), new Vector3(0.085f, 0.045f, 0.07f), 8, 4);
        });

        /// <summary>신발 두 짝 (둥근 앞코). 집 현관 장식</summary>
        public static Mesh CustomerShoes => Save("CustomerShoes", m =>
        {
            foreach (float x in new[] { -0.12f, 0.12f })
            {
                m.TaperBox(new Vector3(x, -1f, -0.02f), new Vector2(0.17f, 0.24f), new Vector2(0.15f, 0.2f), 0.07f);
                m.Sphere(new Vector3(x, -0.965f, -0.13f), new Vector3(0.085f, 0.045f, 0.07f), 8, 4);
            }
        });

        /// <summary>얼굴 + 코 + 귀</summary>
        public static Mesh CustomerHead => Save("CustomerHead", m =>
        {
            m.Sphere(new Vector3(0f, 0.6f, 0f), new Vector3(0.2f, 0.22f, 0.2f), 12, 7);
            m.Sphere(new Vector3(-0.2f, 0.6f, 0f), new Vector3(0.03f, 0.05f, 0.04f), 6, 4);
            m.Sphere(new Vector3(0.2f, 0.6f, 0f), new Vector3(0.03f, 0.05f, 0.04f), 6, 4);
        });

        public static Mesh CustomerNose => Save("CustomerNose", m => m.Sphere(new Vector3(0f, 0.55f, -0.2f), new Vector3(0.026f, 0.023f, 0.022f), 8, 5));

        /// <summary>볼 (분홍 원판)</summary>
        public static Mesh CustomerCheeks => Save("CustomerCheeks", m =>
        {
            m.Sphere(new Vector3(-0.122f, 0.527f, -0.158f), new Vector3(0.036f, 0.024f, 0.012f), 8, 3);
            m.Sphere(new Vector3(0.122f, 0.527f, -0.158f), new Vector3(0.036f, 0.024f, 0.012f), 8, 3);
        });

        /// <summary>단추 3개</summary>
        public static Mesh CustomerButtons => Save("CustomerButtons", m =>
        {
            foreach (float y in new[] { 0.18f, 0.04f, -0.1f })
                m.Sphere(new Vector3(0f, y, -0.212f), new Vector3(0.026f, 0.026f, 0.012f), 6, 3);
        });

        /// <summary>벙어리장갑 한 짝 (소매와 같은 기준: 어깨)</summary>
        public static Mesh CustomerMitten => Save("CustomerMitten", m =>
        {
            m.Sphere(new Vector3(0f, -0.59f, 0f), new Vector3(0.08f, 0.09f, 0.08f), 8, 5);
            m.Sphere(new Vector3(0f, -0.555f, -0.07f), new Vector3(0.03f, 0.04f, 0.03f), 6, 3);
        });

        public static Mesh CustomerBeanie => Save("CustomerBeanie", m =>
        {
            m.Loft(new[]
            {
                new Vector3(0f, 0.215f, 0.215f), new Vector3(0.08f, 0.205f, 0.205f), new Vector3(0.14f, 0.17f, 0.17f),
                new Vector3(0.19f, 0.1f, 0.1f), new Vector3(0.21f, 0f, 0f),
            }, 12, new Vector3(0f, 0.675f, 0f), capTop: false);
            // 접은 단
            m.Loft(new[] { new Vector3(-0.01f, 0.225f, 0.225f), new Vector3(0.025f, 0.232f, 0.232f), new Vector3(0.06f, 0.225f, 0.225f) },
                12, new Vector3(0f, 0.675f, 0f), capBottom: false, capTop: false);
            // 방울
            m.Sphere(new Vector3(0f, 0.915f, 0f), Vector3.one * 0.075f, 8, 5);
        });

        public static Mesh CustomerScarf => Save("CustomerScarf", m =>
        {
            m.Loft(new[] { new Vector3(0.35f, 0.17f, 0.15f), new Vector3(0.4f, 0.18f, 0.16f), new Vector3(0.45f, 0.165f, 0.145f) },
                10, Vector3.zero);
            m.TaperBox(new Vector3(0.09f, 0.08f, -0.18f), new Vector2(0.1f, 0.03f), new Vector2(0.08f, 0.03f), 0.3f);
            // 술
            foreach (float x in new[] { 0.06f, 0.09f, 0.12f })
                m.Box(new Vector3(x, 0.06f, -0.18f), new Vector3(0.015f, 0.04f, 0.02f));
        });

        public static Mesh CustomerEyes => Save("CustomerEyes", m =>
        {
            m.Sphere(new Vector3(-0.076f, 0.592f, -0.184f), new Vector3(0.026f, 0.036f, 0.014f), 8, 5);
            m.Sphere(new Vector3(0.076f, 0.592f, -0.184f), new Vector3(0.026f, 0.036f, 0.014f), 8, 5);
        });

        /// <summary>눈동자 반짝임 (흰 점)</summary>
        public static Mesh CustomerEyeShine => Save("CustomerEyeShine", m =>
        {
            foreach (float x in new[] { -0.068f, 0.084f }) m.Sphere(new Vector3(x, 0.605f, -0.197f), new Vector3(0.008f, 0.01f, 0.005f), 6, 4);
        });

        // 입 곡선: 끝(endY)에서 가운데(midY)로 휘는 선. 얼굴 겉면을 따라감
        private static void MouthArc(LowPolyMesh m, float half, float endY, float midY)
        {
            const int n = 6;
            Vector3 At(int i)
            {
                float t = i / (float)n * 2f - 1f, y = Mathf.Lerp(midY, endY, t * t), x = t * half;
                float dx = x / 0.2f, dy = (y - 0.6f) / 0.22f;
                return new Vector3(x, y, -0.2f * Mathf.Sqrt(1f - dx * dx - dy * dy) - 0.006f);
            }
            for (int i = 0; i < n; i++) m.Bar(At(i), At(i + 1), 0.0095f, 0.012f, Vector3.back);
        }

        /// <summary>입: 작게 웃음 (보통 손님)</summary>
        public static Mesh CustomerSmile => Save("CustomerSmile", m =>
        {
            MouthArc(m, 0.038f, 0.515f, 0.49f);
        });

        /// <summary>입: 뾰로통 (진상 손님, 웃는 입을 뒤집은 모양)</summary>
        public static Mesh CustomerFrown => Save("CustomerFrown", m =>
        {
            MouthArc(m, 0.034f, 0.485f, 0.508f);
            // 찌푸린 눈썹
            foreach (float s in new[] { -1f, 1f }) m.Bar(new Vector3(s * 0.11f, 0.652f, -0.176f), new Vector3(s * 0.045f, 0.63f, -0.196f), 0.016f, 0.012f, Vector3.back);
        });

        /// <summary>화남 표시 (만화의 핏대): 모자 오른쪽 위에 뜬 ㄱ자 네 개, 꺾인 곳이 가운데를 봄</summary>
        public static Mesh CustomerAngerMark => Save("CustomerAngerMark", m =>
        {
            var c = new Vector3(0.25f, 0.82f, -0.1f);
            const float gap = 0.022f, arm = 0.055f;
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sy in new[] { -1f, 1f })
            {
                Vector3 corner = c + new Vector3(sx * gap, sy * gap, 0f);
                m.Bar(corner, corner + new Vector3(sx * arm, 0f, 0f), 0.024f, 0.014f, Vector3.back);
                m.Bar(corner, corner + new Vector3(0f, sy * arm, 0f), 0.024f, 0.014f, Vector3.back);
            }
        });

        /// <summary>붕어빵 눈 (머리 쪽 윗면·아랫면, 등지느러미 쪽)</summary>
        public static Mesh FishEyes => Save("FishEyes", m =>
        {
            const float x = 0.075f, z = 0.33f;
            float y = FishTop(x, z) * 0.95f + 0.006f;
            m.Sphere(new Vector3(x, y, z), new Vector3(0.033f, 0.014f, 0.033f), 8, 4);
            m.Sphere(new Vector3(x, -y, z), new Vector3(0.033f, 0.014f, 0.033f), 8, 4);
        });

        // ---- 틀·보온통·돈통 디테일 ----
        /// <summary>틀 판 모서리 볼트 4개 + 양옆 귀(손잡이 받침)</summary>
        public static Mesh MoldBolts => Save("MoldBolts", m =>
        {
            foreach (float x in new[] { -0.4f, 0.4f })
            foreach (float z in new[] { -0.58f, 0.58f })
                m.Cylinder(new Vector3(x, 0.105f, z), 0.035f, 0.025f, 6);
            foreach (float x in new[] { -0.52f, 0.52f })
                m.TaperBox(new Vector3(x, 0f, 0f), new Vector2(0.06f, 0.3f), new Vector2(0.05f, 0.26f), 0.07f);
        });

        /// <summary>나무 손잡이 끝 쇠고리 2개</summary>
        public static Mesh HandleRings => Save("HandleRings", m =>
        {
            m.Cylinder(Vector3.zero, 0.05f, 0.04f, 8);
            m.Cylinder(new Vector3(0f, 0.37f, 0f), 0.05f, 0.04f, 8);
        });

        /// <summary>보온통 철망 (안쪽 바닥 위) + 양옆 손잡이</summary>
        public static Mesh WarmerRack => Save("WarmerRack", m =>
        {
            const float y = 0.285f, w = 0.018f;
            for (int i = 0; i <= 10; i++)
            {
                float z = -0.8f + 1.6f * i / 10f;
                m.Bar(new Vector3(-0.62f, y, z), new Vector3(0.62f, y, z), w, w);
            }
            foreach (float x in new[] { -0.45f, -0.15f, 0.15f, 0.45f })
                m.Bar(new Vector3(x, y - w, -0.82f), new Vector3(x, y - w, 0.82f), w, w);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 a = new Vector3(s * 0.7f, 0.2f, -0.3f), b = new Vector3(s * 0.79f, 0.2f, -0.3f);
                Vector3 c = new Vector3(s * 0.79f, 0.2f, 0.3f), d = new Vector3(s * 0.7f, 0.2f, 0.3f);
                m.Bar(a, b, 0.035f, 0.035f); m.Bar(b, c, 0.035f, 0.035f); m.Bar(c, d, 0.035f, 0.035f);
            }
        });

        /// <summary>돈통 경첩·잠금쇠·발</summary>
        public static Mesh CashBoxTrim => Save("CashBoxTrim", m =>
        {
            m.Bar(new Vector3(-0.22f, 0.25f, 0.31f), new Vector3(0.22f, 0.25f, 0.31f), 0.035f, 0.035f);
            m.Box(new Vector3(0f, 0.23f, -0.305f), new Vector3(0.1f, 0.08f, 0.025f));
            foreach (float x in new[] { -0.24f, 0.24f })
            foreach (float z in new[] { -0.24f, 0.24f })
                m.Box(new Vector3(x, -0.01f, z), new Vector3(0.06f, 0.02f, 0.06f));
        });

        /// <summary>가판대 윗면 판자 5장 (사이에 틈)</summary>
        public static Mesh CounterPlanks => Save("CounterPlanks", m =>
        {
            const int count = 5;
            float depth = 2.5f, gap = 0.025f, plank = depth / count - gap;
            for (int i = 0; i < count; i++)
            {
                float z = -depth * 0.5f + (i + 0.5f) * depth / count;
                m.TaperBox(new Vector3(0f, -0.1f, z), new Vector2(9.1f, plank), new Vector2(9.08f, plank - 0.01f), 0.1f);
            }
        });

        /// <summary>가판대 앞판 세로 기둥 (끝·가운데)</summary>
        public static Mesh CounterPosts => Save("CounterPosts", m =>
        {
            foreach (float x in new[] { -4.4f, -1.5f, 1.5f, 4.4f })
                m.Box(new Vector3(x, -0.55f, -1.165f), new Vector3(0.12f, 0.9f, 0.04f));
        });

        /// <summary>가로등 기둥 + 팔 (바닥 y -1)</summary>
        public static Mesh StreetLamp => Save("StreetLamp", m =>
        {
            m.Cylinder(new Vector3(0f, 1f, 0f), 0.07f, 4f, 8);
            m.Cylinder(new Vector3(0f, -0.9f, 0f), 0.14f, 0.2f, 8);
            m.Bar(new Vector3(0f, 2.9f, 0f), new Vector3(0f, 2.9f, -0.7f), 0.06f, 0.06f);
            m.TaperBox(new Vector3(0f, 2.78f, -0.75f), new Vector2(0.32f, 0.32f), new Vector2(0.12f, 0.12f), 0.16f);
        });

        /// <summary>가로등 불빛 (발광)</summary>
        public static Mesh StreetLampGlow => Save("StreetLampGlow", m => m.Box(new Vector3(0f, 2.75f, -0.75f), new Vector3(0.22f, 0.04f, 0.22f)));

        /// <summary>건물 1층 문 (건물마다 하나)</summary>
        public static Mesh BuildingDoors => Save("BuildingDoors", m =>
        {
            foreach (Vector4 s in BuildingSpecs)
                m.Box(new Vector3(s.x + s.z * 0.45f, -1f + 0.6f, s.y - 0.03f), new Vector3(0.8f, 1.2f, 0.04f));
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
                // 옥상 난간 · 층 띠
                m.Box(new Vector3(s.x, -1f + s.w + 0.1f, s.y + s.z * 0.5f), new Vector3(s.z * 1.6f + 0.2f, 0.2f, s.z + 0.2f));
                m.Box(new Vector3(s.x, -1f + 1.25f, s.y - 0.03f), new Vector3(s.z * 1.6f, 0.08f, 0.06f));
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
                    if (IsWindowOff(s, r, c)) continue; // 불 꺼진 창 몇 개 (LowPolyStreet.DarkWindows)
                    float x = s.x - width * 0.5f + (c + 0.5f) * width / cols;
                    float y = -1f + 1.6f + r * 1.4f;
                    m.Box(new Vector3(x, y, frontZ), new Vector3(0.55f, 0.7f, 0.04f));
                }
            }
        });

        internal static bool IsWindowOff(Vector4 s, int r, int c) => (r * 7 + c * 3 + (int)s.x) % 5 == 0;

        // (가운데 x, 앞면 z, 깊이, 높이)
        internal static readonly Vector4[] BuildingSpecs =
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
