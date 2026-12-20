using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 메뉴 Bungeoppang > 게임 씬에 적용
    /// 게임 씬(Assets/Scenes/SampleScene.unity)에 Unity 기본 도형으로 포장마차를 배치하고 스크립트까지 연결함.
    /// 이 스크립트가 만드는 최상위 오브젝트(ManagedRoots)만 지우고 다시 만듦 →
    /// 카메라·조명·Global Volume, 그리고 Codex가 추가한 UI 등 다른 오브젝트는 그대로 둠.
    /// 설정 에셋(Assets/Data) 값은 이미 있으면 유지.
    ///
    /// 배치 (위에서 본 모습, 아래쪽이 플레이어·카메라):
    ///         [ 손님 자리 1 ][ 손님 자리 2 ][ 손님 자리 3 ]   ← Play 중 손님이 빈 자리로 옴
    ///   [보온통]  [틀1][틀2][틀3][틀4]  [반죽·팥·슈크림] [돈통]
    ///
    /// 에디터를 닫은 상태에서 배치 모드로도 실행 가능:
    ///   Unity -batchmode -projectPath . -executeMethod BungeoppangSim.Core.EditorTools.GameSceneBuilder.ApplyBatch -quit
    /// </summary>
    public static class GameSceneBuilder
    {
        private const string GameScenePath = "Assets/Scenes/SampleScene.unity";
        private const string DataFolder = "Assets/Data";
        private const string MaterialFolder = "Assets/Prefabs/Greybox/Materials";
        private const string BungeoppangPrefabPath = "Assets/Prefabs/Bungeoppang.prefab";
        private const string CustomerPrefabPath = "Assets/Prefabs/Customer.prefab";
        private const string MoneyPrefabPath = "Assets/Prefabs/Money.prefab";

        /// <summary>이 스크립트가 관리하는 최상위 오브젝트 이름. 다시 적용하면 이것만 지우고 새로 만듦</summary>
        // "CustomerSeats"는 예전 이름 (도형만 있던 손님 자리). 다시 적용할 때 지우려고 남겨둠
        private static readonly string[] ManagedRoots = { "Environment", "Stall", "Customers", "CustomerSeats", "Input", "Game" };

        // 가판대 윗면 = y 0
        private const float MoldSpacing = 1.4f;
        private const float BungeoppangHalfHeight = 0.08f;

        // ---- 색 ----
        private static readonly Color BatterColor = new Color(1f, 0.95f, 0.75f);
        private static readonly Color RedBeanColor = new Color(0.35f, 0.12f, 0.1f);
        private static readonly Color CustardColor = new Color(1f, 0.88f, 0.45f);
        private static readonly Color IronColor = new Color(0.22f, 0.22f, 0.24f);
        private static readonly Color CavityColor = new Color(0.1f, 0.1f, 0.11f);
        private static readonly Color WoodColor = new Color(0.55f, 0.38f, 0.22f);
        private static readonly Color CounterColor = new Color(0.62f, 0.45f, 0.3f);
        private static readonly Color SteelColor = new Color(0.7f, 0.72f, 0.75f);
        private static readonly Color WarmerInsideColor = new Color(0.25f, 0.2f, 0.18f);
        private static readonly Color MoneyColor = new Color(0.3f, 0.6f, 0.35f);
        private static readonly Color CoinColor = new Color(1f, 0.8f, 0.25f);
        private static readonly Color CustomerColor = new Color(0.6f, 0.75f, 0.95f);
        private static readonly Color FloorColor = new Color(0.45f, 0.47f, 0.5f);
        private static readonly Color BakedColor = new Color(0.95f, 0.65f, 0.2f);

        [MenuItem("Bungeoppang/게임 씬에 적용")]
        public static void ApplyFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Apply();
        }

        /// <summary>배치 모드(-executeMethod)용. 저장 확인 창 없이 바로 적용</summary>
        public static void ApplyBatch()
        {
            Apply();
        }

        private static void Apply()
        {
            // 씬을 먼저 열어야 함: OpenScene(Single)이 안 쓰는 에셋을 메모리에서 내려서,
            // 그 전에 불러둔 설정 에셋·프리팹 참조가 비어버림 (씬에 {fileID: 0}으로 저장됨)
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Greybox");
            EnsureFolder("Assets/Prefabs/Greybox", "Materials");

            var moldSettings = LoadOrCreate<MoldSettings>($"{DataFolder}/MoldSettings.asset");
            var cooling = LoadOrCreate<CoolingSettings>($"{DataFolder}/CoolingSettings.asset");
            var customerSettings = LoadOrCreate<CustomerSettings>($"{DataFolder}/CustomerSettings.asset");
            var moneySettings = LoadOrCreate<MoneySettings>($"{DataFolder}/MoneySettings.asset");
            var daySettings = LoadOrCreate<DaySettings>($"{DataFolder}/DaySettings.asset");
            var upgradeSettings = LoadOrCreate<UpgradeSettings>($"{DataFolder}/UpgradeSettings.asset");
            var cameraSettings = LoadOrCreate<CameraSettings>($"{DataFolder}/CameraSettings.asset");
            Bungeoppang bungeoppangPrefab = BuildBungeoppangPrefab(cooling);
            Customer customerPrefab = BuildCustomerPrefab(customerSettings, moldSettings);
            Money moneyPrefab = BuildMoneyPrefab(moneySettings);
            if (moldSettings == null || cooling == null || customerSettings == null || moneySettings == null || daySettings == null || upgradeSettings == null || cameraSettings == null ||
                bungeoppangPrefab == null || customerPrefab == null || moneyPrefab == null)
                throw new System.InvalidOperationException("[게임 씬] 설정 에셋이나 붕어빵 프리팹을 불러오지 못했어요.");
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (System.Array.IndexOf(ManagedRoots, root.name) >= 0) Object.DestroyImmediate(root);
            }

            Camera cam = SetupCameraAndLight(cameraSettings);
            BuildEnvironment();
            MoneyBox moneyBox = BuildStall(moldSettings, cooling, bungeoppangPrefab);
            MoneyDropper dropper = BuildCustomers(customerSettings, customerPrefab, moneySettings, moneyBox, moneyPrefab);
            InteractionController input = BuildInput(cam);
            LinkCameraAndInput(cam, input);
            BuildGame(daySettings, upgradeSettings, dropper.GetComponent<CustomerSpawner>(), moneyBox, dropper, input);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[게임 씬] {GameScenePath}에 포장마차 배치 완료. Play를 눌러 테스트하세요.");
        }

        // ---- 카메라 · 환경 ----
        private static Camera SetupCameraAndLight(CameraSettings settings)
        {
            Camera cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            // 1인칭: 가판대 뒤 눈높이에서 정면 아래를 봄, 오른쪽 버튼 드래그로 고개 돌리기
            cam.transform.SetPositionAndRotation(settings.eyePosition, Quaternion.Euler(settings.startPitch, 0f, 0f));
            cam.fieldOfView = settings.fieldOfView;
            cam.nearClipPlane = 0.05f;
            var look = cam.GetComponent<FirstPersonCamera>();
            if (look == null) look = cam.gameObject.AddComponent<FirstPersonCamera>();
            var so = new SerializedObject(look);
            Prop(so, "settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();
            var dot = cam.GetComponent<AimDot>();
            if (dot == null) dot = cam.gameObject.AddComponent<AimDot>();
            var dotSo = new SerializedObject(dot);
            Prop(dotSo, "settings").objectReferenceValue = settings;
            dotSo.ApplyModifiedPropertiesWithoutUndo();

            Light light = Object.FindAnyObjectByType<Light>();
            if (light != null) light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            return cam;
        }

        private static void BuildEnvironment()
        {
            Transform env = Empty("Environment", null, Vector3.zero);
            Prim(PrimitiveType.Plane, "Floor", env, new Vector3(0f, -1f, 0f), new Vector3(3f, 1f, 2f),
                Mat("Floor", FloorColor));
        }

        // ---- 가판대 ----
        private static MoneyBox BuildStall(MoldSettings moldSettings, CoolingSettings cooling, Bungeoppang prefab)
        {
            Transform stall = Empty("Stall", null, Vector3.zero);

            Prim(PrimitiveType.Cube, "Counter", stall, new Vector3(0f, -0.5f, 0f), new Vector3(9f, 1f, 2.4f),
                Mat("Counter", CounterColor), keepCollider: true);

            BuildWarmer(stall, new Vector3(-3.7f, 0f, 0f), cooling);

            Transform molds = Empty("Molds", stall, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * MoldSpacing;
                BuildMold(i + 1, molds, new Vector3(x, 0f, 0f), moldSettings, prefab);
            }

            Transform stations = Empty("Stations", stall, Vector3.zero);
            BuildStation(stations, "BatterStation", HandTool.Batter, new Vector3(3.25f, 0.2f, -0.7f), BatterColor);
            BuildStation(stations, "RedBeanStation", HandTool.RedBean, new Vector3(3.25f, 0.2f, 0f), RedBeanColor);
            BuildStation(stations, "CustardStation", HandTool.Custard, new Vector3(3.25f, 0.2f, 0.7f), CustardColor);

            return BuildMoneyBox(stall, new Vector3(4.05f, 0f, 0f));
        }

        // ---- 돈 ----
        /// <summary>돈통: 초록 상자 + 돈이 날아와 들어가는 지점</summary>
        private static MoneyBox BuildMoneyBox(Transform parent, Vector3 pos)
        {
            Transform root = Empty("MoneyBox", parent, pos);
            Prim(PrimitiveType.Cube, "Box", root, new Vector3(0f, 0.15f, 0f), new Vector3(0.6f, 0.3f, 0.6f),
                Mat("MoneyBox", MoneyColor), keepCollider: true);
            Transform drop = Empty("DropPoint", root, new Vector3(0f, 0.35f, 0f));
            var box = root.gameObject.AddComponent<MoneyBox>();

            var so = new SerializedObject(box);
            Prop(so, "dropPoint").objectReferenceValue = drop;
            so.ApplyModifiedPropertiesWithoutUndo();
            return box;
        }

        /// <summary>돈 프리팹: 동전 더미(원기둥). 금액이 클수록 높게 쌓임</summary>
        private static Money BuildMoneyPrefab(MoneySettings settings)
        {
            var root = new GameObject("Money");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.12f, 0f);
            col.size = new Vector3(0.45f, 0.3f, 0.45f);
            var money = root.AddComponent<Money>();

            GameObject coins = Prim(PrimitiveType.Cylinder, "CoinStack", root.transform, new Vector3(0f, 0.025f, 0f),
                new Vector3(0.36f, 0.025f, 0.36f), Mat("Coin", CoinColor));

            var so = new SerializedObject(money);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "coinStack").objectReferenceValue = coins.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, MoneyPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Money>();
        }

        /// <summary>붕어빵 틀: 쇠판 + 물고기 모양 홈 + 손잡이 + 반죽(몸통·꼬리) + 속</summary>
        private static void BuildMold(int index, Transform parent, Vector3 pos, MoldSettings settings, Bungeoppang prefab)
        {
            Transform root = Empty($"Mold{index}", parent, pos);
            var mold = root.gameObject.AddComponent<Mold>();
            var view = root.gameObject.AddComponent<MoldView>();

            Material iron = Mat("MoldIron", IronColor);
            Material cavity = Mat("MoldCavity", CavityColor);

            // 클릭 판정은 쇠판 Collider 하나로
            Prim(PrimitiveType.Cube, "Base", root, new Vector3(0f, 0.05f, 0f), new Vector3(1f, 0.1f, 1.4f),
                iron, keepCollider: true);
            Prim(PrimitiveType.Sphere, "CavityBody", root, new Vector3(0f, 0.1f, 0.1f), new Vector3(0.62f, 0.03f, 0.88f),
                cavity);
            Prim(PrimitiveType.Cube, "CavityTail", root, new Vector3(0f, 0.1f, -0.42f), new Vector3(0.32f, 0.03f, 0.32f),
                cavity, euler: new Vector3(0f, 45f, 0f));
            Prim(PrimitiveType.Cylinder, "Handle", root, new Vector3(0f, 0.08f, -0.95f), new Vector3(0.07f, 0.25f, 0.07f),
                Mat("Wood", WoodColor), euler: new Vector3(90f, 0f, 0f));

            // 반죽: 부모 Y 스케일이 반죽량에 따라 바뀜 (MoldView)
            Material batterMat = Mat("Batter", BatterColor);
            Transform batter = Empty("Batter", root, new Vector3(0f, 0.13f, 0f));
            GameObject body = Prim(PrimitiveType.Sphere, "Body", batter, new Vector3(0f, 0f, 0.1f),
                new Vector3(0.55f, 0.12f, 0.8f), batterMat);
            GameObject tail = Prim(PrimitiveType.Cube, "Tail", batter, new Vector3(0f, 0f, -0.42f),
                new Vector3(0.28f, 0.1f, 0.28f), batterMat, euler: new Vector3(0f, 45f, 0f));
            batter.gameObject.SetActive(false);

            GameObject filling = Prim(PrimitiveType.Sphere, "Filling", root, new Vector3(0f, 0.17f, 0.1f),
                new Vector3(0.25f, 0.08f, 0.3f), Mat("Filling", RedBeanColor));
            filling.SetActive(false);

            var moldSo = new SerializedObject(mold);
            Prop(moldSo, "settings").objectReferenceValue = settings;
            Prop(moldSo, "bungeoppangPrefab").objectReferenceValue = prefab;
            moldSo.ApplyModifiedPropertiesWithoutUndo();

            var viewSo = new SerializedObject(view);
            Prop(viewSo, "mold").objectReferenceValue = mold;
            Prop(viewSo, "batterVisual").objectReferenceValue = batter;
            SerializedProperty renderers = Prop(viewSo, "batterRenderers");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = body.GetComponent<Renderer>();
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = tail.GetComponent<Renderer>();
            Prop(viewSo, "fillingRenderer").objectReferenceValue = filling.GetComponent<Renderer>();
            viewSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildWarmer(Transform parent, Vector3 pos, CoolingSettings cooling)
        {
            Transform root = Empty("Warmer", parent, pos);
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.15f, 0f);
            box.size = new Vector3(1.4f, 0.3f, 1.8f);
            var warmer = root.gameObject.AddComponent<Warmer>();

            Prim(PrimitiveType.Cube, "Box", root, new Vector3(0f, 0.15f, 0f), new Vector3(1.4f, 0.3f, 1.8f),
                Mat("WarmerSteel", SteelColor));
            Prim(PrimitiveType.Cube, "Inside", root, new Vector3(0f, 0.305f, 0f), new Vector3(1.25f, 0.01f, 1.65f),
                Mat("WarmerInside", WarmerInsideColor));
            Transform slotOrigin = Empty("SlotOrigin", root, new Vector3(-0.25f, 0.3f + BungeoppangHalfHeight, -0.4f));

            var so = new SerializedObject(warmer);
            Prop(so, "cooling").objectReferenceValue = cooling;
            Prop(so, "slotOrigin").objectReferenceValue = slotOrigin;
            Prop(so, "columns").intValue = 2;
            Prop(so, "slotSpacing").vector2Value = new Vector2(0.5f, 0.8f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildStation(Transform parent, string name, HandTool tool, Vector3 pos, Color color)
        {
            GameObject go = Prim(PrimitiveType.Cylinder, name, parent, pos, new Vector3(0.5f, 0.2f, 0.5f),
                Mat(name, color), keepCollider: true);
            var station = go.AddComponent<ToolStation>();
            var so = new SerializedObject(station);
            Prop(so, "tool").enumValueIndex = (int)tool;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- 손님 ----
        /// <summary>손님 자리 3개 + 스포너 + 돈 놓기. 손님은 Play 중에 빈 자리로 옴</summary>
        private static MoneyDropper BuildCustomers(CustomerSettings settings, Customer prefab,
            MoneySettings moneySettings, MoneyBox moneyBox, Money moneyPrefab)
        {
            Transform root = Empty("Customers", null, Vector3.zero);
            var spawner = root.gameObject.AddComponent<CustomerSpawner>();

            var seats = new Transform[3];
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i] = Empty($"Seat{i + 1}", root, new Vector3((i - 1) * 2.5f, 0f, 2.4f));
            }

            var so = new SerializedObject(spawner);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "customerPrefab").objectReferenceValue = prefab;
            Prop(so, "spawnOnStart").boolValue = false; // DayManager가 켬
            SerializedProperty seatProp = Prop(so, "seats");
            seatProp.arraySize = seats.Length;
            for (int i = 0; i < seats.Length; i++)
                seatProp.GetArrayElementAtIndex(i).objectReferenceValue = seats[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // 손님이 떠나면 자리 앞 가판대 끝에 돈을 놓음
            var dropper = root.gameObject.AddComponent<MoneyDropper>();
            var dso = new SerializedObject(dropper);
            Prop(dso, "settings").objectReferenceValue = moneySettings;
            Prop(dso, "spawner").objectReferenceValue = spawner;
            Prop(dso, "moneyBox").objectReferenceValue = moneyBox;
            Prop(dso, "moneyPrefab").objectReferenceValue = moneyPrefab;
            Prop(dso, "counterTopY").floatValue = 0f;
            dso.ApplyModifiedPropertiesWithoutUndo();
            return dropper;
        }

        /// <summary>손님 프리팹: 캡슐 몸 + 인내심 막대 + 주문 아이콘 자리</summary>
        private static Customer BuildCustomerPrefab(CustomerSettings settings, MoldSettings moldSettings)
        {
            var root = new GameObject("Customer");
            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 2f;
            var customer = root.AddComponent<Customer>();
            var view = root.AddComponent<CustomerView>();

            GameObject body = Prim(PrimitiveType.Capsule, "Body", root.transform, Vector3.zero,
                new Vector3(0.8f, 1f, 0.8f), Mat("Customer", CustomerColor));
            GameObject bar = Prim(PrimitiveType.Cube, "PatienceBar", root.transform, new Vector3(0f, 1.2f, 0f),
                new Vector3(0.8f, 0.07f, 0.07f), Mat("PatienceBar", Color.white));
            Transform orderAnchor = Empty("OrderAnchor", root.transform, new Vector3(0f, 1.5f, 0f));

            var so = new SerializedObject(customer);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "moldSettings").objectReferenceValue = moldSettings;
            so.ApplyModifiedPropertiesWithoutUndo();

            var viewSo = new SerializedObject(view);
            Prop(viewSo, "customer").objectReferenceValue = customer;
            Prop(viewSo, "bodyRenderer").objectReferenceValue = body.GetComponent<Renderer>();
            Prop(viewSo, "orderAnchor").objectReferenceValue = orderAnchor;
            Prop(viewSo, "patienceBar").objectReferenceValue = bar.transform;
            Prop(viewSo, "patienceBarRenderer").objectReferenceValue = bar.GetComponent<Renderer>();
            viewSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CustomerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Customer>();
        }

        private static InteractionController BuildInput(Camera cam)
        {
            Transform root = Empty("Input", null, Vector3.zero);
            var input = root.gameObject.AddComponent<InteractionController>();
            var so = new SerializedObject(input);
            Prop(so, "cam").objectReferenceValue = cam;
            Prop(so, "counterHeight").floatValue = BungeoppangHalfHeight;
            so.ApplyModifiedPropertiesWithoutUndo();
            return input;
        }

        // 1인칭 카메라 ↔ 입력: 입력이 꺼지면 커서 보이기, 커서가 고정되면 조준점으로 조작
        private static void LinkCameraAndInput(Camera cam, InteractionController input)
        {
            var look = cam.GetComponent<FirstPersonCamera>();
            var lookSo = new SerializedObject(look);
            Prop(lookSo, "input").objectReferenceValue = input;
            lookSo.ApplyModifiedPropertiesWithoutUndo();
            var inputSo = new SerializedObject(input);
            Prop(inputSo, "look").objectReferenceValue = look;
            inputSo.ApplyModifiedPropertiesWithoutUndo();
            var dotSo = new SerializedObject(cam.GetComponent<AimDot>());
            Prop(dotSo, "input").objectReferenceValue = input;
            dotSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- 하루 진행 ----
        private static void BuildGame(DaySettings settings, UpgradeSettings upgradeSettings, CustomerSpawner spawner, MoneyBox moneyBox,
            MoneyDropper dropper, InteractionController input)
        {
            Transform root = Empty("Game", null, Vector3.zero);
            var day = root.gameObject.AddComponent<DayManager>();
            var so = new SerializedObject(day);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "spawner").objectReferenceValue = spawner;
            Prop(so, "moneyBox").objectReferenceValue = moneyBox;
            Prop(so, "moneyDropper").objectReferenceValue = dropper;
            Prop(so, "input").objectReferenceValue = input;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 업그레이드 3택 1 (하루 결과 뒤)
            var upgrades = root.gameObject.AddComponent<UpgradeManager>();
            var uso = new SerializedObject(upgrades);
            Prop(uso, "settings").objectReferenceValue = upgradeSettings;
            Prop(uso, "dayManager").objectReferenceValue = day;
            uso.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- 붕어빵 프리팹 ----
        private static Bungeoppang BuildBungeoppangPrefab(CoolingSettings cooling)
        {
            var root = new GameObject("Bungeoppang");
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(0.5f, 0.18f, 0.9f);
            var b = root.AddComponent<Bungeoppang>();
            root.AddComponent<BungeoppangView>();

            Material mat = Mat("Bungeoppang", BakedColor);
            Prim(PrimitiveType.Sphere, "Body", root.transform, new Vector3(0f, 0f, 0.08f),
                new Vector3(0.45f, 0.14f, 0.65f), mat);
            Prim(PrimitiveType.Cube, "Tail", root.transform, new Vector3(0f, 0f, -0.34f),
                new Vector3(0.24f, 0.09f, 0.24f), mat, euler: new Vector3(0f, 45f, 0f));

            var so = new SerializedObject(b);
            Prop(so, "cooling").objectReferenceValue = cooling;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BungeoppangPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Bungeoppang>();
        }

        // ---- 도우미 ----
        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos,
            Vector3 localScale, Material mat, bool keepCollider = false, Vector3? euler = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = euler ?? Vector3.zero;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Transform Empty(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static Material Mat(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }

        private static SerializedProperty Prop(SerializedObject so, string name)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null)
                throw new System.InvalidOperationException(
                    $"[게임 씬] {so.targetObject.GetType().Name}에 '{name}' 필드가 없어요. 스크립트 필드 이름을 확인하세요.");
            return p;
        }
    }
}
