using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 메뉴 Bungeoppang > 게임 씬에 적용
    /// 게임 씬(Assets/Scenes/SampleScene.unity)에 로우폴리 포장마차를 배치하고 스크립트까지 연결함.
    /// 모델(메시·재질)은 LowPolyModels가 코드로 만들어 Assets/Prefabs/LowPoly에 저장.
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
        private const string BungeoppangPrefabPath = "Assets/Prefabs/Bungeoppang.prefab";
        private const string CustomerPrefabPath = "Assets/Prefabs/Customer.prefab";
        private const string MoneyPrefabPath = "Assets/Prefabs/Money.prefab";

        /// <summary>이 스크립트가 관리하는 최상위 오브젝트 이름. 다시 적용하면 이것만 지우고 새로 만듦</summary>
        // "CustomerSeats"는 예전 이름 (도형만 있던 손님 자리). 다시 적용할 때 지우려고 남겨둠
        private static readonly string[] ManagedRoots = { "Environment", "Stall", "Customers", "CustomerSeats", "Input", "Game", "Audio", "Effects", "GameUI", "Home", "Cat", "Helper", "NewsPhoto" };

        // 가판대 윗면 = y 0
        private const float MoldSpacing = 1.4f;
        private const float BungeoppangHalfHeight = 0.08f;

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

            L.BeginBuild();
            var moldSettings = LoadOrCreate<MoldSettings>($"{DataFolder}/MoldSettings.asset");
            var cooling = LoadOrCreate<CoolingSettings>($"{DataFolder}/CoolingSettings.asset");
            var customerSettings = LoadOrCreate<CustomerSettings>($"{DataFolder}/CustomerSettings.asset");
            var moneySettings = LoadOrCreate<MoneySettings>($"{DataFolder}/MoneySettings.asset");
            var daySettings = LoadOrCreate<DaySettings>($"{DataFolder}/DaySettings.asset");
            var upgradeSettings = LoadOrCreate<UpgradeSettings>($"{DataFolder}/UpgradeSettings.asset");
            var cameraSettings = LoadOrCreate<CameraSettings>($"{DataFolder}/CameraSettings.asset");
            var toonSettings = LoadOrCreate<ToonSettings>($"{DataFolder}/ToonSettings.asset");
            var soundSettings = LoadOrCreate<SoundSettings>($"{DataFolder}/SoundSettings.asset");
            var uiSettings = LoadOrCreate<GameUISettings>($"{DataFolder}/GameUISettings.asset");
            var lightingSettings = LoadOrCreate<StallLightingSettings>($"{DataFolder}/StallLightingSettings.asset");
            var effectSettings = LoadOrCreate<EffectSettings>($"{DataFolder}/EffectSettings.asset");
            var reputationSettings = LoadOrCreate<ReputationSettings>($"{DataFolder}/ReputationSettings.asset");
            var homeSettings = LoadOrCreate<HomeSettings>($"{DataFolder}/HomeSettings.asset");
            var stallUpgradeSettings = LoadOrCreate<StallUpgradeSettings>($"{DataFolder}/StallUpgradeSettings.asset");
            var catSettings = LoadOrCreate<CatSettings>($"{DataFolder}/CatSettings.asset");
            var helperSettings = LoadOrCreate<HelperSettings>($"{DataFolder}/HelperSettings.asset");
            var reviewSettings = LoadOrCreate<ReviewSettings>($"{DataFolder}/ReviewSettings.asset");
            var regularSettings = LoadOrCreate<RegularSettings>($"{DataFolder}/RegularSettings.asset");
            var newsSettings = LoadOrCreate<NewspaperSettings>($"{DataFolder}/NewspaperSettings.asset");
            var bookSettings = LoadOrCreate<BreadBookSettings>($"{DataFolder}/BreadBookSettings.asset");
            EnsureFolder("Assets", "Audio"); // 소리 파일 넣는 곳 (사운드 자동 연결 메뉴가 읽음)
            Bungeoppang bungeoppangPrefab = BuildBungeoppangPrefab(cooling);
            Customer customerPrefab = BuildCustomerPrefab(customerSettings, moldSettings);
            Money moneyPrefab = BuildMoneyPrefab(moneySettings);
            if (moldSettings == null || cooling == null || customerSettings == null || moneySettings == null || daySettings == null || upgradeSettings == null || cameraSettings == null || toonSettings == null || soundSettings == null || uiSettings == null || lightingSettings == null || effectSettings == null ||
                bungeoppangPrefab == null || customerPrefab == null || moneyPrefab == null)
                throw new System.InvalidOperationException("[게임 씬] 설정 에셋이나 붕어빵 프리팹을 불러오지 못했어요.");
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (System.Array.IndexOf(ManagedRoots, root.name) >= 0) Object.DestroyImmediate(root);
            }

            Camera cam = SetupCameraAndLight(cameraSettings);
            BuildEnvironment(toonSettings, lightingSettings, cam);
            MoneyBox moneyBox = BuildStall(moldSettings, cooling, bungeoppangPrefab);
            MoneyDropper dropper = BuildCustomers(customerSettings, customerPrefab, moneySettings, moneyBox, moneyPrefab);
            InteractionController input = BuildInput(cam);
            LinkCameraAndInput(cam, input);
            BuildChangeTray(moneySettings, dropper, input);
            var spawner = dropper.GetComponent<CustomerSpawner>();
            UpgradeManager upgrades = BuildGame(daySettings, upgradeSettings, spawner, moneyBox, dropper, input);
            var day = upgrades.GetComponent<DayManager>();
            LinkLightingToDay(day);
            RushHour rush = AddRushHour(day, spawner);
            FlipCombo combo = AddFlipCombo(day, moneyBox);
            Weather weather = AddWeather(day);
            NewMenu newMenu = AddNewMenu(day, spawner);
            StreetCat cat = CatBuilder.Build(catSettings, day);
            StallHelper helper = HelperBuilder.Build(helperSettings, day, spawner, dropper, cat, out HelperAdvice helperAdvice);
            Regulars regulars = RegularBuilder.Build(regularSettings, day, spawner);
            Reputation reputation = AddReputation(reputationSettings, day, spawner, cat, regulars);
            SoundPlayer sound = BuildAudio(soundSettings, day, upgrades, spawner, moneyBox, dropper, input, rush, combo, weather, newMenu,
                cam.GetComponent<FirstPersonCamera>());
            BuildEffects(effectSettings, moneyBox, dropper, weather);
            HomeTrip home = HomeBuilder.Build(homeSettings, day, input, cam.GetComponent<FirstPersonCamera>(), out HomeShop shop);
            StallWorkshop workshop = WorkshopBuilder.Build(home.transform, stallUpgradeSettings, shop, input, day, out AutoMachine machine);
            CatFriend friend = CatBuilder.BuildFriend(catSettings, cat, day, home, cam.transform);
            ReviewBook reviews = ReviewPhoneBuilder.AddBook(reviewSettings, moldSettings, day, spawner, reputation, cat, weather, workshop);
            ReviewPhone phone = ReviewPhoneBuilder.Build(home, reviews, input);
            BreadBoard breadBoard = BreadBoardBuilder.Build(bookSettings, moldSettings, day, home, input);
            NewsReporter news = NewspaperBuilder.Build(newsSettings, moldSettings, stallUpgradeSettings, day, spawner, reputation, combo, friend, cat, helper, workshop, shop, reviews, regulars);
            GamePause pause = AddPause(day, cam.GetComponent<FirstPersonCamera>(), workshop, phone, breadBoard);
            PresenterKeys presenter = AddPresenterKeys(day, spawner, moneyBox, pause, home);
            BuildGameUI(uiSettings, day, upgrades, moneyBox, input, cam.GetComponent<FirstPersonCamera>(), sound,
                spawner, dropper, moldSettings, pause, presenter, rush, combo, weather, newMenu, reputation, home, cat, friend, shop, workshop, phone, breadBoard, news, regulars, machine, helper, helperAdvice);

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

            // 계단 현상 제거 (외곽선·처마 끝이 매끈하게)
            UniversalAdditionalCameraData extra = cam.GetUniversalAdditionalCameraData();
            extra.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            extra.antialiasingQuality = AntialiasingQuality.High;
            EditorUtility.SetDirty(extra);

            // 방향(달빛)·색은 StallLighting이 StallLightingSettings로 정함
            return cam;
        }

        /// <summary>색 보정 (대비·채도·따뜻한 밝은 곳과 푸른 그림자·빛 번짐). 수치는 Assets/Data/ColorVolume 프로필, 있으면 그대로 씀</summary>
        private static void BuildColorVolume(Transform env)
        {
            const string path = DataFolder + "/ColorVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var color = AddEffect<ColorAdjustments>(profile);
                color.postExposure.Override(0.18f);
                color.contrast.Override(10f);
                color.saturation.Override(4f);
                var split = AddEffect<SplitToning>(profile);
                split.shadows.Override(new Color(0.4f, 0.45f, 0.62f));
                split.highlights.Override(new Color(0.56f, 0.51f, 0.44f));
                split.balance.Override(-10f);
                var balance = AddEffect<WhiteBalance>(profile);
                balance.temperature.Override(-10f);
                var bloom = AddEffect<Bloom>(profile);
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(0.55f);
                bloom.scatter.Override(0.62f);
                var vignette = AddEffect<Vignette>(profile);
                vignette.intensity.Override(0.24f);
                vignette.smoothness.Override(0.45f);
                AssetDatabase.SaveAssets();
            }
            Transform t = Empty("ColorVolume", env, Vector3.zero);
            var volume = t.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f; // 씬의 기본 볼륨보다 먼저
            volume.sharedProfile = profile;
        }

        private static T AddEffect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T effect = profile.Add<T>();
            effect.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }

        // 거리(인도·차도·건너편 건물) + 포장마차 천막. 장식이라 Collider 없음
        private static void BuildEnvironment(ToonSettings toonSettings, StallLightingSettings lightingSettings, Camera cam)
        {
            Transform env = Empty("Environment", null, Vector3.zero);
            // 툰 셰이더 공통 수치(명암·외곽선)를 전역 값으로 넣는 컴포넌트
            var toon = env.gameObject.AddComponent<ToonLook>();
            var toonSo = new SerializedObject(toon);
            Prop(toonSo, "settings").objectReferenceValue = toonSettings;
            toonSo.ApplyModifiedPropertiesWithoutUndo();
            toon.Apply();
            BuildColorVolume(env);
            Material sidewalk = L.Mat("Sidewalk", L.Sidewalk, outline: 0f);
            // 가판대 뒤쪽까지 넓게 (집에 가는 길에는 뒤를 돌아볼 수 있음)
            L.Part("Sidewalk", env, L.Cube, sidewalk, new Vector3(0f, -1.05f, -5f), scale: new Vector3(60f, 0.1f, 18f));
            L.Part("Curb", env, L.Cube, L.Mat("Curb", L.TarpLight * 0.85f), new Vector3(0f, -1.06f, 4.1f), scale: new Vector3(60f, 0.12f, 0.25f));
            L.Part("Street", env, L.Cube, L.Mat("Asphalt", L.Asphalt, outline: 0f), new Vector3(0f, -1.15f, 7.5f), scale: new Vector3(60f, 0.1f, 7f));
            L.Part("FarSidewalk", env, L.Cube, sidewalk, new Vector3(0f, -1.05f, 16f), scale: new Vector3(60f, 0.1f, 10f));
            Material lane = L.Mat("LaneMark", L.TarpLight, outline: 0f);
            for (int i = -6; i <= 6; i++)
                L.Part("LaneMark", env, L.Cube, lane, new Vector3(i * 4f, -1.095f, 7.5f), scale: new Vector3(2f, 0.01f, 0.15f));
            L.Part("BuildingsA", env, L.Buildings(false), L.Mat("Building", L.Building));
            L.Part("BuildingsB", env, L.Buildings(true), L.Mat("BuildingAlt", L.BuildingAlt));
            L.Part("Windows", env, L.BuildingWindows, L.Mat("Window", L.Window, emissive: true));
            L.Part("Doors", env, L.BuildingDoors, L.Mat("Door", L.Door));
            // 가판대 뒤쪽 건물: 같은 모델을 돌려서 (앞면 z -8.5)
            Transform behind = Empty("BuildingsBehind", env, new Vector3(0f, 0f, 3.5f));
            behind.localEulerAngles = new Vector3(0f, 180f, 0f);
            L.Part("BuildingsA", behind, L.Buildings(false), L.Mat("Building", L.Building));
            L.Part("BuildingsB", behind, L.Buildings(true), L.Mat("BuildingAlt", L.BuildingAlt));
            L.Part("Windows", behind, L.BuildingWindows, L.Mat("Window", L.Window, emissive: true));
            L.Part("Doors", behind, L.BuildingDoors, L.Mat("Door", L.Door));
            StreetBuilder.DressBuildings(env);
            StreetBuilder.DressBuildings(behind);
            StreetBuilder.DressStreet(env);
            // 가로등: 길 건너편 인도, 팔이 차도 쪽(-Z)으로 나옴. 천막 처마 밑으로 보이는 높이
            var streetLights = new System.Collections.Generic.List<Light>();
            foreach (float x in new[] { -4.2f, 4.2f })
            {
                GameObject lamp = L.Part("StreetLamp", env, L.StreetLamp, PoleMat(), new Vector3(x, 0f, 11.4f));
                L.Part("Glow", lamp.transform, L.StreetLampGlow, BulbMat());
                streetLights.Add(PointLight("Light", lamp.transform, new Vector3(0f, 2.6f, -0.75f)));
            }

            // 포장마차 천막: 기둥 4개 + 박공 지붕 + 줄무늬 처마 + 전구
            Transform tent = Empty("Tent", env, Vector3.zero);
            Material pole = L.Mat("Pole", L.Pole, 0.4f);
            foreach (float x in new[] { -4.95f, 4.95f })
            foreach (float z in new[] { -2.7f, 1.8f })
                L.Part("Pole", tent, L.Rod6, pole, new Vector3(x, 0.75f, z), scale: new Vector3(0.1f, 3.5f, 0.1f));
            L.Part("Roof", tent, L.TentRoof, L.Mat("Tarp", L.Tarp));
            L.Part("ValanceA", tent, L.TentValance(false), L.Mat("Tarp", L.Tarp));
            L.Part("ValanceB", tent, L.TentValance(true), L.Mat("TarpLight", L.TarpLight));
            StreetBuilder.DressTent(tent);
            Material bulb = BulbMat();
            var bulbLights = new System.Collections.Generic.List<Light>();
            foreach (float x in new[] { -2.8f, 0f, 2.8f })
            {
                L.Part("Cord", tent, L.Rod6, pole, new Vector3(x, 2.83f, -0.45f), scale: new Vector3(0.015f, 0.4f, 0.015f));
                L.Part("Bulb", tent, L.Sphere, bulb, new Vector3(x, 2.58f, -0.45f), scale: Vector3.one * 0.14f);
                // 전구 빛: 전구 살짝 아래 (전구 자체가 그림자를 막지 않게)
                bulbLights.Add(PointLight("Light", tent, new Vector3(x, 2.45f, -0.45f)));
            }
            // 천막은 그림자를 만들지 않음 (가판대 전체가 어두워지지 않게)
            foreach (Renderer r in tent.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 밤 조명: 달빛(씬의 Directional Light)·환경광·안개·밤하늘·전구·가로등 (수치는 StallLightingSettings)
            var lighting = env.gameObject.AddComponent<StallLighting>();
            var lso = new SerializedObject(lighting);
            Prop(lso, "settings").objectReferenceValue = lightingSettings;
            Prop(lso, "moon").objectReferenceValue = FindDirectionalLight();
            Prop(lso, "cam").objectReferenceValue = cam;
            SetArray(Prop(lso, "bulbs"), bulbLights);
            SetArray(Prop(lso, "streetLamps"), streetLights);
            lso.ApplyModifiedPropertiesWithoutUndo();
            lighting.Apply();
        }

        // ---- 가판대 ----
        private static MoneyBox BuildStall(MoldSettings moldSettings, CoolingSettings cooling, Bungeoppang prefab)
        {
            Transform stall = Empty("Stall", null, Vector3.zero);

            // 가판대: 윗면 y 0. Collider는 예전 상자 크기 그대로
            Transform counter = Empty("Counter", stall, Vector3.zero);
            var counterCol = counter.gameObject.AddComponent<BoxCollider>();
            counterCol.center = new Vector3(0f, -0.5f, 0f);
            counterCol.size = new Vector3(9f, 1f, 2.4f);
            Material counterTop = L.Mat("CounterTop", L.CounterTop);
            L.Part("Body", counter, L.Cube, L.Mat("CounterWood", L.CounterWood), new Vector3(0f, -0.55f, 0f), scale: new Vector3(8.9f, 0.9f, 2.3f));
            L.Part("Top", counter, L.CounterPlanks, counterTop);
            L.Part("Posts", counter, L.CounterPosts, counterTop);
            foreach (float y in new[] { -0.38f, -0.72f })
                L.Part("Plank", counter, L.Cube, counterTop, new Vector3(0f, y, -1.155f), scale: new Vector3(8.9f, 0.03f, 0.02f));

            BuildWarmer(stall, new Vector3(-3.7f, 0f, 0f), cooling);

            Transform molds = Empty("Molds", stall, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * MoldSpacing;
                BuildMold(i + 1, molds, new Vector3(x, 0f, 0f), moldSettings, prefab);
            }

            Transform stations = Empty("Stations", stall, Vector3.zero);
            // 네 통을 한 줄로 (고구마 통은 새 메뉴 날까지 NewMenu가 숨김)
            BuildStation(stations, "BatterStation", HandTool.Batter, new Vector3(3.25f, 0f, -0.84f), L.Batter);
            BuildStation(stations, "RedBeanStation", HandTool.RedBean, new Vector3(3.25f, 0f, -0.28f), L.RedBean);
            BuildStation(stations, "CustardStation", HandTool.Custard, new Vector3(3.25f, 0f, 0.28f), L.Custard);
            BuildStation(stations, "SweetPotatoStation", HandTool.SweetPotato, new Vector3(3.25f, 0f, 0.84f), L.SweetPotato);

            return BuildMoneyBox(stall, new Vector3(4.05f, 0f, 0f));
        }

        // ---- 거스름돈 ----
        /// <summary>
        /// 거스름돈 접시: 가판대 손님 쪽 끝, 틀 3·4 앞(손님 자리 2·3 사이 = 돈이 안 놓이는 곳)에 1,000원 지폐 / 500원 / 100원 더미 + ChangeMaker.
        /// 돈통 옆은 재료 통에 가리거나 고개 돌리는 한계(55°) 밖이라 여기에 둠
        /// </summary>
        private static void BuildChangeTray(MoneySettings settings, MoneyDropper dropper, InteractionController input)
        {
            Transform stall = GameObject.Find("Stall").transform;
            Transform root = Empty("ChangeTray", stall, new Vector3(1.25f, 0f, 0.97f));
            L.Part("Tray", root, L.Cube, L.Mat("Wood", L.Wood), new Vector3(0f, 0.015f, 0f), scale: new Vector3(0.98f, 0.03f, 0.4f));

            Material blue = L.Mat("BillBlue", L.BillBlue, 0.2f);
            Material silver = L.Mat("Silver", L.Silver, 0.6f);
            Transform thousand = ChangeStack(root, "Change1000", 1000, -0.33f);
            for (int i = 0; i < 5; i++)
                L.Part("Bill", thousand, L.Cube, blue, new Vector3(0f, 0.04f + i * 0.022f, 0f), new Vector3(0f, i * 6f - 12f, 0f),
                    new Vector3(0.25f, 0.02f, 0.14f));
            Transform five = ChangeStack(root, "Change500", 500, 0f);
            for (int i = 0; i < 4; i++)
                L.Part("Coin", five, L.Cylinder10, silver, new Vector3(i % 2 == 0 ? -0.035f : 0.04f, 0.045f + (i / 2) * 0.05f, i % 2 == 0 ? 0f : 0.03f),
                    scale: new Vector3(0.15f, 0.024f, 0.15f));
            Transform hundred = ChangeStack(root, "Change100", 100, 0.33f);
            for (int i = 0; i < 6; i++)
                L.Part("Coin", hundred, L.Cylinder10, silver, new Vector3(i % 2 == 0 ? -0.03f : 0.035f, 0.04f + (i / 2) * 0.036f, i % 2 == 0 ? 0f : 0.025f),
                    scale: new Vector3(0.11f, 0.018f, 0.11f));

            var maker = root.gameObject.AddComponent<ChangeMaker>();
            var so = new SerializedObject(maker);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "moneyDropper").objectReferenceValue = dropper;
            so.ApplyModifiedPropertiesWithoutUndo();

            var inputSo = new SerializedObject(input);
            Prop(inputSo, "changeMaker").objectReferenceValue = maker;
            inputSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform ChangeStack(Transform tray, string name, int value, float x)
        {
            Transform t = Empty(name, tray, new Vector3(x, 0f, 0f));
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.1f, 0f);
            col.size = new Vector3(0.27f, 0.22f, 0.38f);
            var coin = t.gameObject.AddComponent<ChangeCoin>();
            var so = new SerializedObject(coin);
            Prop(so, "value").intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return t;
        }

        // ---- 돈 ----
        /// <summary>돈통: 초록 금고 상자 + 동전 구멍 + 돈이 날아와 들어가는 지점</summary>
        private static MoneyBox BuildMoneyBox(Transform parent, Vector3 pos)
        {
            Transform root = Empty("MoneyBox", parent, pos);
            Transform boxT = Empty("Box", root, Vector3.zero);
            var boxCol = boxT.gameObject.AddComponent<BoxCollider>();
            boxCol.center = new Vector3(0f, 0.15f, 0f);
            boxCol.size = new Vector3(0.6f, 0.3f, 0.6f);
            L.Part("Body", boxT, L.CashBoxBody, L.Mat("CashBox", L.CashBox, 0.3f));
            L.Part("Lid", boxT, L.CashBoxLidMesh, L.Mat("CashBoxLid", L.CashBoxLid, 0.3f));
            L.Part("Slot", boxT, L.Cube, L.Mat("Dark", L.Dark, outline: 0f), new Vector3(0f, 0.3f, 0f), scale: new Vector3(0.28f, 0.01f, 0.05f));
            L.Part("Trim", boxT, L.CashBoxTrim, L.Mat("MoldIron", L.Iron, 0.35f));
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

            // 기본 Cylinder와 같은 크기의 10각 기둥이라 Money의 높이 조절이 그대로 맞음
            GameObject coins = L.Part("CoinStack", root.transform, L.Cylinder10, L.Mat("Coin", L.Coin, 0.55f),
                new Vector3(0f, 0.025f, 0f), scale: new Vector3(0.36f, 0.025f, 0.36f));

            // 지폐로 낸 돈: 동전 대신 접힌 지폐 (Money가 켜고 끔)
            Transform bill = Empty("Bill", root.transform, Vector3.zero);
            L.Part("Paper", bill, L.Cube, L.Mat("Bill", L.Bill, 0.2f), new Vector3(0f, 0.012f, 0f), new Vector3(0f, 12f, 0f),
                new Vector3(0.38f, 0.024f, 0.19f));
            L.Part("Ink", bill, L.Cube, L.Mat("BillInk", L.BillInk, 0.2f, outline: 0f), new Vector3(0f, 0.025f, 0f), new Vector3(0f, 12f, 0f),
                new Vector3(0.12f, 0.004f, 0.12f));
            bill.gameObject.SetActive(false);

            var so = new SerializedObject(money);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "coinStack").objectReferenceValue = coins.transform;
            Prop(so, "bill").objectReferenceValue = bill.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, MoneyPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Money>();
        }

        /// <summary>붕어빵 틀: 쇠판 + 물고기 홈 + 경첩 + 나무 손잡이 + 반죽(물고기) + 속</summary>
        private static void BuildMold(int index, Transform parent, Vector3 pos, MoldSettings settings, Bungeoppang prefab)
        {
            Transform root = Empty($"Mold{index}", parent, pos);
            var mold = root.gameObject.AddComponent<Mold>();
            var view = root.gameObject.AddComponent<MoldView>();

            // 클릭 판정은 쇠판 크기 Collider 하나로
            Transform baseT = Empty("Base", root, Vector3.zero);
            var baseCol = baseT.gameObject.AddComponent<BoxCollider>();
            baseCol.center = new Vector3(0f, 0.05f, 0f);
            baseCol.size = new Vector3(1f, 0.1f, 1.4f);
            EquipmentModels.Mold(EquipmentRoot(baseT), 0); // 강화하면 WorkshopBuilder가 만든 단계 모델로 바뀜

            // 반죽: 부모 Y 스케일이 반죽량에 따라 바뀜 (MoldView)
            Transform batter = Empty("Batter", root, new Vector3(0f, 0.13f, 0f));
            GameObject body = L.Part("Body", batter, L.Fish, L.Mat("Batter", L.Batter), scale: new Vector3(1f, 0.8f, 0.98f));
            batter.gameObject.SetActive(false);

            GameObject filling = L.Part("Filling", root, L.Sphere, L.Mat("Filling", L.RedBean),
                new Vector3(0f, 0.17f, 0.08f), scale: new Vector3(0.25f, 0.08f, 0.3f));
            filling.SetActive(false);

            var moldSo = new SerializedObject(mold);
            Prop(moldSo, "settings").objectReferenceValue = settings;
            Prop(moldSo, "bungeoppangPrefab").objectReferenceValue = prefab;
            moldSo.ApplyModifiedPropertiesWithoutUndo();

            var viewSo = new SerializedObject(view);
            Prop(viewSo, "mold").objectReferenceValue = mold;
            Prop(viewSo, "batterVisual").objectReferenceValue = batter;
            SerializedProperty renderers = Prop(viewSo, "batterRenderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = body.GetComponent<Renderer>();
            Prop(viewSo, "fillingRenderer").objectReferenceValue = filling.GetComponent<Renderer>();
            viewSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 장비 모델이 들어가는 곳: Equipment/Tier0 (처음 모습). 다음 단계 모델은 WorkshopBuilder가 옆에 만듦
        private static Transform EquipmentRoot(Transform parent) =>
            Empty("Tier0", Empty("Equipment", parent, Vector3.zero), Vector3.zero);

        private static void BuildWarmer(Transform parent, Vector3 pos, CoolingSettings cooling)
        {
            Transform root = Empty("Warmer", parent, pos);
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.15f, 0f);
            box.size = new Vector3(1.4f, 0.3f, 1.8f);
            var warmer = root.gameObject.AddComponent<Warmer>();

            EquipmentModels.Warmer(EquipmentRoot(root), 0);
            Transform slotOrigin = Empty("SlotOrigin", root, new Vector3(-0.25f, 0.3f + BungeoppangHalfHeight, -0.4f));

            var so = new SerializedObject(warmer);
            Prop(so, "cooling").objectReferenceValue = cooling;
            Prop(so, "slotOrigin").objectReferenceValue = slotOrigin;
            Prop(so, "columns").intValue = 2;
            Prop(so, "slotSpacing").vector2Value = new Vector2(0.5f, 0.8f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>재료 통: 도자기 그릇 + 내용물(색). 반죽 통에는 국자</summary>
        private static void BuildStation(Transform parent, string name, HandTool tool, Vector3 pos, Color color)
        {
            Transform root = Empty(name, parent, pos);
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.2f, 0f);
            col.size = new Vector3(0.52f, 0.4f, 0.52f);
            L.Part("Bowl", root, L.Bowl, L.Mat("Ceramic", L.Ceramic, 0.45f));
            L.Part("Band", root, L.BowlBand, L.Mat("BowlBlue", L.BowlBlue, 0.45f, outline: 0f));
            L.Part("Fill", root, L.BowlFill, L.Mat($"{name}Fill", color, 0.3f, outline: 0f), new Vector3(0f, 0.26f, 0f));
            if (tool == HandTool.RedBean)
                L.Part("Beans", root, L.BeanTopping, L.Mat("BeanDark", L.BeanDark, 0.4f, outline: 0f), new Vector3(0f, 0.27f, 0f));
            if (tool == HandTool.SweetPotato)
                L.Part("Chunks", root, L.BeanTopping, L.Mat("SweetPotatoChunk", L.SweetPotatoChunk, 0.3f, outline: 0f), new Vector3(0f, 0.27f, 0f),
                    new Vector3(0f, 40f, 0f), new Vector3(1.3f, 1.4f, 1.3f));
            if (tool == HandTool.Batter)
            {
                L.Part("Ladle", root, L.Rod6, L.Mat("Wood", L.Wood), new Vector3(0.1f, 0.42f, 0.02f), new Vector3(0f, 0f, -35f),
                    new Vector3(0.035f, 0.42f, 0.035f));
                L.Part("LadleCup", root, L.Sphere, L.Mat("WarmerSteel", L.Steel, 0.5f), new Vector3(-0.02f, 0.27f, 0.02f),
                    scale: new Vector3(0.11f, 0.06f, 0.11f));
            }
            var station = root.gameObject.AddComponent<ToolStation>();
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

        /// <summary>손님 프리팹: 털모자 쓴 사람(외투 색 = 기분). 주문 말풍선·인내심은 GameUI가 화면에 그림 (T19)</summary>
        private static Customer BuildCustomerPrefab(CustomerSettings settings, MoldSettings moldSettings)
        {
            var root = new GameObject("Customer");
            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 2f;
            var customer = root.AddComponent<Customer>();
            var view = root.AddComponent<CustomerView>();

            // 발 y -1 ~ 모자 꼭대기 약 0.93 (Collider 캡슐 안). 관절(CustomerMotion이 돌림): 몸통(허리)·머리(목)·팔(어깨)·다리(엉덩이)
            const float waist = -0.42f, neck = 0.42f, eyeLine = 0.592f;
            Transform model = Empty("Model", root.transform, Vector3.zero);
            Transform torso = Empty("Torso", model, new Vector3(0f, waist, 0f));
            Transform torsoParts = Empty("Parts", torso, new Vector3(0f, -waist, 0f)); // 메시는 손님 가운데 기준
            Transform head = Empty("Head", torsoParts, new Vector3(0f, neck, 0f));
            Transform headParts = Empty("Parts", head, new Vector3(0f, -neck, 0f));
            Transform eyes = Empty("Eyes", headParts, new Vector3(0f, eyeLine, 0f));

            Material coat = L.Mat("Coat", L.Coat), knit = L.Mat("Beanie", L.Beanie), dark = L.Mat("Dark", L.Dark, outline: 0f);
            GameObject body = L.Part("Body", torsoParts, L.CustomerBody, coat);
            GameObject scarf = L.Part("Scarf", torsoParts, L.CustomerScarf, L.Mat("Scarf", L.Scarf));
            GameObject buttons = L.Part("Buttons", torsoParts, L.CustomerButtons, dark);
            var arms = new Transform[2];
            var legs = new Transform[2];
            var sleeves = new GameObject[2];
            var mittens = new GameObject[2];
            var pants = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                string lr = i == 0 ? "L" : "R";
                arms[i] = Empty($"Arm{lr}", torsoParts, new Vector3(side * 0.33f, 0.3f, 0f));
                arms[i].localEulerAngles = new Vector3(0f, 0f, side * 10f);
                sleeves[i] = L.Part("Sleeve", arms[i], L.CustomerArm, coat);
                mittens[i] = L.Part("Mitten", arms[i], L.CustomerMitten, knit);
                legs[i] = Empty($"Leg{lr}", model, new Vector3(side * 0.12f, -0.4f, 0f));
                pants[i] = L.Part("Pants", legs[i], L.CustomerLeg, L.Mat("Pants", L.Pants));
                L.Part("Shoe", legs[i], L.CustomerShoe, L.Mat("Door", L.Door));
            }
            // 받은 붕어빵: 손끝에 머리를 위로 해서 듦
            GameObject bread = L.Part("HeldBread", arms[1], L.Fish, L.Mat("Bungeoppang", L.Baked, 0.3f),
                new Vector3(0f, -0.7f, -0.05f), new Vector3(0f, 0f, 90f), Vector3.one * 0.36f);
            bread.SetActive(false);

            L.Part("Face", headParts, L.CustomerHead, L.Mat("Skin", L.Skin));
            L.Part("Nose", headParts, L.CustomerNose, L.Mat("Nose", new Color(1f, 0.74f, 0.62f), outline: 0f));
            L.Part("Cheeks", headParts, L.CustomerCheeks, L.Mat("Cheek", L.Cheek, outline: 0f));
            // 옷차림: 비니 + 짧은 머리 / 비니 + 긴 머리 / 귀마개 + 긴 머리 / 귀마개 + 짧은 머리 / 군밤 모자
            Material hairMat = L.Mat("Hair", new Color(0.24f, 0.17f, 0.14f));
            GameObject beanie = L.Part("Beanie", headParts, L.CustomerBeanie, knit);
            GameObject shortHair = L.Part("ShortHair", headParts, LowPolyOutfits.ShortHair, hairMat);
            GameObject longHair = L.Part("LongHair", headParts, LowPolyOutfits.LongHair, hairMat);
            GameObject bangs = L.Part("Bangs", headParts, LowPolyOutfits.Bangs, hairMat);
            GameObject muffs = L.Part("EarMuffs", headParts, LowPolyOutfits.EarMuffs, knit);
            GameObject trapper = L.Part("TrapperHat", headParts, LowPolyOutfits.TrapperHat, L.Mat("TrapperHat", new Color(0.42f, 0.3f, 0.22f)));
            GameObject trapperFur = L.Part("TrapperFur", headParts, LowPolyOutfits.TrapperFur, L.Mat("TrapperFur", new Color(0.9f, 0.82f, 0.68f)));
            L.Part("Shine", eyes, L.CustomerEyeShine, L.Mat("EyeShine", Color.white, emissive: true, outline: 0f, emission: 0.6f), new Vector3(0f, -eyeLine, 0f));
            L.Part("Mesh", eyes, L.CustomerEyes, dark, new Vector3(0f, -eyeLine, 0f));
            GameObject smile = L.Part("Smile", headParts, L.CustomerSmile, dark);
            // 진상 손님만: 뾰로통한 입 + 화남 표시 (CustomerView가 켬)
            GameObject frown = L.Part("Frown", headParts, L.CustomerFrown, dark);
            GameObject anger = L.Part("AngerMark", headParts, L.CustomerAngerMark,
                L.Mat("Anger", new Color(0.92f, 0.13f, 0.12f), emissive: true, outline: 0f, emission: 0.5f));
            frown.SetActive(false);
            anger.SetActive(false);

            var so = new SerializedObject(customer);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "moldSettings").objectReferenceValue = moldSettings;
            Prop(so, "body").objectReferenceValue = model;
            Prop(so, "dropArea").objectReferenceValue = col;
            so.ApplyModifiedPropertiesWithoutUndo();

            var motionSo = new SerializedObject(root.AddComponent<CustomerMotion>());
            Prop(motionSo, "customer").objectReferenceValue = customer;
            Prop(motionSo, "model").objectReferenceValue = model;
            Prop(motionSo, "torso").objectReferenceValue = torso;
            Prop(motionSo, "head").objectReferenceValue = head;
            Prop(motionSo, "eyes").objectReferenceValue = eyes;
            Prop(motionSo, "armL").objectReferenceValue = arms[0];
            Prop(motionSo, "armR").objectReferenceValue = arms[1];
            Prop(motionSo, "legL").objectReferenceValue = legs[0];
            Prop(motionSo, "legR").objectReferenceValue = legs[1];
            Prop(motionSo, "heldBread").objectReferenceValue = bread.GetComponent<Renderer>();
            motionSo.ApplyModifiedPropertiesWithoutUndo();

            var viewSo = new SerializedObject(view);
            Prop(viewSo, "customer").objectReferenceValue = customer;
            Prop(viewSo, "bodyRenderer").objectReferenceValue = body.GetComponent<Renderer>();
            SerializedProperty coats = Prop(viewSo, "coatRenderers");
            coats.arraySize = 2;
            for (int i = 0; i < 2; i++) coats.GetArrayElementAtIndex(i).objectReferenceValue = sleeves[i].GetComponent<Renderer>();
            Prop(viewSo, "smile").objectReferenceValue = smile;
            Prop(viewSo, "frown").objectReferenceValue = frown;
            Prop(viewSo, "angerMark").objectReferenceValue = anger.transform;
            // 손님마다 모자·장갑 / 목도리 / 바지 색을 무작위로
            SetTints(Prop(viewSo, "randomTints"), new[]
            {
                (new[] { beanie, muffs, mittens[0], mittens[1] }, new[] { L.Beanie, new Color(0.3f, 0.6f, 0.4f), new Color(0.35f, 0.45f, 0.8f), new Color(0.6f, 0.35f, 0.7f), new Color(0.93f, 0.91f, 0.86f) }),
                (new[] { scarf }, new[] { L.Scarf, new Color(0.95f, 0.95f, 0.92f), new Color(0.95f, 0.55f, 0.65f), new Color(0.5f, 0.8f, 0.85f) }),
                (new[] { shortHair, longHair, bangs }, new[] { new Color(0.24f, 0.17f, 0.14f), new Color(0.13f, 0.11f, 0.12f), new Color(0.5f, 0.31f, 0.18f), new Color(0.72f, 0.7f, 0.68f) }),
                (pants, new[] { L.Pants, new Color(0.38f, 0.28f, 0.22f), new Color(0.35f, 0.36f, 0.38f) }),
            });
            GameObject[][] outfits =
            {
                new[] { beanie, shortHair }, new[] { beanie, longHair }, new[] { muffs, longHair, bangs }, new[] { muffs, shortHair, bangs }, new[] { trapper, trapperFur }
            };
            SerializedProperty outfitProp = Prop(viewSo, "outfits");
            outfitProp.arraySize = outfits.Length;
            for (int i = 0; i < outfits.Length; i++)
            {
                SerializedProperty parts = outfitProp.GetArrayElementAtIndex(i).FindPropertyRelative("parts");
                parts.arraySize = outfits[i].Length;
                for (int k = 0; k < outfits[i].Length; k++) parts.GetArrayElementAtIndex(k).objectReferenceValue = outfits[i][k];
            }
            // 외투: 하늘, 겨자, 청록, 낙타, 연보라, 남색, 크림 (기쁨 = 초록, 화남 = 빨강과 안 겹치게)
            Color[] coatTints =
            {
                new Color(0.6f, 0.78f, 1f), new Color(0.95f, 0.76f, 0.34f), new Color(0.32f, 0.66f, 0.7f), new Color(0.8f, 0.6f, 0.42f),
                new Color(0.78f, 0.64f, 0.92f), new Color(0.36f, 0.44f, 0.75f), new Color(0.96f, 0.92f, 0.84f)
            };
            SerializedProperty coatProp = Prop(viewSo, "coatColors");
            coatProp.arraySize = coatTints.Length;
            for (int i = 0; i < coatTints.Length; i++) coatProp.GetArrayElementAtIndex(i).colorValue = coatTints[i];
            RegularBuilder.AddLooks(viewSo, torsoParts, headParts, shortHair, bangs, scarf, buttons);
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
        private static UpgradeManager BuildGame(DaySettings settings, UpgradeSettings upgradeSettings, CustomerSpawner spawner, MoneyBox moneyBox,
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
            return upgrades;
        }

        // ---- 소리 ----
        /// <summary>소리 재생기: 다른 시스템 이벤트를 듣고 SoundSettings의 소리를 틈</summary>
        private static SoundPlayer BuildAudio(SoundSettings settings, DayManager day, UpgradeManager upgrades, CustomerSpawner spawner,
            MoneyBox moneyBox, MoneyDropper dropper, InteractionController input, RushHour rush, FlipCombo combo, Weather weather, NewMenu newMenu,
            FirstPersonCamera look)
        {
            Transform root = Empty("Audio", null, Vector3.zero);
            var player = root.gameObject.AddComponent<SoundPlayer>();
            var so = new SerializedObject(player);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "dayManager").objectReferenceValue = day;
            Prop(so, "upgradeManager").objectReferenceValue = upgrades;
            Prop(so, "spawner").objectReferenceValue = spawner;
            Prop(so, "moneyBox").objectReferenceValue = moneyBox;
            Prop(so, "moneyDropper").objectReferenceValue = dropper;
            Prop(so, "input").objectReferenceValue = input;
            Prop(so, "rush").objectReferenceValue = rush;
            Prop(so, "combo").objectReferenceValue = combo;
            Prop(so, "weather").objectReferenceValue = weather;
            Prop(so, "newMenu").objectReferenceValue = newMenu;
            Prop(so, "look").objectReferenceValue = look;
            so.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        // ---- 파티클 ----
        /// <summary>파티클 효과: 다른 시스템 이벤트를 듣고 김·연기·반죽 방울·돈 반짝임을 뿌림. 눈 오는 날 눈(SnowFall)</summary>
        private static void BuildEffects(EffectSettings settings, MoneyBox moneyBox, MoneyDropper dropper, Weather weather)
        {
            settings.puffMaterial = L.ParticleMat("FxPuff", additive: false, star: false, softness: 0.5f);
            settings.sparkleMaterial = L.ParticleMat("FxSparkle", additive: true, star: true, softness: 0.35f);
            EditorUtility.SetDirty(settings);

            Transform root = Empty("Effects", null, Vector3.zero);
            var player = root.gameObject.AddComponent<EffectPlayer>();
            var so = new SerializedObject(player);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "moneyBox").objectReferenceValue = moneyBox;
            Prop(so, "moneyDropper").objectReferenceValue = dropper;
            so.ApplyModifiedPropertiesWithoutUndo();

            var snow = root.gameObject.AddComponent<SnowFall>();
            var sso = new SerializedObject(snow);
            Prop(sso, "settings").objectReferenceValue = settings;
            Prop(sso, "weather").objectReferenceValue = weather;
            sso.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- 화면 UI ----
        /// <summary>HUD·타이틀·결과·업그레이드·엔딩 화면. Canvas는 Play 때 GameUI가 코드로 만듦</summary>
        private static void BuildGameUI(GameUISettings settings, DayManager day, UpgradeManager upgrades, MoneyBox moneyBox,
            InteractionController input, FirstPersonCamera look, SoundPlayer sound,
            CustomerSpawner spawner, MoneyDropper dropper, MoldSettings moldSettings, GamePause pause, PresenterKeys presenter, RushHour rush, FlipCombo combo, Weather weather, NewMenu newMenu,
            Reputation reputation, HomeTrip home, StreetCat cat, CatFriend friend, HomeShop shop, StallWorkshop workshop, ReviewPhone phone, BreadBoard breadBoard, NewsReporter news, Regulars regulars, AutoMachine machine, StallHelper helper, HelperAdvice helperAdvice)
        {
            Transform root = Empty("GameUI", null, Vector3.zero);
            var ui = root.gameObject.AddComponent<GameUI>();
            var so = new SerializedObject(ui);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "dayManager").objectReferenceValue = day;
            Prop(so, "upgradeManager").objectReferenceValue = upgrades;
            Prop(so, "moneyBox").objectReferenceValue = moneyBox;
            Prop(so, "input").objectReferenceValue = input;
            Prop(so, "look").objectReferenceValue = look;
            Prop(so, "sound").objectReferenceValue = sound;
            Prop(so, "spawner").objectReferenceValue = spawner;
            Prop(so, "moneyDropper").objectReferenceValue = dropper;
            Prop(so, "moldSettings").objectReferenceValue = moldSettings;
            Prop(so, "pause").objectReferenceValue = pause;
            Prop(so, "presenter").objectReferenceValue = presenter;
            Prop(so, "rush").objectReferenceValue = rush;
            Prop(so, "combo").objectReferenceValue = combo;
            Prop(so, "weather").objectReferenceValue = weather;
            Prop(so, "newMenu").objectReferenceValue = newMenu;
            Prop(so, "reputation").objectReferenceValue = reputation;
            Prop(so, "cat").objectReferenceValue = cat;
            Prop(so, "friend").objectReferenceValue = friend;
            Prop(so, "home").objectReferenceValue = home;
            Prop(so, "shop").objectReferenceValue = shop;
            Prop(so, "workshop").objectReferenceValue = workshop;
            Prop(so, "phone").objectReferenceValue = phone;
            Prop(so, "breadBoard").objectReferenceValue = breadBoard;
            Prop(so, "news").objectReferenceValue = news;
            Prop(so, "regulars").objectReferenceValue = regulars;
            Prop(so, "machine").objectReferenceValue = machine;
            Prop(so, "helper").objectReferenceValue = helper;
            Prop(so, "helperAdvice").objectReferenceValue = helperAdvice;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>평판: 하루 진행(Game)에 붙임</summary>
        private static Reputation AddReputation(ReputationSettings settings, DayManager day, CustomerSpawner spawner, StreetCat cat, Regulars regulars)
        {
            var reputation = day.gameObject.AddComponent<Reputation>();
            var so = new SerializedObject(reputation);
            Prop(so, "settings").objectReferenceValue = settings;
            Prop(so, "dayManager").objectReferenceValue = day;
            Prop(so, "spawner").objectReferenceValue = spawner;
            Prop(so, "cat").objectReferenceValue = cat;
            Prop(so, "regulars").objectReferenceValue = regulars;
            so.ApplyModifiedPropertiesWithoutUndo();
            return reputation;
        }

        /// <summary>새 메뉴 (고구마): 하루 진행(Game)에 붙이고 고구마 통을 연결</summary>
        private static NewMenu AddNewMenu(DayManager day, CustomerSpawner spawner)
        {
            var menu = day.gameObject.AddComponent<NewMenu>();
            var so = new SerializedObject(menu);
            Prop(so, "dayManager").objectReferenceValue = day;
            Prop(so, "spawner").objectReferenceValue = spawner;
            GameObject station = GameObject.Find("SweetPotatoStation");
            Prop(so, "sweetPotatoStation").objectReferenceValue = station;
            so.ApplyModifiedPropertiesWithoutUndo();
            return menu;
        }

        /// <summary>날씨 (눈 오는 날): 하루 진행(Game)에 붙임</summary>
        private static Weather AddWeather(DayManager day)
        {
            var weather = day.gameObject.AddComponent<Weather>();
            var so = new SerializedObject(weather);
            Prop(so, "dayManager").objectReferenceValue = day;
            so.ApplyModifiedPropertiesWithoutUndo();
            return weather;
        }

        /// <summary>뒤집기 콤보: 하루 진행(Game)에 붙임</summary>
        private static FlipCombo AddFlipCombo(DayManager day, MoneyBox moneyBox)
        {
            var combo = day.gameObject.AddComponent<FlipCombo>();
            var so = new SerializedObject(combo);
            Prop(so, "dayManager").objectReferenceValue = day;
            Prop(so, "moneyBox").objectReferenceValue = moneyBox;
            so.ApplyModifiedPropertiesWithoutUndo();
            return combo;
        }

        /// <summary>조명이 하루 진행을 읽게 (해 질 녘 → 밤)</summary>
        private static void LinkLightingToDay(DayManager day)
        {
            var lighting = Object.FindAnyObjectByType<StallLighting>();
            if (lighting == null) return;
            var so = new SerializedObject(lighting);
            Prop(so, "dayManager").objectReferenceValue = day;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>러시 타임: 하루 진행(Game)에 붙임</summary>
        private static RushHour AddRushHour(DayManager day, CustomerSpawner spawner)
        {
            var rush = day.gameObject.AddComponent<RushHour>();
            var so = new SerializedObject(rush);
            Prop(so, "dayManager").objectReferenceValue = day;
            Prop(so, "spawner").objectReferenceValue = spawner;
            so.ApplyModifiedPropertiesWithoutUndo();
            return rush;
        }

        /// <summary>발표자 단축키 (F1 장사 끝내기, F2 목표 채우기, F4~F6 손님 부르기, F7 집까지 바로 가기·바로 자기): 하루 진행(Game)에 붙임</summary>
        private static PresenterKeys AddPresenterKeys(DayManager day, CustomerSpawner spawner, MoneyBox moneyBox, GamePause pause, HomeTrip home)
        {
            var keys = day.gameObject.AddComponent<PresenterKeys>();
            var so = new SerializedObject(keys);
            Prop(so, "dayManager").objectReferenceValue = day;
            Prop(so, "spawner").objectReferenceValue = spawner;
            Prop(so, "moneyBox").objectReferenceValue = moneyBox;
            Prop(so, "pause").objectReferenceValue = pause;
            Prop(so, "home").objectReferenceValue = home;
            so.ApplyModifiedPropertiesWithoutUndo();
            return keys;
        }

        /// <summary>일시정지: 하루 진행(Game)에 붙임. 장사 중 Esc → 시간·소리 멈춤</summary>
        private static GamePause AddPause(DayManager day, FirstPersonCamera look, params RoomWindow[] windows)
        {
            var pause = day.gameObject.AddComponent<GamePause>();
            var so = new SerializedObject(pause);
            Prop(so, "dayManager").objectReferenceValue = day;
            Prop(so, "look").objectReferenceValue = look;
            SerializedProperty list = Prop(so, "windows");
            list.arraySize = windows.Length;
            for (int i = 0; i < windows.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = windows[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return pause;
        }

        // ---- 붕어빵 프리팹 ----
        private static Bungeoppang BuildBungeoppangPrefab(CoolingSettings cooling)
        {
            var root = new GameObject("Bungeoppang");
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(0.5f, 0.18f, 0.9f);
            var b = root.AddComponent<Bungeoppang>();
            root.AddComponent<BungeoppangView>();

            // 물고기 몸통(굽기 색) + 눈(색 안 바뀜)
            GameObject body = L.Part("Body", root.transform, L.Fish, L.Mat("Bungeoppang", L.Baked, 0.3f));
            L.Part("Eyes", root.transform, L.FishEyes, L.Mat("Dark", L.Dark, outline: 0f));
            var viewSo = new SerializedObject(root.GetComponent<BungeoppangView>());
            SerializedProperty bodies = Prop(viewSo, "bodyRenderers");
            bodies.arraySize = 1;
            bodies.GetArrayElementAtIndex(0).objectReferenceValue = body.GetComponent<Renderer>();
            viewSo.ApplyModifiedPropertiesWithoutUndo();

            var so = new SerializedObject(b);
            Prop(so, "cooling").objectReferenceValue = cooling;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BungeoppangPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Bungeoppang>();
        }

        // ---- 도우미 ----
        private static Material PoleMat() => L.Mat("Pole", L.Pole, 0.4f);
        internal static Material BulbMat() => L.Mat("Bulb", L.Window, emissive: true, emission: 2.6f);

        internal static Light PointLight(string name, Transform parent, Vector3 localPos)
        {
            Transform t = Empty(name, parent, localPos);
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            return l;
        }

        private static Light FindDirectionalLight()
        {
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.type == LightType.Directional) return l;
            }
            return null;
        }

        private static void SetArray<T>(SerializedProperty prop, System.Collections.Generic.List<T> items) where T : Object
        {
            prop.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void SetTints(SerializedProperty prop, (GameObject[] parts, Color[] colors)[] groups)
        {
            prop.arraySize = groups.Length;
            for (int i = 0; i < groups.Length; i++)
            {
                SerializedProperty g = prop.GetArrayElementAtIndex(i);
                SerializedProperty rs = g.FindPropertyRelative("renderers");
                rs.arraySize = groups[i].parts.Length;
                for (int k = 0; k < groups[i].parts.Length; k++)
                    rs.GetArrayElementAtIndex(k).objectReferenceValue = groups[i].parts[k].GetComponent<Renderer>();
                SerializedProperty cs = g.FindPropertyRelative("colors");
                cs.arraySize = groups[i].colors.Length;
                for (int k = 0; k < groups[i].colors.Length; k++)
                    cs.GetArrayElementAtIndex(k).colorValue = groups[i].colors[k];
            }
        }

        internal static Transform Empty(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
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

        internal static SerializedProperty Prop(SerializedObject so, string name)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null)
                throw new System.InvalidOperationException(
                    $"[게임 씬] {so.targetObject.GetType().Name}에 '{name}' 필드가 없어요. 스크립트 필드 이름을 확인하세요.");
            return p;
        }
    }
}
