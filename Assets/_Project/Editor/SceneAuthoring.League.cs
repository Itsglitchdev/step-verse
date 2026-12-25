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
        private static GremlinView AuthorMiniGremlin()
        {
            var root = Box(null, "MiniGremlin", 0, 0, 1, 1);
            var view = BuildGremlin(root);
            return SavePrefab(view, Prefabs + "/UI/MiniGremlin.prefab");
        }

        private static GremlinView Mini(RectTransform parent, GremlinView prefab, float x0, float y0, float x1, float y1)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
            var rect = (RectTransform)instance.transform;
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return instance.GetComponent<GremlinView>();
        }

        private static LeagueRowView AuthorLeagueRow(GremlinView mini)
        {
            var root = Box(null, "LeagueRow", 0, 0, 1, 1);
            root.gameObject.AddComponent<LayoutElement>().preferredHeight = 83;
            var background = Image(root, "Row background", 0, 0, 1, 1, PanelColor);
            var band = Image(root, "Zone band", 0, 0, .017f, 1, Accent);
            var zone = Text(root, "Zone label", "", 18, .06f, .72f, .63f, .99f, Accent, TextAlignmentOptions.Left);
            var rank = Text(root, "Rank", "", 28, .035f, .05f, .092f, .76f, White);
            var actor = Mini(root, mini, .092f, 0, .205f, .88f);
            var online = Image(root, "Online", .190f, .61f, .205f, .78f, Accent);
            online.sprite = Art("Spark");
            online.preserveAspect = true;
            var name = Text(root, "Handle and title", "", 27, .225f, .03f, .63f, .72f, White, TextAlignmentOptions.Left);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            var score = Text(root, "Weekly steps", "", 27, .65f, .05f, .82f, .80f, White);
            var badge = Text(root, "Source badge", "", 20, .83f, .03f, .985f, .78f, Accent);
            var view = root.gameObject.AddComponent<LeagueRowView>();
            Bind(view, "rank", rank, "player", name, "steps", score, "badge", badge, "zone", zone,
                "background", background, "band", band, "online", online, "gremlin", actor);
            var values = new SerializedObject(view);
            values.FindProperty("normal").colorValue = PanelColor;
            values.FindProperty("own").colorValue = Hex(0x4A6A59);
            values.FindProperty("promotion").colorValue = Hex(0x76CB91);
            values.FindProperty("demotion").colorValue = Hex(0xEF8185);
            values.FindProperty("top").colorValue = Hex(0xE6BB73);
            values.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(view, Prefabs + "/UI/LeagueRow.prefab");
        }

        private static LeaguePanelView BuildLeaguePanel(RectTransform body, LeagueRowView row, out Button global)
        {
            var panel = Popup(body, "League panel", "League", out var close);
            var banner = Image(panel, "Tier color", .05f, .84f, .95f, .995f, PanelColor);
            banner.transform.SetAsFirstSibling();
            var title = Text(panel, "Tier banner", "", 34, .06f, .81f, .94f, .87f, Accent);
            var timer = Text(panel, "Week countdown", "", 25, .06f, .766f, .94f, .815f, White);
            var status = Text(panel, "League status", "Joining league...", 23, .05f, .67f, .95f, .766f, White);
            var scrollRoot = Image(panel, "League scroll", .045f, .16f, .955f, .664f, Navy);
            scrollRoot.raycastTarget = true;
            var viewport = Box(scrollRoot.rectTransform, "Viewport", .02f, 0, .98f, 1);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = List(viewport, "League rows", 0, 1, 1, 1);
            content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 5;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 44;
            var closeRt = (RectTransform)close.transform;
            closeRt.anchorMin = new Vector2(.07f, .035f);
            closeRt.anchorMax = new Vector2(.45f, .125f);
            global = Button(panel, "Global today", "Global today", .55f, .035f, .93f, .125f);
            UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(global.onClick, panel.gameObject.SetActive, false);
            var view = panel.gameObject.AddComponent<LeaguePanelView>();
            Bind(view, "tier", title, "timer", timer, "status", status, "header", banner, "close", close, "scroll", scroll, "prefab", row);
            var properties = new SerializedObject(view);
            var colors = properties.FindProperty("tierColors");
            var palette = new[] { Hex(0x67547B), Hex(0x355F54), Hex(0x445982), Hex(0x785737) };
            colors.arraySize = palette.Length;
            for (int i = 0; i < palette.Length; i++) colors.GetArrayElementAtIndex(i).colorValue = palette[i];
            properties.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            return view;
        }

        private static RectTransform LeagueOverlay(string name, string title, out RectTransform overlay)
        {
            var shade = Image(null, name, 0, 0, 1, 1, new Color(.02f, .025f, .06f, .85f));
            shade.raycastTarget = true;
            overlay = shade.rectTransform;
            var card = Image(overlay, name + " card", .08f, .23f, .92f, .80f, PanelColor).rectTransform;
            Text(card, "Heading", title, 47, .04f, .82f, .96f, .99f, Accent);
            return card;
        }

        private static LeagueRevealView BuildWalkingReveal(RectTransform body, GremlinView mini, int chestCount)
        {
            var card = LeagueOverlay("WalkingReveal", "While you were walking...", out var overlay);
            var actor = Mini(card, mini, .31f, .47f, .69f, .81f);
            var steps = Text(card, "Steps since last visit", "", 48, .06f, .40f, .94f, .49f, Accent);
            var arrow = Text(card, "Rank arrow", "", 42, .08f, .31f, .25f, .42f, Accent);
            var rank = Text(card, "Rank change", "", 34, .24f, .32f, .91f, .41f, White);
            var names = Text(card, "Players passed", "", 25, .09f, .235f, .91f, .32f, White);
            var ready = Text(card, "Chests ready", "Chests ready", 24, .08f, .188f, .92f, .234f, Accent);
            var icons = new GameObject[chestCount];
            for (int i = 0; i < icons.Length; i++)
            {
                float x = .22f + .15f * i;
                var icon = Image(card, "Ready chest " + (i + 1), x, .119f, x + .115f, .186f, White);
                icon.sprite = Art("Chest");
                icon.preserveAspect = true;
                icons[i] = icon.gameObject;
            }
            var chests = Button(card, "Walk open chests", "Open chests", .05f, .025f, .48f, .112f);
            var league = Button(card, "Walk see league", "See league", .52f, .025f, .95f, .112f);
            var view = overlay.gameObject.AddComponent<LeagueRevealView>();
            Bind(view, "steps", steps, "rank", rank, "names", names, "arrow", arrow, "ready", ready, "chestIcons", icons,
                "chests", chests, "leagueButton", league, "gremlin", actor);
            overlay.gameObject.SetActive(false);
            var prefab = SavePrefab(view, Prefabs + "/UI/WalkingReveal.prefab");
            return ((GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, body)).GetComponent<LeagueRevealView>();
        }

        private static GameObject BuildWeekPopup(RectTransform body, out TMP_Text result, out Button dismiss)
        {
            var card = LeagueOverlay("Last week", "Last week", out var overlay);
            Text(card, "Weekly result", "", 43, .06f, .24f, .94f, .80f, White);
            Button(card, "Dismiss last week", "Continue", .24f, .06f, .76f, .17f);
            overlay.gameObject.SetActive(false);
            var prefab = SavePrefab(overlay, Prefabs + "/UI/LastWeek.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, body);
            result = instance.transform.Find("Last week card/Weekly result").GetComponent<TMP_Text>();
            dismiss = instance.transform.Find("Last week card/Dismiss last week").GetComponent<Button>();
            return instance;
        }

        private static LeagueHomeView BuildLeagueHome(RectTransform body, LeaguePanelView panel, HomeNavigation navigation,
            GremlinView mini, int chestCount)
        {
            var rival = Button(body, "Rival chip", "", .72f, .247f, .97f, .344f);
            var rivalText = rival.GetComponentInChildren<TMP_Text>();
            rivalText.fontSize = 25;
            rival.gameObject.SetActive(false);
            var joining = Text(body, "League joining or error", "Joining league...", 23, .72f, .247f, .97f, .344f, White);
            var walking = BuildWalkingReveal(body, mini, chestCount);
            var week = BuildWeekPopup(body, out var message, out var dismiss);
            var view = body.gameObject.AddComponent<LeagueHomeView>();
            Bind(view, "rival", rival, "rivalText", rivalText, "joining", joining, "weekMessage", message,
                "dismissWeek", dismiss, "navigation", navigation, "panel", panel, "walking", walking, "lastWeek", week);
            return view;
        }

        public static void BuildWindowsLeague()
        {
            Directory.CreateDirectory("Builds/Windows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = "Builds/Windows/TheNextStop.exe", target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build returned {report.summary.result} ({report.summary.totalErrors} errors).");
            Debug.Log($"STEPVERSE_WINDOWS_BUILD bytes={report.summary.totalSize}");
        }
    }
}
