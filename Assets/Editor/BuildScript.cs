using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// One-click WebGL build into <c>Build/WebGL</c> (the folder the submission checklist asks for).
    /// <para>From the editor: menu <b>Slot Game &gt; 2. Build WebGL</b>.</para>
    /// <para>From a terminal / CI:
    /// <c>Unity -batchmode -quit -projectPath . -executeMethod SlotGame.EditorTools.BuildScript.BuildWebGLFromCommandLine</c></para>
    /// </summary>
    public static class BuildScript
    {
        private const string OutputFolder = "Build/WebGL";

        [MenuItem("Slot Game/2. Build WebGL (Build/WebGL)")]
        public static void BuildWebGL()
        {
            BuildReport report = Build();
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(OutputFolder);
                Debug.Log("[SlotGame] WebGL build finished: " + OutputFolder + " (" + report.summary.totalSize / 1024 + " KB)");
            }
            else
            {
                Debug.LogError("[SlotGame] WebGL build failed: " + report.summary.result);
            }
        }

        /// <summary>Entry point for <c>-executeMethod</c>; exits with a non-zero code on failure.</summary>
        public static void BuildWebGLFromCommandLine()
        {
            BuildReport report = Build();
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static BuildReport Build()
        {
            if (!File.Exists(SlotGameSceneBuilder.ScenePath)) SlotGameSceneBuilder.BuildAll();

            ConfigurePlayerSettings();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SlotGameSceneBuilder.ScenePath },
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Directory.CreateDirectory(OutputFolder);
            return BuildPipeline.BuildPlayer(options);
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "SlotGameAssignment";
            PlayerSettings.productName = "Slot Machine";

            // 16:9 canvas that matches the 1920 x 1080 UI reference resolution.
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            // Compression disabled => the build works on ANY static host (GitHub Pages, python -m http.server, ...)
            // without special Content-Encoding headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
        }
    }
}
