using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Fast incremental build entry points shared by local CLI builds (scripts/build.ps1)
    /// and GitHub Actions (game-ci/unity-builder).
    /// </summary>
    public static class FastBuild
    {
        public static void BuildWebGL() => Run(BuildTarget.WebGL);

        public static void BuildAndroid() => Run(BuildTarget.Android);

        static void Run(BuildTarget target)
        {
            bool releaseLto = HasFlag("-releaseLto");
            bool development = HasFlag("-development");
            // Staging is the playtest build on the apps box; it defines REALMRUN_STAGING so developer tooling
            // can be compiled in there and left out of live. Set for this build only, never saved to the project.
            bool staging = HasFlag("-staging");
            string buildPath = GetArg("-customBuildPath") ?? GetArg("-buildPath");
            string buildVersion = GetArg("-buildVersion");
            string androidVersionCode = GetArg("-androidVersionCode");

            if (string.IsNullOrEmpty(buildPath))
            {
                buildPath = target == BuildTarget.WebGL ? "build/WebGL/WebGL" : "build/Android/Android.apk";
            }

            if (!string.IsNullOrEmpty(buildVersion) && PlayerSettings.bundleVersion != buildVersion)
                PlayerSettings.bundleVersion = buildVersion;

            if (
                target == BuildTarget.Android
                && !string.IsNullOrEmpty(androidVersionCode)
                && int.TryParse(androidVersionCode, out int code)
                && PlayerSettings.Android.bundleVersionCode != code
            )
            {
                PlayerSettings.Android.bundleVersionCode = code;
            }

            var group = BuildPipeline.GetBuildTargetGroup(target);
            var namedTarget = NamedBuildTarget.FromBuildTargetGroup(group);

            // Fast incremental IL2CPP settings: smaller generated C++, aggressive engine/BCL stripping.
            PlayerSettings.SetScriptingBackend(namedTarget, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCodeGeneration(namedTarget, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(namedTarget, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;

            if (target == BuildTarget.WebGL)
            {
                PlayerSettings.WebGL.wasm2023 = true;
                // -O1 at link time skips the ~40s Binaryen wasm-opt pass while keeping release-compiled .o/.a code.
                // Release builds (-releaseLto) clear emscriptenArgs and run full DiskSizeLTO.
                PlayerSettings.WebGL.emscriptenArgs = releaseLto ? "" : "-O1";
                SetWebGLCodeOptimization(releaseLto ? "DiskSizeLTO" : "BuildTimes");
            }
            else if (target == BuildTarget.Android)
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                EditorUserBuildSettings.buildAppBundle = buildPath.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);

                string gradleCache = GetArg("-gradleCache");
                if (!string.IsNullOrEmpty(gradleCache))
                {
                    Directory.CreateDirectory(gradleCache);
                    Environment.SetEnvironmentVariable("GRADLE_USER_HOME", Path.GetFullPath(gradleCache));
                    Debug.Log($"[FastBuild] GRADLE_USER_HOME = {Path.GetFullPath(gradleCache)}");
                }
            }

            string dir = target == BuildTarget.WebGL ? buildPath : Path.GetDirectoryName(buildPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = buildPath,
                target = target,
                targetGroup = group,
                options = development ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = staging ? new[] { "REALMRUN_STAGING" } : null,
            };

            Debug.Log($"[FastBuild] Building {target} -> {buildPath} (releaseLto={releaseLto}, dev={development}, staging={staging})");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[FastBuild] Result: {summary.result}, Duration: {summary.totalTime.TotalSeconds:F1}s, Size: {summary.totalSize / (1024f * 1024f):F1} MB"
            );

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[FastBuild] Build failed: {summary.result} ({summary.totalErrors} errors)");
                EditorApplication.Exit(1);
            }
        }

        // Uses reflection so this file still compiles on Linux Android CI images where WebGLSupport is not installed.
        static void SetWebGLCodeOptimization(string enumName)
        {
            var settingsType = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions");
            var enumType = Type.GetType("UnityEditor.WebGL.WasmCodeOptimization, UnityEditor.WebGL.Extensions");
            if (settingsType == null || enumType == null)
            {
                Debug.LogWarning(
                    "[FastBuild] Could not locate UnityEditor.WebGL.UserBuildSettings; using default WebGL code optimization."
                );
                return;
            }

            var prop = settingsType.GetProperty("codeOptimization", BindingFlags.Public | BindingFlags.Static);
            if (prop == null)
            {
                Debug.LogWarning("[FastBuild] Could not locate UserBuildSettings.codeOptimization property.");
                return;
            }

            object value = Enum.Parse(enumType, enumName);
            prop.SetValue(null, value);
            Debug.Log($"[FastBuild] WebGL codeOptimization = {value}");
        }

        static bool HasFlag(string flag) =>
            Environment.GetCommandLineArgs().Any(a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));

        static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }
    }
}
