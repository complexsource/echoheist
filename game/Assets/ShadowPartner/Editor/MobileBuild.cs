using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ShadowPartner.Editor
{
    public static class MobileBuild
    {
        private const string DevelopmentId = "com.shadowpartner.reactorzero.dev";
        private const string Scene = "Assets/ShadowPartner/Scenes/ReactorZero.unity";

        [MenuItem("Reactor Zero/Build Android Development APK")]
        public static void AndroidDev()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, DevelopmentId);
            PlayerSettings.Android.useCustomKeystore = false;
            BuildAndroid("Builds/Android/ReactorZero-dev.apk", false);
        }

        public static void AndroidRelease()
        {
            string id = Required("REACTOR_ANDROID_APP_ID");
            string key = Required("REACTOR_ANDROID_KEYSTORE");
            string storePassword = Required("REACTOR_ANDROID_STORE_PASSWORD");
            string alias = Required("REACTOR_ANDROID_ALIAS");
            string keyPassword = Required("REACTOR_ANDROID_KEY_PASSWORD");
            string previousId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            bool customKeystore = PlayerSettings.Android.useCustomKeystore;
            string previousKey = PlayerSettings.Android.keystoreName;
            string previousAlias = PlayerSettings.Android.keyaliasName;
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id);
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = key;
                PlayerSettings.Android.keystorePass = storePassword;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = keyPassword;
                BuildAndroid("Builds/Android/ReactorZero-release.aab", true);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, previousId);
                PlayerSettings.Android.useCustomKeystore = customKeystore;
                PlayerSettings.Android.keystoreName = previousKey;
                PlayerSettings.Android.keyaliasName = previousAlias;
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
            }
        }

        private static void BuildAndroid(string path, bool release)
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = release;
            Build(BuildTarget.Android, path, release ? BuildOptions.None : BuildOptions.Development);
        }

        [MenuItem("Reactor Zero/Export iOS Xcode Project")]
        public static void IosExport()
        {
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;
            PlayerSettings.iOS.appleDeveloperTeamID = "";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            Build(BuildTarget.iOS, "Builds/iOS/Xcode", BuildOptions.None);
        }

        [MenuItem("Reactor Zero/Build Web Player")]
        public static void Web()
        {
            // Static hosts such as GitHub Pages don't offer custom Content-Encoding headers.
            PlayerSettings.WebGL.template = "PROJECT:ReactorZero";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.initialMemorySize = 32;
            PlayerSettings.WebGL.maximumMemorySize = 512;
            Build(BuildTarget.WebGL, "Builds/Web", BuildOptions.None);
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Web"));
            File.Copy(Path.Combine(Application.dataPath, "ShadowPartner/ReactorIcon.png"),
                Path.Combine(root, "icon.png"), true);
            File.WriteAllText(Path.Combine(root, ".nojekyll"), "");
        }

        [MenuItem("Shadow Runner/Build Web Player")]
        public static void RunnerWeb()
        {
            var orientation = PlayerSettings.defaultInterfaceOrientation;
            var template = PlayerSettings.WebGL.template;
            try
            {
                PlayerSettings.WebGL.template = "PROJECT:ShadowRunner";
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.nameFilesAsHashes = true;
                Build(BuildTarget.WebGL, "Builds/Runner", BuildOptions.None, "Assets/Runner/ShadowRunner.unity");
                string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Runner"));
                string assets = Path.Combine(Application.dataPath, "ShadowPartner");
                foreach(string font in new[] { "BarlowCondensed-Bold.ttf", "Barlow-SemiBold.ttf" })
                    File.Copy(Path.Combine(assets,"Resources",font), Path.Combine(root,font), true);
                foreach(string file in new[] { "barlow-OFL.txt", "barlowcondensed-OFL.txt" })
                    File.Copy(Path.Combine(assets,file),Path.Combine(root,file),true);
                foreach(string file in Directory.GetFiles(Path.Combine(Application.dataPath, "../../web/runner")))
                    File.Copy(file,Path.Combine(root,Path.GetFileName(file)),true);
            }
            finally
            {
                PlayerSettings.defaultInterfaceOrientation = orientation;
                PlayerSettings.WebGL.template = template;
            }
        }

        private static string Required(string name) =>
            Environment.GetEnvironmentVariable(name) ??
                throw new BuildFailedException($"Set {name} in the build environment.");

        private static void Build(BuildTarget target, string relativePath, BuildOptions flags, string scene = Scene)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
                throw new BuildFailedException($"Install Unity {Application.unityVersion} support for {target}.");
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new BuildFailedException($"Switch to {target} before building. Batch runs must pass -buildTarget.");
            PlayerSettings.defaultInterfaceOrientation = scene == Scene ? UIOrientation.Portrait : UIOrientation.LandscapeLeft;
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../..", relativePath));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { scene }, target = target, locationPathName = path, options = flags
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{target} failed with {report.summary.totalErrors} errors.");
            string artifact = target == BuildTarget.iOS
                ? Path.Combine(path, "Unity-iPhone.xcodeproj", "project.pbxproj")
                : target == BuildTarget.WebGL ? Path.Combine(path, "index.html") : path;
            if (!File.Exists(artifact))
                throw new BuildFailedException($"{target} reported success but did not write {artifact}.");
            Debug.Log($"{target} succeeded at {path} ({report.summary.totalSize} bytes).");
        }
    }
}
