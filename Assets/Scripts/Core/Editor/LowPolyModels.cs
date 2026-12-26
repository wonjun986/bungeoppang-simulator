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
        public static readonly Color IronLight = new Color(0.38f, 0.37f, 0.41f);
        public static readonly Color BowlBlue = new Color(0.32f, 0.47f, 0.72f);
        public static readonly Color Cheek = new Color(1f, 0.62f, 0.6f);
        public static readonly Color BeanDark = new Color(0.25f, 0.07f, 0.06f);
        public static readonly Color Door = new Color(0.3f, 0.22f, 0.18f);
        public static readonly Color Cavity = new Color(0.14f, 0.13f, 0.15f);
        public static readonly Color Wood = new Color(0.55f, 0.36f, 0.2f);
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
        /// <summary>붕어빵 (모양은 LowPolyBread). 간판·메뉴판·인형처럼 한 가지 색으로 쓰는 곳이 많음</summary>
        public static Mesh Fish => LowPolyBread.Fish;
        /// <summary>더 바삭한 테두리와 비늘 끝. Fish와 같은 자리에 겹쳐 놓음</summary>
        public static Mesh FishCrust => LowPolyBread.Crust;
        /// <summary>붕어빵 눈 (윗면·아랫면)</summary>
        public static Mesh FishEyes => LowPolyBread.Eyes;

        /// <summary>반지름 0.5 구 (기본 Sphere와 같은 크기라 스케일 그대로 교체 가능)</summary>
        public static Mesh Sphere => Save("Sphere", m => m.Sphere(Vector3.zero, Vector3.one * 0.5f, 8, 5));

        /// <summary>반지름 0.5, 높이 2 원기둥 (기본 Cylinder와 같은 크기)</summary>
        public static Mesh Cylinder10 => Save("Cylinder10", m => m.Cylinder(Vector3.zero, 0.5f, 2f, 10));

        /// <summary>반지름 0.5, 높이 1 육각 기둥 (막대·손잡이·다리)</summary>
        public static Mesh Rod6 => Save("Rod6", m => m.Cylinder(Vector3.zero, 0.5f, 1f, 6));

        /// <summary>1×1×1 상자</summary>
        public static Mesh Cube => Save("Cube", m => m.Box(Vector3.zero, Vector3.one));

        /// <summary>다리 (엉덩이 y -0.4 기준, 아래로 늘어짐)</summary>
        public static Mesh CustomerLeg => Save("CustomerLeg", m =>
            m.Loft(new[] { new Vector3(-0.6f, 0.098f, 0.106f), new Vector3(-0.53f, 0.102f, 0.11f), new Vector3(-0.525f, 0.09f, 0.098f), new Vector3(-0.28f, 0.1f, 0.104f), new Vector3(0.04f, 0.118f, 0.118f) }, 8, Vector3.zero)); // 밑단을 접음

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

        public static Mesh CustomerBeanie => Save("CustomerBeanie", m =>
        {
            m.Loft(new[]
            {
                new Vector3(0f, 0.222f, 0.222f), new Vector3(0.08f, 0.216f, 0.22f), new Vector3(0.14f, 0.185f, 0.188f),
                new Vector3(0.19f, 0.115f, 0.115f), new Vector3(0.21f, 0f, 0f),
            }, 12, new Vector3(0f, 0.675f, 0.02f), capTop: false);
            // 접은 단
            m.Loft(new[] { new Vector3(-0.01f, 0.228f, 0.232f), new Vector3(0.025f, 0.236f, 0.24f), new Vector3(0.06f, 0.228f, 0.232f) },
                12, new Vector3(0f, 0.675f, 0.012f), capBottom: false, capTop: false);
            // 방울
            m.Sphere(new Vector3(0f, 0.915f, 0f), Vector3.one * 0.075f, 8, 5);
        });

        public static Mesh CustomerScarf => Save("CustomerScarf", m =>
        {
            m.Loft(new[] { new Vector3(0.325f, 0.18f, 0.155f), new Vector3(0.35f, 0.21f, 0.186f), new Vector3(0.4f, 0.212f, 0.19f), new Vector3(0.45f, 0.175f, 0.152f) },
                12, Vector3.zero, angleOffsetDeg: 15f);
            // 코트 앞으로 늘어뜨린 자락과 술
            LowPolyCoats.FrontBand(m, 0.1f, 0.105f, 0.03f, 0.028f, 0.05f, 0.12f, 0.22f, 0.3f, 0.36f);
            foreach (float x in new[] { 0.065f, 0.1f, 0.135f })
                m.Box(new Vector3(x, 0.03f, LowPolyCoats.Front(x, 0.05f, 0.026f)), new Vector3(0.018f, 0.045f, 0.022f));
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

        // ---- 가로등 ----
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

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
