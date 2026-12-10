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

        private const string HeistScene="Assets/Runner/EchoHeist.unity";

        [MenuItem("Echo Heist/Build Web Player")]
        public static void RunnerWeb() => Heist(BuildTarget.WebGL, "Builds/EchoWeb");
        [MenuItem("Echo Heist/Build Android APK")]
        public static void EchoAndroid() => Heist(BuildTarget.Android,"Builds/EchoHeist/Android/EchoHeist.apk");
        [MenuItem("Echo Heist/Build Android test bundle")]
        public static void EchoTestBundle() => Heist(BuildTarget.Android,"Builds/EchoHeist/AndroidBundle/EchoHeist-test.aab");
        public static void EchoStoreBundle()
        {
            string store=Required("ECHO_ANDROID_KEYSTORE"), alias=Required("ECHO_ANDROID_ALIAS");
            string password=Required("ECHO_ANDROID_STORE_PASSWORD"), keyPassword=Required("ECHO_ANDROID_KEY_PASSWORD");
            if(!Path.IsPathRooted(store) || !File.Exists(store) ||
               string.Equals(Path.GetFileName(store),"debug.keystore",StringComparison.OrdinalIgnoreCase) ||
               string.Equals(alias,"androiddebugkey",StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Supply the path and alias of an Android upload key.");
            bool custom=PlayerSettings.Android.useCustomKeystore;
            string previous=PlayerSettings.Android.keystoreName, oldAlias=PlayerSettings.Android.keyaliasName;
            try{
                PlayerSettings.Android.useCustomKeystore=true;
                PlayerSettings.Android.keystoreName=store;
                PlayerSettings.Android.keystorePass=password;
                PlayerSettings.Android.keyaliasName=alias;
                PlayerSettings.Android.keyaliasPass=keyPassword;
                Heist(BuildTarget.Android,"Builds/EchoHeist/AndroidRelease/EchoHeist-release.aab",true);
            }
            finally{
                PlayerSettings.Android.keystorePass=PlayerSettings.Android.keyaliasPass="";
                PlayerSettings.Android.keystoreName=previous;
                PlayerSettings.Android.keyaliasName=oldAlias;
                PlayerSettings.Android.useCustomKeystore=custom;
            }
        }
        [MenuItem("Echo Heist/Export iOS")]
        public static void EchoIos() => Heist(BuildTarget.iOS,"Builds/EchoHeist/iOS/Xcode");
        static void Heist(BuildTarget target,string path,bool signedBundle=false)
        {
            bool web=target==BuildTarget.WebGL, android=target==BuildTarget.Android;
            var platform=android?NamedBuildTarget.Android:NamedBuildTarget.iOS;
            var orientation=PlayerSettings.defaultInterfaceOrientation;
            var template=PlayerSettings.WebGL.template;
            var memory=PlayerSettings.WebGL.initialMemorySize;
            string id=PlayerSettings.GetApplicationIdentifier(platform), name=PlayerSettings.productName, version=PlayerSettings.bundleVersion;
            var previous=new System.Collections.Generic.Dictionary<PlatformIconKind,PlatformIcon[]>();
            bool splash=PlayerSettings.SplashScreen.show;
            bool outside=PlayerSettings.Android.renderOutsideSafeArea;
            bool portrait=PlayerSettings.allowedAutorotateToPortrait, upside=PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            bool left=PlayerSettings.allowedAutorotateToLandscapeLeft, right=PlayerSettings.allowedAutorotateToLandscapeRight;
            bool wasBundle=EditorUserBuildSettings.buildAppBundle, wasCustom=PlayerSettings.Android.useCustomKeystore;
            int code=PlayerSettings.Android.bundleVersionCode;
            string buildNumber=PlayerSettings.iOS.buildNumber;
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Runner/EchoIcon.png");
            if(!icon) throw new BuildFailedException("Echo Heist icon missing.");
            try
            {
                PlayerSettings.productName="Echo Heist";
                PlayerSettings.bundleVersion="1.4.1";
                if(android)PlayerSettings.Android.bundleVersionCode=7;
                if(target==BuildTarget.iOS)PlayerSettings.iOS.buildNumber="6";
                PlayerSettings.SplashScreen.show=false;
                if(!web)
                {
                    PlayerSettings.allowedAutorotateToLandscapeLeft=PlayerSettings.allowedAutorotateToLandscapeRight=true;
                    PlayerSettings.allowedAutorotateToPortrait=PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
                    PlayerSettings.SetApplicationIdentifier(platform,"com.complexsource.echoheist");
                    PlayerSettings.SetScriptingBackend(platform,ScriptingImplementation.IL2CPP);
                    foreach(var kind in PlayerSettings.GetSupportedIconKinds(platform))
                    {
                        previous[kind]=PlayerSettings.GetPlatformIcons(platform,kind);
                        var icons=PlayerSettings.GetPlatformIcons(platform,kind);
                        foreach(var slot in icons)
                        {
                            var layers=new Texture2D[slot.minLayerCount];
                            for(int j=0;j<layers.Length;j++)layers[j]=icon;
                            slot.SetTextures(layers);
                        }
                        PlayerSettings.SetPlatformIcons(platform,kind,icons);
                    }
                    if(android)
                    {
                        EditorUserBuildSettings.buildAppBundle=path.EndsWith(".aab",StringComparison.Ordinal);
                        PlayerSettings.Android.useCustomKeystore=signedBundle;
                        PlayerSettings.Android.renderOutsideSafeArea=true;
                        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                    }
                    else
                    {
                        PlayerSettings.iOS.appleEnableAutomaticSigning=false;
                        PlayerSettings.iOS.appleDeveloperTeamID="";
                    }
                }
                else
                {
                    PlayerSettings.WebGL.template="PROJECT:EchoHeist";
                    PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
                    PlayerSettings.WebGL.decompressionFallback=true;
                    PlayerSettings.WebGL.nameFilesAsHashes=true;
                    PlayerSettings.WebGL.initialMemorySize=64;
                    PlayerSettings.WebGL.maximumMemorySize=512;
                }
                Build(target,path,BuildOptions.None,HeistScene);
                if(!web)return;
                string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../..",path));
                string assets=Path.Combine(Application.dataPath,"ShadowPartner");
                foreach(string font in new[] { "BarlowCondensed-Bold.ttf", "Barlow-SemiBold.ttf" })
                    File.Copy(Path.Combine(assets,"Resources",font),Path.Combine(root,font),true);
                foreach(string file in new[] { "barlow-OFL.txt", "barlowcondensed-OFL.txt" })
                    File.Copy(Path.Combine(assets,file),Path.Combine(root,file),true);
                File.Copy(Path.Combine(Application.dataPath,"Runner/EchoIcon.png"),Path.Combine(root,"icon.png"),true);
                foreach(string file in Directory.GetFiles(Path.Combine(Application.dataPath,"../../web/runner")))
                    File.Copy(file,Path.Combine(root,Path.GetFileName(file)),true);
            }
            finally
            {
                if(!web)
                {
                    foreach(var pair in previous)PlayerSettings.SetPlatformIcons(platform,pair.Key,pair.Value);
                    PlayerSettings.SetApplicationIdentifier(platform,id);
                    PlayerSettings.allowedAutorotateToPortrait=portrait;PlayerSettings.allowedAutorotateToPortraitUpsideDown=upside;
                    PlayerSettings.allowedAutorotateToLandscapeLeft=left;PlayerSettings.allowedAutorotateToLandscapeRight=right;
                }
                PlayerSettings.SplashScreen.show=splash;
                if(android){
                    PlayerSettings.Android.renderOutsideSafeArea=outside;
                    PlayerSettings.Android.bundleVersionCode=code;
                    PlayerSettings.Android.useCustomKeystore=wasCustom;
                    EditorUserBuildSettings.buildAppBundle=wasBundle;
                }
                if(target==BuildTarget.iOS)PlayerSettings.iOS.buildNumber=buildNumber;
                PlayerSettings.productName=name;PlayerSettings.bundleVersion=version;
                PlayerSettings.defaultInterfaceOrientation=orientation;
                PlayerSettings.WebGL.template=template;
                PlayerSettings.WebGL.initialMemorySize=memory;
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
            PlayerSettings.defaultInterfaceOrientation = scene == Scene ? UIOrientation.Portrait : target == BuildTarget.WebGL ? UIOrientation.LandscapeLeft : UIOrientation.AutoRotation;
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
