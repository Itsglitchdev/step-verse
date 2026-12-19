using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class StageOneScreen : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private bool lobby;

        private static readonly Color Background = new(0.065f, 0.085f, 0.14f);
        private static readonly Color Panel = new(0.135f, 0.17f, 0.245f);
        private static readonly Color Accent = new(0.67f, 0.98f, 0.55f);
        private static readonly Color White = new(0.94f, 0.97f, 1f);
        private const string HandleKey = "StepVerse.Handle";
        private static TMP_FontAsset font;
        private static Sprite circle;
        private RectTransform root;
        private GameSession session;
        private SimulatedStepProvider simulator;
        private StepService steps;
        private TMP_Text stats, stepText, toast, mapTitle, mapDescription, mode;
        private Image ring, xpFill;
        private Button mapAction;
        private GameObject debug;
        private readonly Queue<string> toasts = new();
        private float toastUntil;
        private int mapIndex;
        private bool squad;
        private float autoSpeed;
        private readonly string[] maps = { "Step Canvas", "Doomscroll Dragon", "Echoes", "Page Turner" };
        private readonly string[] descriptions =
        {
            "Turn your walks into ink for a shared pixel wall.",
            "Fight a shared boss with your daily steps.",
            "Race the ghost of yesterday’s you.",
            "A story that only moves when you do."
        };

        private RuleSet Rules => config.Rules;

        private void Awake()
        {
            if (font == null)
                font = TMP_Settings.defaultFontAsset;

            var canvas = new GameObject("STEPVERSE", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)canvas.transform;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform);
            Box(root, "Background", 0, 0, 1, 1).gameObject.AddComponent<Image>().color = Background;

            if (lobby)
                BuildLobby();
            else
                BuildBoot();
        }

        private void BuildBoot()
        {
            Label(root, "Title", "STEPVERSE", 86, 0.08f, 0.74f, 0.92f, 0.86f, Accent);
            Label(root, "Pitch", "Every step becomes ink.", 43, 0.08f, 0.67f, 0.92f, 0.74f, White);
            Label(root, "Handle label", "Choose your handle", 40, 0.10f, 0.53f, 0.90f, 0.59f, White);
            var field = Field(root, "Handle", 0.12f, 0.45f, 0.88f, 0.53f);
            field.characterLimit = 12;
            const string prefix = "-profile=";
            string profile = Environment.GetCommandLineArgs().FirstOrDefault(arg =>
                arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            field.text = profile != null ? profile.Substring(prefix.Length) : PlayerPrefs.GetString(HandleKey);
            var feedback = Label(root, "Feedback", "", 30, 0.10f, 0.28f, 0.90f, 0.35f, White);
            MakeButton(root, "Enter Lobby", "Enter lobby", 0.20f, 0.36f, 0.80f, 0.43f, () =>
            {
                string handle = field.text.Trim();
                if (handle.Length < 3 || !handle.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'))
                {
                    feedback.text = "Use 3–12 letters, digits, dashes or underscores.";
                    return;
                }

                PlayerPrefs.SetString(HandleKey, handle);
                PlayerPrefs.Save();
                SceneManager.LoadScene("Lobby");
            });
        }

        private void BuildLobby()
        {
            string handle = PlayerPrefs.GetString(HandleKey);
            if (handle.Length < 3)
            {
                SceneManager.LoadScene("Boot");
                return;
            }

            var save = new PlayerPrefsSaveStore(handle);
            var saved = save.Load();
            var clock = new Clock(saved.debugDayOffset);
            session = new GameSession(Rules, save, clock, saved);
            simulator = new SimulatedStepProvider(clock);
            steps = new StepService(session, new StepValidator(Rules), simulator);
            autoSpeed = Rules.stepsPerSecond;

            Label(root, "Title", "STEPVERSE", 62, 0.06f, 0.90f, 0.94f, 0.98f, Accent);
            stats = Label(root, "Stats", "", 36, 0.06f, 0.80f, 0.94f, 0.90f, White);
            Image xpTrack = Box(root, "XP track", 0.16f, 0.79f, 0.84f, 0.80f).gameObject.AddComponent<Image>();
            xpTrack.color = Panel;
            xpFill = Box(xpTrack.rectTransform, "XP fill", 0, 0, 1, 1).gameObject.AddComponent<Image>();
            xpFill.color = Accent;
            var goal = Box(root, "Step goal", 0.27f, 0.56f, 0.73f, 0.78f);
            var ringBox = Box(goal, "Ring", 0.10f, 0.05f, 0.90f, 0.95f);
            var aspect = ringBox.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            var track = ringBox.gameObject.AddComponent<Image>();
            track.sprite = RingSprite();
            track.color = Panel;
            ring = Box(ringBox, "Step progress", 0, 0, 1, 1).gameObject.AddComponent<Image>();
            ring.sprite = circle;
            ring.color = Accent;
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.raycastTarget = false;
            var surface = goal.gameObject.AddComponent<Image>();
            surface.color = Color.clear;
            track.raycastTarget = false;
            goal.gameObject.AddComponent<LongPress>().Held += ToggleDebug;
            stepText = Label(goal, "Step total", "", 39, 0, 0.23f, 1, 0.84f, White);
            Label(goal, "Debug hint", "Hold for debug", 24, 0, 0.11f, 1, 0.37f, Accent);
            Label(root, "Step source", "SIMULATED", 28, 0.20f, 0.53f, 0.80f, 0.57f, Accent);

            mode = Label(root, "Mode", "Solo", 35, 0.37f, 0.46f, 0.63f, 0.52f, White);
            MakeButton(root, "Solo", "Solo", 0.08f, 0.46f, 0.35f, 0.52f, () =>
            {
                squad = false;
                mode.text = "Solo";
            });
            MakeButton(root, "Squad", "Squad", 0.65f, 0.46f, 0.92f, 0.52f, () =>
            {
                squad = true;
                mode.text = "Squad";
            });

            var card = Box(root, "Map carousel", 0.08f, 0.21f, 0.92f, 0.44f);
            card.gameObject.AddComponent<Image>().color = Panel;
            mapTitle = Label(card, "Map title", "", 53, 0.13f, 0.57f, 0.87f, 0.94f, Accent);
            mapDescription = Label(card, "Map description", "", 31, 0.17f, 0.28f, 0.83f, 0.61f, White);
            MakeButton(card, "Previous map", "<", 0.02f, 0.44f, 0.13f, 0.68f, () => ChangeMap(-1));
            MakeButton(card, "Next map", ">", 0.87f, 0.44f, 0.98f, 0.68f, () => ChangeMap(1));
            mapAction = MakeButton(card, "Map action", "", 0.24f, 0.06f, 0.76f, 0.29f,
                () => ShowToast("Step Canvas opens in a later stage."));
            ChangeMap(0);

            MakeButton(root, "Missions", "Daily missions", 0.22f, 0.13f, 0.78f, 0.19f,
                () => ShowMissions(clock.DayKey));
            toast = Label(root, "Toast", "", 30, 0.07f, 0.04f, 0.93f, 0.12f, Accent);
            BuildDebug();
            session.Events.StepsChanged += (_, _) => RefreshStats(handle);
            session.Events.MilestoneReached += rule => ShowToast($"{Number(rule.steps)} reached, +{rule.ink} ink");
            RefreshStats(handle);
        }

        private void ChangeMap(int delta)
        {
            mapIndex = (mapIndex + delta + maps.Length) % maps.Length;
            mapTitle.text = maps[mapIndex];
            mapDescription.text = descriptions[mapIndex];
            mapAction.interactable = mapIndex == 0;
            mapAction.GetComponentInChildren<TMP_Text>().text = mapIndex == 0 ? "Step Canvas" : "Locked · Coming soon";
        }

        private void RefreshStats(string handle)
        {
            var s = session.State;
            stats.text = $"{handle}   /   LV {session.Level}   /   {Number(s.lifetimeXp)} XP\n" +
                         $"{session.Ink} ink      ·      {s.streak.count} day streak";
            var level = session.Rewards.Levels.ForXp(s.lifetimeXp);
            var next = session.Rewards.Levels.Next(s.lifetimeXp);
            float xp = next == null ? 1f : (float)(s.lifetimeXp - level.xp) / (next.xp - level.xp);
            xpFill.rectTransform.anchorMax = new Vector2(xp, 1);
            ring.fillAmount = Mathf.Clamp01((float)s.todaySteps / Rules.dailyGoal);
            stepText.text = s.todaySteps > Rules.rewardCap
                ? $"{Number(s.todaySteps)}\nRest day unlocked"
                : $"{Number(s.todaySteps)}\n/ {Number(Rules.dailyGoal)}";
        }

        private void BuildDebug()
        {
            var panel = Box(root, "Simulated debug panel", 0.055f, 0.03f, 0.945f, 0.49f);
            debug = panel.gameObject;
            panel.gameObject.AddComponent<Image>().color = Panel;
            Label(panel, "Debug title", "SIMULATED STEPS", 42, 0.06f, 0.87f, 0.94f, 0.99f, Accent);

            int[] increments = Rules.simulatedIncrements;
            for (int i = 0; i < increments.Length; i++)
            {
                int amount = increments[i];
                float left = 0.06f + i * 0.30f;
                MakeButton(panel, $"+{amount}", $"+{Number(amount)}", left, 0.70f, left + 0.27f, 0.85f,
                    () => simulator.Add(amount));
            }

            Button auto = null;
            auto = MakeButton(panel, "Auto walk", "Auto-walk off", 0.07f, 0.52f, 0.60f, 0.66f, () =>
            {
                simulator.AutoWalk = !simulator.AutoWalk;
                auto.GetComponentInChildren<TMP_Text>().text = simulator.AutoWalk ? "Auto-walk on" : "Auto-walk off";
            });
            var speed = Field(panel, "Steps per second", 0.64f, 0.52f, 0.93f, 0.66f);
            speed.contentType = TMP_InputField.ContentType.IntegerNumber;
            speed.characterLimit = 2;
            speed.text = Rules.stepsPerSecond.ToString(CultureInfo.InvariantCulture);
            speed.onEndEdit.AddListener(value =>
            {
                if (int.TryParse(value, out int parsed))
                    autoSpeed = Mathf.Clamp(parsed, 1, 99);
                speed.text = autoSpeed.ToString(CultureInfo.InvariantCulture);
            });
            Label(panel, "Speed label", "steps/sec", 25, 0.64f, 0.43f, 0.93f, 0.52f, White);
            MakeButton(panel, "Reset day", "Reset day", 0.07f, 0.28f, 0.48f, 0.42f, () =>
            {
                ClearToasts();
                simulator.ResetDay();
            });
            MakeButton(panel, "Advance day", "Advance day", 0.52f, 0.28f, 0.93f, 0.42f, () =>
            {
                ClearToasts();
                simulator.AdvanceDay();
            });
            MakeButton(panel, "Close debug", "Close", 0.27f, 0.06f, 0.73f, 0.20f, ToggleDebug);
            debug.SetActive(false);
            toast.transform.SetAsLastSibling();
        }

        private void ToggleDebug()
        {
            if (steps.Source != StepSource.Simulated)
                return;
            bool show = !debug.activeSelf;
            debug.SetActive(show);
            toast.rectTransform.anchorMin = new Vector2(0.07f, show ? 0.49f : 0.04f);
            toast.rectTransform.anchorMax = new Vector2(0.93f, show ? 0.53f : 0.12f);
        }

        private void ShowMissions(string dayKey)
        {
            var panel = Box(root, "Mission preview", 0.08f, 0.20f, 0.92f, 0.55f);
            panel.gameObject.AddComponent<Image>().color = Panel;
            Label(panel, "Mission title", "Today's missions", 49, 0.08f, 0.79f, 0.92f, 0.98f, Accent);
            var daily = Rules.missions.ToArray();
            var random = new System.Random(int.Parse(dayKey.Replace("-", ""), CultureInfo.InvariantCulture));
            for (int i = daily.Length - 1; i > 0; i--)
            {
                int index = random.Next(i + 1);
                (daily[i], daily[index]) = (daily[index], daily[i]);
            }

            string summary = string.Join("\n\n", daily.Take(Rules.missionCount).Select(m =>
                $"{m.name}   +{m.ink} ink\n{m.description} · {Number(m.target)}"));
            Label(panel, "Mission list", summary, 31, 0.07f, 0.26f, 0.93f, 0.79f, White);
            Label(panel, "Mission note", squad ? "Squad preview" : "Solo preview", 23, 0.09f, 0.17f, 0.91f, 0.26f, Accent);
            MakeButton(panel, "Close missions", "Close", 0.28f, 0.04f, 0.72f, 0.16f, () => Destroy(panel.gameObject));
        }

        private void Update()
        {
            if (session == null)
                return;

            session.RefreshDay();
            simulator.Tick(Time.unscaledDeltaTime, autoSpeed);
            if (Time.unscaledTime >= toastUntil)
            {
                toast.text = toasts.Count > 0 ? toasts.Dequeue() : "";
                if (toast.text.Length != 0)
                    toastUntil = Time.unscaledTime + 2.4f;
            }
        }

        private void OnDestroy() => steps?.Dispose();

        private void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(toast.text))
            {
                toast.text = message;
                toastUntil = Time.unscaledTime + 2.4f;
            }
            else
                toasts.Enqueue(message);
        }

        private void ClearToasts()
        {
            toasts.Clear();
            toast.text = "";
            toastUntil = 0;
        }

        private static RectTransform Box(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static TMP_Text Label(Transform parent, string name, string value, int size,
            float x0, float y0, float x1, float y1, Color color)
        {
            var rect = Box(parent, name, x0, y0, x1, y1);
            rect.gameObject.SetActive(false);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            rect.gameObject.SetActive(true);
            return label;
        }

        private static Button MakeButton(Transform parent, string name, string label, float x0, float y0,
            float x1, float y1, UnityEngine.Events.UnityAction action)
        {
            var rect = Box(parent, name, x0, y0, x1, y1);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Accent;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Label(rect, "Label", label, 33, 0.02f, 0, 0.98f, 1, Background);
            return button;
        }

        private static TMP_InputField Field(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var rect = Box(parent, name, x0, y0, x1, y1);
            rect.gameObject.SetActive(false);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Panel;
            var viewport = Box(rect, "Viewport", 0.04f, 0.05f, 0.96f, 0.95f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var label = Label(viewport, "Text", "", 38, 0, 0, 1, 1, White);
            var field = rect.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = image;
            field.textViewport = viewport;
            field.textComponent = label;
            field.lineType = TMP_InputField.LineType.SingleLine;
            rect.gameObject.SetActive(true);
            return field;
        }

        private static Sprite RingSprite()
        {
            if (circle != null)
                return circle;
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
            circle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
            return circle;
        }

        private static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
