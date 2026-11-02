using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StickFighter.Editor
{
    public static class AndroidCandidateBuilder
    {
        [Serializable]
        private sealed class SourceFile
        {
            public string path;
            public string sha256;
        }

        [Serializable]
        private sealed class CandidateReport
        {
            public string generatedUtc;
            public string editorVersion;
            public string sourceCommit;
            public bool workingTreeDirty;
            public string scene = OfflineGameBuilder.ScenePath;
            public string result = "NotBuilt";
            public string error;
            public string apk;
            public string apkSha256;
            public string applicationId;
            public string version;
            public int versionCode;
            public int minSdk;
            public string targetSdk;
            public string architectures;
            public bool developmentBuild = true;
            public bool gameplayValidated = false;
            public string[] notRun = { "Unity tests", "Gameplay/playtests", "Device performance", "Clean install/update", "Audio listening" };
            public SourceFile[] sources;
        }

        [MenuItem("Tools/Stick Fighter/Build/Android candidate APK")]
        public static void Build()
        {
            BuildTo(OutputArgument() ?? "Builds/Android/StickFighter-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".apk");
        }

        public static void BuildTo(string output)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Build from Edit Mode after scripts finish compiling.");
            string apk = Path.GetFullPath(output);
            if (!apk.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Choose an APK output path.", nameof(output));
            Directory.CreateDirectory(Path.GetDirectoryName(apk));
            string reportPath = Path.ChangeExtension(apk, ".build.json");
            var report = new CandidateReport
            {
                generatedUtc = DateTime.UtcNow.ToString("O"), editorVersion = Application.unityVersion,
                sourceCommit = Git("rev-parse HEAD"), workingTreeDirty = Git("status --porcelain").Length > 0,
                applicationId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
                version = PlayerSettings.bundleVersion, versionCode = PlayerSettings.Android.bundleVersionCode,
                minSdk = (int)PlayerSettings.Android.minSdkVersion, targetSdk = PlayerSettings.Android.targetSdkVersion.ToString(),
                architectures = PlayerSettings.Android.targetArchitectures.ToString(), apk = apk,
                sources = SnapshotSources()
            };
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            bool previousExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            try
            {
                if (!File.Exists(report.scene)) throw new FileNotFoundException("The existing UI game scene is missing.", report.scene);
                var open = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(report.scene);
                if (open.IsValid() && open.isDirty) throw new InvalidOperationException("Save the current UI scene before building; unsaved changes were preserved.");
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Android Build Support is not loaded. Install it for this Editor and restart the Editor if needed.");
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    throw new InvalidOperationException("Switch the active build platform to Android, wait for compilation/import, then build again.");
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                var built = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { report.scene }, locationPathName = apk,
                    target = BuildTarget.Android, options = BuildOptions.Development
                });
                report.result = built.summary.result.ToString();
                if (built.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Android candidate build failed with " + built.summary.totalErrors + " errors. See the Editor build log.");
                report.apkSha256 = Hash(apk);
                CopyHandover(Path.GetDirectoryName(apk));
            }
            catch (Exception exception)
            {
                if (report.result == "NotBuilt") report.result = "Blocked";
                else if (report.result == BuildResult.Succeeded.ToString()) report.result = "HandoverFailed";
                report.error = exception.Message;
                throw;
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousBundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExport;
                File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            }
        }

        private static string OutputArgument()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-buildOutput") return args[i + 1];
            return null;
        }

        private static SourceFile[] SnapshotSources()
        {
            return new[] { "Assets", "Packages", "ProjectSettings" }
                .SelectMany(root => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => new SourceFile { path = path.Replace('\\', '/'), sha256 = Hash(path) }).ToArray();
        }

        private static string Hash(string path)
        {
            using (var algorithm = SHA256.Create())
            using (var stream = File.OpenRead(path))
                return BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        private static string Git(string arguments)
        {
            using (var process = Process.Start(new ProcessStartInfo("git", arguments)
            { WorkingDirectory = Directory.GetCurrentDirectory(), RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true }))
            {
                string value = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
                if (process.ExitCode != 0) throw new IOException("Cannot record the source identity for this candidate.");
                return value;
            }
        }

        private static void CopyHandover(string destination)
        {
            string credits = Path.Combine(destination, "Credits");
            Directory.CreateDirectory(credits);
            File.Copy("Assets/UIReview/Art/OFL.txt", Path.Combine(credits, "LilitaOne-OFL.txt"), true);
            File.Copy("Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt", Path.Combine(credits, "LiberationSans-OFL.txt"), true);
            File.Copy("Docs/Design-v2/ASSET_MANIFEST.md", Path.Combine(credits, "ASSET_MANIFEST.md"), true);
            File.Copy("Assets/StickFighter/Audio/README.md", Path.Combine(credits, "AUDIO_PROVENANCE.md"), true);
            File.Copy("Docs/Design-v2/PLAY_GUIDE.md", Path.Combine(destination, "PLAY_GUIDE.md"), true);
            File.Copy("Docs/Design-v2/ACCEPTANCE_CHECKLIST.md", Path.Combine(destination, "ACCEPTANCE_CHECKLIST.md"), true);
            string examples = Path.Combine(destination, "ExampleMoves");
            Directory.CreateDirectory(examples);
            foreach (string file in Directory.EnumerateFiles("Docs/Design-v2/examples", "*.json"))
                File.Copy(file, Path.Combine(examples, Path.GetFileName(file)), true);
        }
    }
}
