using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 계속 장사 모드 저장: 장사를 마쳤을 때, 집에서 쉬기 시작하거나 무엇을 샀을 때, 이불을 눌렀을 때 저절로 저장함.
    /// 장사 중에는 저장하지 않으므로, 장사하다가 나가면 그날 아침부터 다시.
    /// 기록은 하나뿐 (컴퓨터의 게임 폴더 bungeoppang_save.json, 바로 전 것은 .bak). 새로 시작하면 첫날 장사를 마칠 때 바뀜.
    /// 이어서 하기는 타이틀에서 Continue. 5일 장사·시연 모드는 저장하지 않음
    /// </summary>
    public class GameSave : MonoBehaviour
    {
        private const string FileName = "bungeoppang_save.json";

        [SerializeField] private DayManager dayManager;
        [SerializeField] private HomeTrip home;
        [SerializeField] private HomeShop shop;
        [SerializeField] private StallWorkshop workshop;

        /// <summary>시험할 때 진짜 기록을 건드리지 않게 다른 폴더를 씀 (비어 있으면 원래 폴더)</summary>
        internal static string FolderOverride = "";

        private readonly List<ISaved> parts = new List<ISaved>();
        private bool loading;

        /// <summary>파일에 있는 기록 (없거나 못 읽으면 null)</summary>
        public SaveData Found { get; private set; }
        public bool HasSave => Found != null;
        /// <summary>지금 하는 장사가 저장된 적이 있음</summary>
        public bool IsCurrentSaved => Found != null && dayManager.IsEndless && Found.seed == dayManager.Seed;
        /// <summary>마지막 저장이 실패함 (디스크가 꽉 찼거나 막힘)</summary>
        public bool Failed { get; private set; }

        /// <summary>저장함</summary>
        public event Action<SaveData> Saved;
        /// <summary>이어서 하기: 모든 시스템이 상태를 되돌린 다음, 장사나 집이 시작되기 전</summary>
        public event Action<SaveData> Loaded;

        private static string FilePath => Path.Combine(string.IsNullOrEmpty(FolderOverride) ? Application.persistentDataPath : FolderOverride, FileName);

        private void Awake()
        {
            if (dayManager == null || home == null || shop == null || workshop == null)
            {
                Debug.LogError($"[GameSave] {name}: DayManager·HomeTrip·HomeShop·StallWorkshop 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }
            foreach (MonoBehaviour m in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (m is ISaved s) parts.Add(s);
            }
            ReadFile();
        }

        private void OnEnable()
        {
            if (dayManager == null || home == null || shop == null || workshop == null) return;
            dayManager.PhaseChanged += OnPhaseChanged;
            home.Slept += OnSlept;
            shop.Bought += OnBought;
            workshop.Upgraded += OnUpgraded;
        }

        private void OnDisable()
        {
            if (dayManager != null) dayManager.PhaseChanged -= OnPhaseChanged;
            if (home != null) home.Slept -= OnSlept;
            if (shop != null) shop.Bought -= OnBought;
            if (workshop != null) workshop.Upgraded -= OnUpgraded;
        }

        // ---- 저장 ----
        // 하루 결과(DayResult)에서는 저장하지 않음: 매출·자릿세 계산이 끝난 뒤라, 이어서 하면 GoingHome 기록으로 다시 계산해 같은 결과가 나옴
        private void OnPhaseChanged(GamePhase from, GamePhase to)
        {
            if (to == GamePhase.GoingHome) Write(SaveStage.DayDone);
            else if (to == GamePhase.AtHome) Write(SaveStage.AtHome);
        }

        private void OnSlept() => Write(SaveStage.Morning);
        private void OnBought(HomeDecor item, int price) => Write(SaveStage.AtHome);
        private void OnUpgraded(StallPart part, int level, int price) => Write(SaveStage.AtHome);

        private void Write(SaveStage stage)
        {
            if (loading || !dayManager.IsEndless) return;
            var d = new SaveData { version = SaveData.CurrentVersion, stage = stage, savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
            foreach (ISaved p in parts) p.Save(d);
            Failed = !WriteFile(JsonUtility.ToJson(d, true));
            if (Failed) return;
            Found = d;
            Saved?.Invoke(d);
        }

        // 쓰다가 꺼져도 전 기록이 남게: 옆에 다 쓴 다음 바꿔치기
        private static bool WriteFile(string json)
        {
            string path = FilePath, temp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temp, json);
                if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
                else File.Move(temp, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[GameSave] 저장하지 못했습니다: {e.Message}");
                return false;
            }
        }

        // ---- 이어서 하기 ----
        /// <summary>파일을 다시 읽음 (시작할 때 한 번 저절로)</summary>
        internal void ReadFile() => Found = Read(FilePath) ?? Read(FilePath + ".bak");

        private static SaveData Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                bool good = d != null && d.version >= 1 && d.version <= SaveData.CurrentVersion && d.day >= 1 && d.lastResult != null && d.lastResult.day == d.day;
                if (!good) Debug.LogWarning($"[GameSave] 읽을 수 없는 기록이라 건너뜁니다: {path}");
                return good ? d : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) // ArgumentException: 깨진 JSON
            {
                Debug.LogWarning($"[GameSave] 기록을 읽지 못했습니다: {e.Message}");
                return null;
            }
        }

        /// <summary>저장한 곳부터 이어서 (타이틀에서만). 기록이 없으면 false</summary>
        public bool Continue()
        {
            if (!isActiveAndEnabled || Found == null || dayManager.Endless == null || dayManager.Phase != GamePhase.NotStarted) return false;
            loading = true;
            SaveData d = Found;
            foreach (ISaved p in parts) p.Load(d);
            Loaded?.Invoke(d);
            bool inside = d.stage != SaveStage.Morning && home.Resume(d.stage == SaveStage.AtHome);
            if (!inside) dayManager.StartNextDay();
            loading = false;
            return true;
        }
    }
}
