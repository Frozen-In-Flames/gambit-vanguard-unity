// Headless build entry: Unity -batchmode -executeMethod
// GambitVanguard.Editor.BuildGambit.BuildLinux -gambit-out <path>
using System;
using UnityEditor;
using UnityEngine;

namespace GambitVanguard.Editor
{
    public static class BuildGambit
    {
        public static void BuildLinux()
        {
            string outPath = "Build/Linux/GambitVanguard";
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-gambit-out") outPath = args[i + 1];
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = outPath,
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None,
            });
            Debug.Log("GAMBIT_BUILD_RESULT " + report.summary.result
                      + " size=" + report.summary.totalSize
                      + " errors=" + report.summary.totalErrors);
            EditorApplication.Exit(
                report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded
                    ? 0 : 1);
        }
    }
}
