using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse.Editor
{
    public static partial class SceneAuthoring
    {
        private static Toggle SettingsToggle(RectTransform root, string label, float bottom, float top)
        {
            var back = Image(root, label, .09f, bottom, .91f, top, Navy);
            back.raycastTarget = true;
            var box = Image(back.rectTransform, "Checkbox", .05f, .21f, .14f, .79f, PanelColor);
            var check = Image(box.rectTransform, "Checked", .17f, .17f, .83f, .83f, Accent);
            Text(back.rectTransform, "Label", label, 34, .20f, 0, .98f, 1, White, TextAlignmentOptions.Left);
            var toggle = back.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = back;
            toggle.graphic = check;
            return toggle;
        }

        private static StepSettingsView BuildStepSettings(RectTransform root, TMP_Text source)
        {
            var open = Button(root, "Settings", "Settings", .047f, .263f, .241f, .307f);
            StyleGear(open, root.Find("Top bar"));
            var banner = Button(root, "Real steps banner", "", .047f, .168f, .272f, .257f);
            banner.GetComponentInChildren<TMP_Text>().fontSize = 22;
            banner.gameObject.SetActive(false);
            var settings = Popup(root, "Settings panel", "Settings", out var close);
            var currentSource = Text(settings, "Current source", "", 35, .08f, .64f, .92f, .79f, White);
            var real = SettingsToggle(settings, "Real steps / Simulated", .43f, .59f);
            var mute = SettingsToggle(settings, "Mute audio", .235f, .395f);
            var playerHandle = Text(settings, "Player handle", "", welcomeTheme.SmallSize, .08f,.77f,.92f,.86f,welcomeTheme.Ink);
            StyleSettings(settings.gameObject);
            settings.gameObject.SetActive(false);
            var mask = Image(root, "PermissionExplainer", 0, 0, 1, 1, new Color(.02f, .025f, .06f, .88f));
            mask.raycastTarget = true;
            var card = Image(mask.rectTransform, "Permission card", .08f, .26f, .92f, .74f, PanelColor).rectTransform;
            Text(card, "Heading", "Count your steps?", 49, .06f, .77f, .94f, .94f, Accent);
            Text(card, "Permission explanation", "We count your steps. Nothing else. No GPS.",
                40, .09f, .44f, .91f, .74f, White);
            var allow = Button(card, "Allow step counting", "Allow step counting", .13f, .235f, .87f, .40f);
            var simulate = Button(card, "Use simulated steps", "Use simulated steps", .13f, .06f, .87f, .205f);
            mask.gameObject.SetActive(false);
            var view = root.gameObject.AddComponent<StepSettingsView>();
            Bind(view, "settings", settings.gameObject, "playerHandle", playerHandle, "explainer", mask.gameObject, "open", open, "close", close,
                "allow", allow, "simulate", simulate, "banner", banner, "source", source, "currentSource", currentSource,
                "bannerLabel", banner.GetComponentInChildren<TMP_Text>(), "real", real, "mute", mute);
            var values = new SerializedObject(view);
            values.FindProperty("realColor").colorValue = Accent;
            values.FindProperty("simulatedColor").colorValue = Hex(0xFFC46B);
            values.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        [MenuItem("The Next Stop/Apply Android Step Settings")]
        public static void ApplyAndroidStepSettings()
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (asset == null) throw new InvalidOperationException("Could not load Unity Player Settings.");
            var settings = new SerializedObject(asset);
            settings.FindProperty("activeInputHandler").intValue = 0;
            settings.FindProperty("useCustomMainManifest").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("STEPVERSE_ANDROID_SETTINGS oldInput=true customMainManifest=true");
        }
        public static void BuildAndroidSteps()
        {
            Directory.CreateDirectory("Builds/Android");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = "Builds/Android/TheNextStop.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Android build returned {report.summary.result} ({report.summary.totalErrors} errors).");
            Debug.Log($"NEXT_STOP_ANDROID_BUILD bytes={new FileInfo("Builds/Android/TheNextStop.apk").Length}");
        }
    }
}
