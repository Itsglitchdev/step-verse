using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StepVerse.Editor
{
    public static partial class SceneAuthoring
    {
        private const string Project = "Assets/_Project";
        private const string BootPath = Project + "/Scenes/Boot/Boot.unity";
        private const string LegacyLobbyPath = Project + "/Scenes/Lobby/Lobby.unity";
        private const string HomePath = Project + "/Scenes/Home/Home.unity";
        private const string Prefabs = Project + "/Prefabs";
        private static readonly Color Navy = new(.065f, .085f, .14f);
        private static readonly Color PanelColor = new(.135f, .17f, .245f);
        private static readonly Color Accent = new(.67f, .98f, .55f);
        private static readonly Color White = new(.94f, .97f, 1f);
        private static TMP_FontAsset font;
        private static bool parkedEnabled;

        [MenuItem("StepVerse/Build Scenes and Prefabs")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Directory.CreateDirectory(Prefabs + "/UI");
            Directory.CreateDirectory(Project + "/Art");
            AssetDatabase.Refresh();
            font = TMP_Settings.defaultFontAsset;
            if (font == null)
                throw new InvalidOperationException("TextMeshPro default font is missing.");

            parkedEnabled = AssetDatabase.LoadAssetAtPath<GameConfig>(Project + "/ScriptableObjects/GameConfig.asset").Rules.parkedFeaturesEnabled;
            RenameHomeScene();
            CreateRingAsset();
            AuthorHomeArt();
            AuthorWardrobeArt();
            AuthorCanvasAssets();
            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var serviceAsset = CreateServicePrefab();
            CreateRow("LeaderboardRow", 29, 37, TextAlignmentOptions.TopLeft);
            CreateRow("SquadMemberRow", 34, 40, TextAlignmentOptions.Center);
            CreateToast();
            CreateMapCard();
            BuildBoot(serviceAsset);
            EditorSceneManager.SaveScene(boot, TouchGrassWelcomePath);

            var lobby = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            font = TMP_Settings.defaultFontAsset;
            var ring = AssetDatabase.LoadAssetAtPath<Sprite>(Project + "/Art/StepRing.png");
            var boardRow = LoadPrefab<TMP_Text>("LeaderboardRow");
            var memberRow = LoadPrefab<TMP_Text>("SquadMemberRow");
            var toast = LoadPrefab<TMP_Text>("Toast");
            var card = LoadPrefab<MapCardView>("MapCard");
            BuildLobby(ring, boardRow, memberRow, toast, card);
            EditorSceneManager.SaveScene(lobby, HomePath);
            var canvas = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            font = TMP_Settings.defaultFontAsset;
            BuildCanvas(LoadPrefab<TMP_Text>("LeaderboardRow"), LoadPrefab<TMP_Text>("SquadMemberRow"),
                LoadPrefab<TMP_Text>("Toast"), AssetDatabase.LoadAssetAtPath<Sprite>(Project + "/Art/StepRing.png"));
            EditorSceneManager.SaveScene(canvas, CanvasPath);
            var activeScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootPath, true),
                new EditorBuildSettingsScene(HomePath, true)
            };
            if (parkedEnabled)
                activeScenes.Add(new EditorBuildSettingsScene(CanvasPath, true));
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(NextStopScene) != null)
                activeScenes.Insert(0, new EditorBuildSettingsScene(NextStopScene, true));
            EditorBuildSettings.scenes = activeScenes.ToArray();
            AssetDatabase.SaveAssets();
            WriteHierarchy();
            if (!Application.isBatchMode)
                EditorSceneManager.OpenScene(BootPath);
            Debug.Log("STEPVERSE_SCENES_SAVED: Boot, Home and parked MapCanvas");
        }

        private static void RenameHomeScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(HomePath) != null) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LegacyLobbyPath) != null)
            {
                CheckAssetOperation(AssetDatabase.RenameAsset(LegacyLobbyPath, "Home"));
            }
            if (!AssetDatabase.IsValidFolder(Project + "/Scenes/Home"))
                AssetDatabase.CreateFolder(Project + "/Scenes", "Home");
            var renamed = Project + "/Scenes/Lobby/Home.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(renamed) != null)
                CheckAssetOperation(AssetDatabase.MoveAsset(renamed, HomePath));
        }

        private static void CheckAssetOperation(string error)
        {
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        }

        private static GameServices CreateServicePrefab()
        {
            var root = new GameObject("GameServices");
            var services = root.AddComponent<GameServices>();
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            var audio = root.AddComponent<AudioManager>();
            Bind(audio, "source", source);
            Bind(services, "config", AssetDatabase.LoadAssetAtPath<GameConfig>(Project + "/ScriptableObjects/GameConfig.asset"),
                "audioManager", audio);
            return SavePrefab(services, Prefabs + "/GameServices.prefab");
        }

        private static TMP_Text CreateRow(string name, int fontSize, int height, TextAlignmentOptions alignment)
        {
            var text = Text(null, name, "", fontSize, 0, 0, 1, 1, White, alignment);
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return SavePrefab(text, Prefabs + "/UI/" + name + ".prefab");
        }

        private static TMP_Text CreateToast()
        {
            var text = Text(null, "Toast", "", 30, 0, 0, 1, 1, Accent);
            text.richText = false;
            return SavePrefab(text, Prefabs + "/UI/Toast.prefab");
        }

        private static MapCardView CreateMapCard()
        {
            var card = Box(null, "MapCard", 0, 0, 1, 1);
            Text(card, "Map title", "Step Canvas", 53, .13f, .57f, .87f, .94f, Accent);
            Text(card, "Map description", "Turn your walks into Coins for a shared pixel wall.",
                31, .17f, .28f, .83f, .61f, White);
            var action = Button(card, "Map action", "Step Canvas", .24f, .06f, .76f, .29f);
            var view = card.gameObject.AddComponent<MapCardView>();
            Bind(view, "action", action);
            return SavePrefab(view, Prefabs + "/UI/MapCard.prefab");
        }

        private static void BuildBoot(GameServices prefab)
        {
            BuildWelcome(prefab);
        }

        private static void BuildLobby(Sprite ringSprite, TMP_Text boardRow, TMP_Text memberRow, TMP_Text toast, MapCardView card)
        {
            var root = SceneRoot();
            root.gameObject.AddComponent<LobbyGuard>();
            var canvas = root.GetComponentInParent<Canvas>();
            var camera = Camera.main;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            var body = Box(root, "Home content", 0, 0, 1, 1);
            var loader = Text(root, "Loading progress", "Loading your progress...", 40, .10f, .42f, .90f, .56f, White);
            loader.gameObject.SetActive(false);
            var top = Box(body, "Top bar", .04f, .92f, .96f, .988f);
            var flame = Image(top, "Streak flame", .008f, .37f, .059f, .87f, Color.white);
            flame.sprite = Art("Streak flame");
            flame.preserveAspect = true;
            var stats = Text(top, "Stats", "Handle   /   LV 1   /   0 XP\n0 Coins      ·      0 day streak",
                29, .065f, .14f, .73f, 1, White, TextAlignmentOptions.Left);
            var xp = Image(top, "XP track", .066f, .04f, .69f, .11f, PanelColor);
            var fill = Image(xp.rectTransform, "XP fill", 0, 0, 0, 1, Accent);
            var world = BuildWorld(body, camera);
            var ring = BuildRing(body, ringSprite);
            var ringRect = (RectTransform)ring.transform;
            ringRect.anchorMin = new Vector2(.29f, .162f);
            ringRect.anchorMax = new Vector2(.71f, .355f);
            var sourceBadge = Text(body, "Step source", "SIMULATED", 23, .70f, .215f, .95f, .246f, Hex(0xFFC46B));
            var toggles = Box(body, "Mode controls", 0, 0, 1, 1);
            var mode = Text(toggles, "Selected mode", "Solo", 35, .37f, .46f, .63f, .52f, White);
            var solo = Button(toggles, "Solo", "Solo", .08f, .46f, .35f, .52f);
            var squad = Button(toggles, "Squad", "Squad", .65f, .46f, .92f, .52f);
            var maps = BuildCarousel(body, card);
            var collectionButton = Button(body, "Collection", "Collection", .30f, .075f, .70f, .124f);
            collectionButton.gameObject.SetActive(parkedEnabled);
            var connection = Connection(top);
            var chip = (RectTransform)connection.transform;
            chip.anchorMin = new Vector2(.72f, .15f);
            chip.anchorMax = new Vector2(1, .95f);
            var debug = BuildDebug(body);
            var missions = BuildMissions(body);
            var leaderboard = BuildLeaderboard(body, boardRow);
            var wardrobe = BuildWardrobe(body);
            var mini = AuthorMiniGremlin();
            var leaguePanel = BuildLeaguePanel(body, AuthorLeagueRow(mini), out var leaderboardButton);
            var navigation = BuildHomeNavigation(body, missions, leaderboard, wardrobe, leaguePanel, out var missionsButton);
            var squadView = BuildSquad(body, memberRow);
            toggles.gameObject.SetActive(parkedEnabled);
            maps.gameObject.SetActive(parkedEnabled);
            var collection = BuildCollection(body);
            var toastArea = Box(body, "Toast area", 0, 0, 1, 1);
            var normal = Box(toastArea, "Normal toast host", .07f, .04f, .93f, .12f);
            var aboveDebug = Box(toastArea, "Debug toast host", .07f, .49f, .93f, .53f);
            var toasts = toastArea.gameObject.AddComponent<ToastView>();
            Bind(toasts, "prefab", toast, "normalHost", normal, "debugHost", aboveDebug);

            var reveal = BuildChestReveal(body);
            int chestCount = AssetDatabase.LoadAssetAtPath<GameConfig>(Project + "/ScriptableObjects/GameConfig.asset").Rules.pivot.chests.Length;
            var leagueHome = BuildLeagueHome(body, leaguePanel, navigation, mini, chestCount);
            var stepSettings = BuildStepSettings(body, sourceBadge);
            StyleWoodlandHome(body);
            var view = root.gameObject.AddComponent<LobbyView>();
            Bind(view, "content", body.gameObject, "loading", loader, "stats", stats,
                "xpFill", fill.rectTransform, "stepRing", ring, "world", world, "wardrobe", wardrobe, "chestReveal", reveal, "leagueHome", leagueHome, "stepSettings", stepSettings, "debug", debug, "toasts", toasts, "connection", connection,
                "soloButton", solo, "squadButton", squad, "leaderboardButton", leaderboardButton,
                "missionsButton", missionsButton, "mode", mode, "squadView", squadView, "leaderboard", leaderboard,
                "missions", missions, "maps", maps, "collectionButton", collectionButton, "collection", collection);
            StyleHomeProfile(body, view);
            PolishHomeControls(body);
        }

        private static RectTransform SceneRoot()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Navy;

            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1080, 1920);
            scale.matchWidthOrHeight = .5f;
            var root = Box(canvas.transform, "Safe area", 0, 0, 1, 1);
            Bind(root.gameObject.AddComponent<SafeAreaFitter>(), "root", root);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            return root;
        }

        private static StepRingView BuildRing(RectTransform root, Sprite sprite)
        {
            var region = Image(root, "Step goal", .27f, .56f, .73f, .78f, Color.clear);
            region.raycastTarget = true;
            var goal = region.rectTransform;
            var track = Image(goal, "Ring track", .10f, .05f, .90f, .95f, PanelColor);
            track.sprite = sprite;
            var aspect = track.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            var ring = Image(track.rectTransform, "Step progress", 0, 0, 1, 1, Accent);
            ring.sprite = sprite;
            ring.type = UnityEngine.UI.Image.Type.Filled;
            ring.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            ring.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            ring.fillAmount = 0;
            var hold = goal.gameObject.AddComponent<LongPress>();
            var value = Text(goal, "Step total", "0\nof 10,000", 39, 0, .23f, 1, .84f, White);
            Text(goal, "Debug hint", "Hold for debug", 24, 0, .11f, 1, .37f, Accent);
            var view = goal.gameObject.AddComponent<StepRingView>();
            Bind(view, "hold", hold, "ring", ring, "total", value);
            return view;
        }

        private static MapCarouselView BuildCarousel(RectTransform root, MapCardView prefab)
        {
            var frame = Image(root, "Map carousel", .08f, .21f, .92f, .44f, PanelColor).rectTransform;
            string[] titles = { "Step Canvas", "Doomscroll Dragon", "Echoes", "Page Turner" };
            string[] descriptions =
            {
                "Turn your walks into Coins for a shared pixel wall.",
                "Fight a shared boss with your daily steps.",
                "Race the ghost of yesterday’s you.",
                "A story that only moves when you do."
            };
            var cards = new MapCardView[titles.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                var card = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, frame);
                card.name = titles[i];
                card.transform.Find("Map title").GetComponent<TMP_Text>().text = titles[i];
                card.transform.Find("Map description").GetComponent<TMP_Text>().text = descriptions[i];
                var action = card.transform.Find("Map action").GetComponent<Button>();
                action.interactable = i == 0;
                action.transform.Find("Label").GetComponent<TMP_Text>().text = i == 0 ? "Step Canvas" : "Locked · Coming soon";
                foreach (var component in card.GetComponentsInChildren<Component>(true))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                card.SetActive(i == 0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(card);
                cards[i] = card.GetComponent<MapCardView>();
            }
            var previous = Button(frame, "Previous map", "<", .02f, .44f, .13f, .68f);
            var next = Button(frame, "Next map", ">", .87f, .44f, .98f, .68f);
            var view = frame.gameObject.AddComponent<MapCarouselView>();
            Bind(view, "previous", previous, "next", next, "cards", cards);
            return view;
        }

        private static DebugPanelView BuildDebug(RectTransform root)
        {
            var panel = Image(root, "Simulated debug panel", .055f, .03f, .945f, .49f, PanelColor).rectTransform;
            var title = Text(panel, "Debug title", "STEP DEBUG", 42, .06f, .87f, .94f, .99f, Accent);
            var simControls = Box(panel, "Simulated controls", 0, 0, 1, 1);
            var diagnostics = Image(panel, "Android sensor diagnostics", 0, 1.01f, 1, 1.34f, PanelColor);
            var sensorReadout = Text(diagnostics.rectTransform, "Sensor readout", "", 25, .045f, .018f, .955f, .98f, White, TextAlignmentOptions.MidlineLeft);
            diagnostics.gameObject.SetActive(false);
            string[] increments = { "+10", "+100", "+1000" };
            var buttons = new Button[increments.Length];
            var labels = new TMP_Text[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                float left = .06f + i * .30f;
                buttons[i] = Button(simControls, increments[i], increments[i], left, .70f, left + .27f, .85f);
                labels[i] = buttons[i].GetComponentInChildren<TMP_Text>();
            }
            var auto = Button(simControls, "Auto walk", "Auto-walk off", .07f, .58f, .60f, .695f);
            var speed = Field(simControls, "Steps per second", .64f, .58f, .93f, .695f, 2);
            speed.contentType = TMP_InputField.ContentType.IntegerNumber;
            var reset = Button(simControls, "Reset day", "Reset day", .07f, .468f, .48f, .57f);
            var advance = Button(simControls, "Advance day", "Advance day", .52f, .468f, .93f, .57f);
            var resetWardrobe = Button(simControls, "Reset wardrobe", "Reset\nwardrobe", .05f, .335f, .33f, .46f);
            var grantWardrobe = Button(simControls, "Grant all items", "Grant all\nitems", .36f, .335f, .64f, .46f);
            var claimChests = Button(simControls, "Claim all ready chests", "Claim all\nready chests", .67f, .335f, .95f, .46f);
            var stageButtons = new Button[5];
            for (int i = 0; i < stageButtons.Length; i++)
            {
                float left = .04f + i * .185f;
                stageButtons[i] = Button(simControls, "Set stage " + i, "Set stage\n" + i, left, .21f, left + .17f, .325f);
                stageButtons[i].GetComponentInChildren<TMP_Text>().fontSize = 24;
            }
            var week = Button(simControls, "Advance week", "Advance\nweek", .05f, .09f, .33f, .205f);
            var resume = Button(simControls, "Simulate app resume", "Simulate resume\n(+500 steps)", .36f, .09f, .64f, .205f);
            var increment = Button(simControls, "Add 1,000 steps", "Add 1,000\nsteps", .67f, .09f, .95f, .205f);
            foreach (var button in new[] { week, resume, increment }) button.GetComponentInChildren<TMP_Text>().fontSize = 24;
            var close = Button(panel, "Close debug", "Close", .33f, .005f, .67f, .085f);
            var view = panel.gameObject.AddComponent<DebugPanelView>();
            Bind(view, "increments", buttons, "incrementLabels", labels, "auto", auto,
                "autoLabel", auto.GetComponentInChildren<TMP_Text>(), "speed", speed,
                "reset", reset, "advance", advance, "close", close, "stageButtons", stageButtons,
                "resetWardrobe", resetWardrobe, "grantWardrobe", grantWardrobe, "claimChests", claimChests,
                "advanceWeek", week, "simulateResume", resume, "leagueIncrement", increment,
                "debugTitle", title, "simulatedControls", simControls.gameObject, "sensorReadout", sensorReadout, "diagnostics", diagnostics.gameObject);
            panel.gameObject.SetActive(false);
            return view;
        }

        private static MissionsView BuildMissions(RectTransform root)
        {
            var panel = Image(root, "Missions panel", .08f, .20f, .92f, .56f, PanelColor).rectTransform;
            panel.GetComponent<Image>().raycastTarget = true;
            Text(panel, "Mission title", "Today's missions", 49, .08f, .79f, .92f, .98f, Accent);
            var rows = new TMP_Text[3];
            var labels = new TMP_Text[3];
            var claims = new Button[3];
            for (int i = 0; i < rows.Length; i++)
            {
                float y = .65f - i * .16f;
                rows[i] = Text(panel, $"Mission {i + 1}", "", 31, .06f, y, .62f, y + .14f, White);
                claims[i] = Button(panel, $"Claim mission {i + 1}", "Claim", .64f, y + .01f, .94f, y + .13f);
                labels[i] = claims[i].GetComponentInChildren<TMP_Text>();
            }
            var note = Text(panel, "Mission note", "", 23, .05f, .18f, .95f, .28f, Accent);
            var close = Button(panel, "Close missions", "Close", .28f, .04f, .72f, .16f);
            var view = panel.gameObject.AddComponent<MissionsView>();
            Bind(view, "rows", rows, "note", note, "close", close, "claims", claims, "labels", labels);
            panel.gameObject.SetActive(false);
            return view;
        }

        private static LeaderboardView BuildLeaderboard(RectTransform root, TMP_Text rowPrefab)
        {
            var panel = Popup(root, "Leaderboard panel", "Leaderboard", out var close);
            var today = Button(panel, "Today tab", "Today", .07f, .78f, .47f, .86f);
            var squads = Button(panel, "Squads tab", "Squads", .53f, .78f, .93f, .86f);
            squads.gameObject.SetActive(parkedEnabled);
            var rows = List(panel, "Leaderboard rows", .07f, .14f, .93f, .77f);
            var pinned = Text(rows, "Pinned own row", "You · …", 29, 0, 0, 1, 1, White, TextAlignmentOptions.TopLeft);
            pinned.richText = false;
            pinned.gameObject.AddComponent<LayoutElement>().preferredHeight = 37;
            var view = panel.gameObject.AddComponent<LeaderboardView>();
            Bind(view, "today", today, "squads", squads, "close", close, "rowPrefab", rowPrefab,
                "ownRow", pinned, "rowsRoot", rows);
            panel.gameObject.SetActive(false);
            return view;
        }

        private static SquadView BuildSquad(RectTransform root, TMP_Text memberPrefab)
        {
            var panel = Popup(root, "Squad panel", "Your squad", out var close);
            var summary = Text(panel, "Squad summary", "Create a squad or join with a four-letter code.",
                34, .08f, .61f, .92f, .79f, White);
            summary.richText = false;
            var joining = Box(panel, "Create and join controls", 0, 0, 1, 1);
            var create = Button(joining, "Create squad", "Create squad", .18f, .26f, .82f, .35f);
            var code = Field(joining, "Squad code", .10f, .15f, .51f, .24f, 4);
            var join = Button(joining, "Join squad", "Join code", .55f, .15f, .90f, .24f);
            var joined = Box(panel, "Member controls", 0, 0, 1, 1);
            var members = List(joined, "Squad members", .08f, .37f, .92f, .59f);
            var track = Image(joined, "Squad goal track", .12f, .32f, .88f, .345f, Navy);
            var fill = Image(track.rectTransform, "Squad goal fill", 0, 0, 0, 1, Accent);
            var leave = Button(joined, "Leave squad", "Leave squad", .20f, .19f, .80f, .29f);
            joined.gameObject.SetActive(false);
            var view = panel.gameObject.AddComponent<SquadView>();
            Bind(view, "create", create, "join", join, "leave", leave, "close", close, "code", code,
                "summary", summary, "memberPrefab", memberPrefab, "goalFill", fill.rectTransform,
                "memberRoot", members, "joinControls", joining.gameObject, "memberControls", joined.gameObject);
            panel.gameObject.SetActive(false);
            return view;
        }

        private static RectTransform Popup(RectTransform root, string name, string title, out Button close)
        {
            var panel = Image(root, name, .05f, .13f, .95f, .88f, PanelColor);
            panel.raycastTarget = true;
            Text(panel.rectTransform, "Heading", title, 54, .09f, .87f, .91f, .98f, Accent);
            close = Button(panel.rectTransform, "Close panel", "Close", .28f, .03f, .72f, .11f);
            return panel.rectTransform;
        }

        private static ConnectionChipView Connection(RectTransform root)
        {
            var box = Box(root, "Connection indicators", .10f, .01f, .90f, .045f);
            var badge = Text(box, "Backend badge", "LIVE", 25, 0, 0, 1, 1, Accent);
            var reconnecting = Text(box, "Reconnecting chip", "Reconnecting...", 25, 0, 0, 1, 1, Accent);
            reconnecting.gameObject.SetActive(false);
            var view = box.gameObject.AddComponent<ConnectionChipView>();
            Bind(view, "badge", badge, "reconnecting", reconnecting.gameObject);
            return view;
        }

        private static RectTransform List(RectTransform root, string name, float x0, float y0, float x1, float y1)
        {
            var container = Box(root, name, x0, y0, x1, y1);
            var layout = container.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            return container;
        }

        private static RectTransform Box(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image Image(Transform parent, string name, float x0, float y0, float x1, float y1, Color color)
        {
            var image = Box(parent, name, x0, y0, x1, y1).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Text(Transform parent, string name, string value, int size,
            float x0, float y0, float x1, float y1, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var rect = Box(parent, name, x0, y0, x1, y1);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        private static Button Button(Transform parent, string name, string label, float x0, float y0, float x1, float y1)
        {
            var image = Image(parent, name, x0, y0, x1, y1, Accent);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text(image.rectTransform, "Label", label, 33, .02f, 0, .98f, 1, Navy);
            return button;
        }

        private static TMP_InputField Field(Transform parent, string name, float x0, float y0,
            float x1, float y1, int length)
        {
            var image = Image(parent, name, x0, y0, x1, y1, PanelColor);
            image.raycastTarget = true;
            var viewport = Box(image.rectTransform, "Viewport", .04f, .05f, .96f, .95f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var label = Text(viewport, "Text", "", 38, 0, 0, 1, 1, White);
            var field = image.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = image;
            field.textViewport = viewport;
            field.textComponent = label;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.characterLimit = length;
            return field;
        }

        private static Sprite CreateRingAsset()
        {
            const string path = Project + "/Art/StepRing.png";
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f));
                byte alpha = (byte)(255 * Mathf.Clamp01(Mathf.Min(distance - 54, 63 - distance)));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static T LoadPrefab<T>(string name) where T : Component =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/UI/" + name + ".prefab").GetComponent<T>();

        private static T SavePrefab<T>(T component, string path) where T : Component
        {
            var instance = component.gameObject;
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            UnityEngine.Object.DestroyImmediate(instance);
            return prefab.GetComponent<T>();
        }

        private static void Bind(Component target, params object[] fields)
        {
            var serialized = new SerializedObject(target);
            for (int i = 0; i < fields.Length; i += 2)
            {
                var property = serialized.FindProperty((string)fields[i]);
                if (property == null)
                    throw new InvalidOperationException($"Missing field {fields[i]} on {target.GetType().Name}");
                if (fields[i + 1] is UnityEngine.Object[] items)
                {
                    property.arraySize = items.Length;
                    for (int j = 0; j < items.Length; j++)
                        property.GetArrayElementAtIndex(j).objectReferenceValue = items[j];
                }
                else
                    property.objectReferenceValue = (UnityEngine.Object)fields[i + 1];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void WriteHierarchy()
        {
            var result = new StringBuilder();
            foreach (var setting in EditorBuildSettings.scenes)
            {
                var scene = EditorSceneManager.OpenScene(setting.path);
                result.AppendLine(scene.name);
                foreach (var root in scene.GetRootGameObjects())
                    AppendTree(result, root.transform, 1);
                result.AppendLine();
            }
            result.AppendLine("Build Settings");
            foreach (var (setting, index) in EditorBuildSettings.scenes.Select((scene, i) => (scene, i)))
                result.AppendLine($"{index}: {setting.path} ({(setting.enabled ? "enabled" : "disabled")})");
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/StageUI1-Hierarchy.txt", result.ToString());
            Debug.Log(result.ToString());
        }

        private static void AppendTree(StringBuilder buffer, Transform item, int depth)
        {
            buffer.Append(' ', depth * 2).Append(item.name);
            if (!item.gameObject.activeSelf)
                buffer.Append(" [inactive]");
            buffer.AppendLine();
            foreach (Transform child in item)
                AppendTree(buffer, child, depth + 1);
        }
    }
}
