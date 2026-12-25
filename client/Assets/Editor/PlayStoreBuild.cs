#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DioramaRestorer.Editor
{
    /// <summary>
    /// Headless Unity batchmode builder for Google Play Store (.aab) and sideload testing (.apk).
    /// Reads all signing secrets strictly from environment variables (never hardcoded):
    ///   ANDROID_KEYSTORE_PATH, ANDROID_KEYSTORE_PASS, ANDROID_KEY_ALIAS, ANDROID_KEY_PASS
    ///   APP_VERSION_NAME (e.g. 1.0.0), APP_VERSION_CODE (e.g. 1)
    ///
    /// Usage:
    ///   Unity -batchmode -nographics -quit -projectPath client \
    ///     -executeMethod DioramaRestorer.Editor.PlayStoreBuild.BuildReleaseAab
    /// </summary>
    public static class PlayStoreBuild
    {
        private const string OutputDir = "Builds/Android";
        private const string PackageName = "com.dioramarestorer.game";

        public static void BuildReleaseAab()
        {
            BuildInternal(appBundle: true, development: false, outName: "DioramaRestorer-release.aab");
        }

        public static void BuildDebugApk()
        {
            BuildInternal(appBundle: false, development: true, outName: "DioramaRestorer-debug.apk");
        }

        private static void BuildInternal(bool appBundle, bool development, string outName)
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                throw new InvalidOperationException(
                    "No enabled scenes found in EditorBuildSettings. Add Boot/ShelfSelect/Diorama scenes before building.");
            }

            Directory.CreateDirectory(OutputDir);

            PlayerSettings.applicationIdentifier = PackageName;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = appBundle;

            string versionName = Environment.GetEnvironmentVariable("APP_VERSION_NAME");
            if (!string.IsNullOrEmpty(versionName)) PlayerSettings.bundleVersion = versionName;

            string versionCodeRaw = Environment.GetEnvironmentVariable("APP_VERSION_CODE");
            if (int.TryParse(versionCodeRaw, out int versionCode) && versionCode > 0)
            {
                PlayerSettings.Android.bundleVersionCode = versionCode;
            }

            if (!development)
            {
                string ksPath = RequireEnv("ANDROID_KEYSTORE_PATH");
                string ksPass = RequireEnv("ANDROID_KEYSTORE_PASS");
                string alias = RequireEnv("ANDROID_KEY_ALIAS");
                string keyPass = RequireEnv("ANDROID_KEY_PASS");

                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = keyPass;
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
            }

            BuildOptions options = development
                ? BuildOptions.Development | BuildOptions.AllowDebugging
                : BuildOptions.None;

            string outPath = Path.Combine(OutputDir, outName);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = options
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Android build failed: {report.summary.result} (errors={report.summary.totalErrors})");
            }

            Debug.Log($"[PlayStoreBuild] Succeeded: {outPath} ({report.summary.totalSize / (1024 * 1024)} MB)");
        }

        private static string RequireEnv(string name)
        {
            string val = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(val))
            {
                throw new InvalidOperationException($"Missing required release signing env var: {name}");
            }
            return val;
        }
    }
}
#endif
