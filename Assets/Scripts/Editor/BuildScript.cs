using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Versailles.EditorTools
{
    /// <summary>WebGL build (works on GitHub Pages / GitLab Pages: gzip + decompression fallback).</summary>
    public static class BuildScript
    {
        public const string OutputDir = "Build/WebGL";

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "UPM Student Group";
            PlayerSettings.productName = "Jardins de Versailles";
            PlayerSettings.bundleVersion = "2.0";
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.stripEngineCode = true;
        }

        [MenuItem("Versailles/4. Build WebGL", priority = 4)]
        public static void BuildWebGL()
        {
            ConfigurePlayer();
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Versailles] WebGL build: {report.summary.result}, {report.summary.totalSize / (1024f * 1024f):0.0} MB, {report.summary.totalErrors} errors");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("Versailles/3. Build kit + scene", priority = 3)]
        public static void BuildEverything()
        {
            KitBuilder.BuildKit();
            SceneBuilder.BuildScene();
        }

        public static void BuildAndCapture()
        {
            BuildEverything();
            AssetDatabase.SaveAssets();
            ScreenshotTool.Capture();
        }

        /// <summary>Command line: -executeMethod Versailles.EditorTools.BuildScript.CI</summary>
        public static void CI()
        {
            BuildEverything();
            AssetDatabase.SaveAssets();
            BuildWebGL();
        }
    }
}
