using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 발표용 윈도우 빌드: Build/Windows/BungeoppangSim.exe (Build 폴더는 .gitignore라 git에 안 올라감).
    /// 빌드 설정(ProjectSettings)은 바꾸지 않음: Build Settings에 켜진 씬을 그대로 빌드.
    /// 결과는 Console에 한 줄 (성공·실패, 걸린 시간, 크기, 오류·경고 수).
    /// </summary>
    public static class BuildMenu
    {
        public const string OutputPath = "Build/Windows/BungeoppangSim.exe";
        private const string FallbackScene = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Bungeoppang/윈도우 빌드 (Build 폴더)")]
        private static void BuildWindowsMenu()
        {
            if (BuildWindows().StartsWith("[빌드] 성공")) EditorUtility.RevealInFinder(OutputPath);
        }

        /// <summary>윈도우 64비트로 빌드하고 결과 한 줄을 돌려줌 (Pipeline에서도 부름)</summary>
        public static string BuildWindows(bool development = false)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) scenes = new[] { FallbackScene };

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            bool ok = s.result == BuildResult.Succeeded;
            string msg = $"[빌드] {(ok ? "성공" : "실패 " + s.result)} · {s.totalTime.TotalSeconds:0}초 · " +
                         $"{s.totalSize / (1024f * 1024f):0.0}MB · 오류 {s.totalErrors} · 경고 {s.totalWarnings} · " +
                         $"씬 {string.Join(", ", scenes)} → {Path.GetFullPath(OutputPath)}";
            if (ok) Debug.Log(msg);
            else Debug.LogError(msg);
            return msg;
        }
    }
}
