using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AvianBastion.EditorTools
{
    /// <summary>
    /// Clean WebGL release builder & itch.io zip packager.
    /// Outputs to Builds/WebGL and zips root files (index.html, Build/, TemplateData/)
    /// into Builds/AvianBastion_WebGL_v{PlayerSettings.bundleVersion}.zip.
    /// </summary>
    public static class WebGLReleaseBuilder
    {
        private const string BuildOutputDir = "Builds/WebGL";
        private const string MainScenePath = "Assets/_Project/Scenes/Phase1_Prototype.unity";

        [MenuItem("AvianBastion/Build WebGL Release (itch.io)")]
        public static void BuildWebGLReleaseMenu()
        {
            BuildWebGLReleaseInternal();
        }

        public static void BuildWebGLReleaseBatch()
        {
            BuildWebGLReleaseInternal();
        }

        private static void BuildWebGLReleaseInternal()
        {
            if (Directory.Exists(BuildOutputDir))
            {
                Directory.Delete(BuildOutputDir, recursive: true);
            }
            Directory.CreateDirectory(BuildOutputDir);

            // Ensure release itch.io WebGL PlayerSettings
            PlayerSettings.productName = "Avian Bastion";
            PlayerSettings.companyName = "Tarik Mirza Omerli";
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.template = "PROJECT:ItchPortrait";
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = BuildOutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[WebGLReleaseBuilder] WebGL build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }

            string version = string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion) ? "1.0" : PlayerSettings.bundleVersion.Trim();
            string zipOutputPath = $"Builds/AvianBastion_WebGL_v{version}.zip";

            if (File.Exists(zipOutputPath))
            {
                File.Delete(zipOutputPath);
            }

            // Zip contents directly at root (index.html, Build/, TemplateData/) with no extra wrapper folder
            ZipFile.CreateFromDirectory(BuildOutputDir, zipOutputPath, System.IO.Compression.CompressionLevel.Optimal, includeBaseDirectory: false);
            Debug.Log($"[WebGLReleaseBuilder] WebGL build & zip complete: {zipOutputPath} ({new FileInfo(zipOutputPath).Length / (1024f * 1024f):F2} MB)");
        }
    }
}
