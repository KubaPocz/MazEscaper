using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BuildTools
{
    /// <summary>
    /// Rola: buduje wersję gry na Windows dla testerów do folderu Builds obok projektu Unity (poza repozytorium).
    /// Uruchamia: menu MazEscaper w edytorze.
    /// </summary>
    public static class PlaytestBuild
    {
        private const string OutputPath = "../Builds/MazEscaper/MazEscaper.exe";

        [MenuItem("MazEscaper/Zbuduj wersję dla testerów")]
        public static void Build()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputPath));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CleanBuildCache
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Budowanie nie powiodło się: {report.summary.result}, błędy: {report.summary.totalErrors}.");
            Debug.Log($"Wersja dla testerów: {path}");
        }
    }
}
