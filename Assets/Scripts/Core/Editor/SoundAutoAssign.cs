using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 메뉴 Bungeoppang > 사운드 자동 연결
    /// Assets/Audio 안의 소리 파일을 이름으로 SoundSettings 칸에 넣음 (대소문자 무시).
    /// 파일 이름 = 칸 이름. 같은 소리를 여러 개 넣으려면 뒤에 _번호: flip.wav, flip_2.wav, flip_3.wav
    /// 이름이 안 맞는 칸은 그대로 둠 (Inspector에서 직접 넣은 것 유지). 결과는 Console에 표시.
    /// </summary>
    public static class SoundAutoAssign
    {
        public const string AudioFolder = "Assets/Audio";
        private const string SettingsPath = "Assets/Data/SoundSettings.asset";

        [MenuItem("Bungeoppang/사운드 자동 연결 (Assets/Audio)")]
        public static void Run()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"[사운드] {SettingsPath}가 없어요. 먼저 Bungeoppang > 게임 씬에 적용을 실행하세요.");
                return;
            }
            if (!AssetDatabase.IsValidFolder(AudioFolder)) AssetDatabase.CreateFolder("Assets", "Audio");

            // 파일 이름(소문자, 끝의 _번호 뺀 것) → 소리 파일들
            var byName = new Dictionary<string, List<AudioClip>>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;
                string key = BaseName(Path.GetFileNameWithoutExtension(path));
                if (!byName.TryGetValue(key, out List<AudioClip> list)) byName[key] = list = new List<AudioClip>();
                list.Add(clip);
            }

            var report = new StringBuilder();
            var used = new HashSet<string>();
            var empty = new List<string>();
            Undo.RecordObject(settings, "사운드 자동 연결");
            foreach (FieldInfo f in typeof(SoundSettings).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (f.FieldType != typeof(SoundCue)) continue;
                var cue = (SoundCue)f.GetValue(settings);
                string key = f.Name.ToLowerInvariant();
                if (byName.TryGetValue(key, out List<AudioClip> clips))
                {
                    clips.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                    cue.clips = clips.ToArray();
                    used.Add(key);
                    report.AppendLine($"  {f.Name} ← {string.Join(", ", clips.ConvertAll(c => c.name))}");
                }
                else if (!cue.HasClip)
                {
                    empty.Add(f.Name);
                }
            }
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            foreach (string key in byName.Keys)
            {
                if (!used.Contains(key)) report.AppendLine($"  (안 맞는 파일) {key} — 칸 이름과 같게 바꿔주세요");
            }
            if (empty.Count > 0) report.AppendLine($"  비어 있는 칸: {string.Join(", ", empty)}");
            Debug.Log($"[사운드] 자동 연결 완료 ({used.Count}칸)\n{report}", settings);
        }

        // "flip_2" → "flip", "Flip" → "flip"
        private static string BaseName(string fileName)
        {
            string s = fileName.ToLowerInvariant();
            int us = s.LastIndexOf('_');
            if (us > 0 && int.TryParse(s.Substring(us + 1), out _)) s = s.Substring(0, us);
            return s;
        }
    }
}
