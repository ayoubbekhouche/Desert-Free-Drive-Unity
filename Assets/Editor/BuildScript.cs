using System.IO;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace DesertDrive.Editor
{
    public static class BuildScript
    {
        public static void BuildAndroid()
        {
            PlayerSettings.companyName = "Ayoub";
            PlayerSettings.productName = "Desert Free Drive";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,
                "com.ayoub.desertfreedrive");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/icon.png");
            if (icon != null)
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new[] { icon });
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,
                ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            string dir = "build/Android";
            Directory.CreateDirectory(dir);
            var report = BuildPipeline.BuildPlayer(
                new[] { "Assets/Scenes/Main.unity" },
                dir + "/DesertFreeDrive.apk",
                BuildTarget.Android,
                BuildOptions.None);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("Android build failed: " + report.summary.result);
            Debug.Log("APK built: " + dir + "/DesertFreeDrive.apk");
        }
    }

    // Marks the APK as a game and adds the vibrate permission.
    public class GameManifestPostProcess : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder { get { return 1; } }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src/main/AndroidManifest.xml");
            if (!File.Exists(manifestPath)) return;
            XDocument doc = XDocument.Load(manifestPath);
            XNamespace android = "http://schemas.android.com/apk/res/android";
            XElement manifest = doc.Root;
            if (manifest == null) return;
            XElement application = manifest.Element("application");
            if (application == null) return;
            application.SetAttributeValue(android + "isGame", "true");
            application.SetAttributeValue(android + "appCategory", "game");
            bool hasVibrate = false;
            foreach (XElement perm in manifest.Elements("uses-permission"))
                if ((string)perm.Attribute(android + "name") == "android.permission.VIBRATE")
                    hasVibrate = true;
            if (!hasVibrate)
            {
                var vp = new XElement("uses-permission");
                vp.SetAttributeValue(android + "name", "android.permission.VIBRATE");
                manifest.AddFirst(vp);
            }
            foreach (XElement activity in application.Elements("activity"))
            {
                foreach (XElement filter in activity.Elements("intent-filter"))
                {
                    bool isLauncher = false;
                    bool hasGame = false;
                    foreach (XElement cat in filter.Elements("category"))
                    {
                        string name = (string)cat.Attribute(android + "name");
                        if (name == "android.intent.category.LAUNCHER") isLauncher = true;
                        if (name == "android.intent.category.GAME") hasGame = true;
                    }
                    if (isLauncher && !hasGame)
                    {
                        var gameCat = new XElement("category");
                        gameCat.SetAttributeValue(android + "name",
                            "android.intent.category.GAME");
                        filter.Add(gameCat);
                    }
                }
            }
            doc.Save(manifestPath);
        }
    }
}
