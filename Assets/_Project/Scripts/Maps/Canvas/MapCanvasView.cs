using System;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class MapCanvasView : MonoBehaviour
    {
        [SerializeField] private WallViewport viewport;
        [SerializeField] private PaletteSet paletteSet;
        [SerializeField] private StampDesign[] stamps;
        [SerializeField] private Button back, missionButton, place, nextPalette, nextBrush, socialButton;
        [SerializeField] private Button[] swatches, stampButtons;
        [SerializeField] private Image[] swatchColors;
        [SerializeField] private TMP_Text paletteLabel, brushLabel, placeLabel, lastBy, ink, streak, goal;
        [SerializeField] private StepRingView stepRing;
        [SerializeField] private DebugPanelView debug;
        [SerializeField] private ConnectionChipView connection;
        [SerializeField] private ToastView toasts;
        [SerializeField] private MissionsView missions;
        [SerializeField] private SquadView squad;
        [SerializeField] private LeaderboardView leaderboard;
        [SerializeField] private GameObject stampControls;
        private readonly System.Random random = new();
        private GameServices services;
        private CanvasPaintService paint;
        private RuleSet rules;
        private PixelRules pixelRules;
        private string day;
        private int palette, shade, brush, stamp = -1, selected = -1;
        private float displayInk, nextPaint;
        private bool busy;
        private long selectionVersion;
        private bool triedFixture;
        private bool loadingWall;

        private void Start()
        {
            services = GameServices.Current;
            if (services == null || services.Session == null)
            {
                SceneManager.LoadScene("Boot");
                return;
            }

            rules = services.Rules;
            pixelRules = new PixelRules(rules);
            paint = new CanvasPaintService(services.Backend, services.Social, services.Session, rules);
            viewport.Initialize(rules.canvasSize);
            paint.PixelChanged += Draw;
            paint.WallReset += viewport.Clear;
            viewport.Selected += Select;
            displayInk = services.Session.Ink;
            debug.Bind(services, toasts);
            stepRing.Bind(debug);
            squad.Bind(services);
            leaderboard.Bind(services);
            back.onClick.AddListener(() => SceneManager.LoadScene("Lobby"));
            missionButton.onClick.AddListener(() => missions.Open(services, toasts));
            socialButton.onClick.AddListener(OpenSocial);
            place.onClick.AddListener(() => PlaceSelection());
            nextPalette.onClick.AddListener(NextPalette);
            nextBrush.onClick.AddListener(NextBrush);
            for (int i = 0; i < swatches.Length; i++)
            {
                int index = i;
                swatches[i].onClick.AddListener(() => { shade = index; SetSwatches(); });
            }
            for (int i = 0; i < stampButtons.Length; i++)
            {
                int index = i;
                stampButtons[i].onClick.AddListener(() => { stamp = stamp == index ? -1 : index; Refresh(); });
            }

            services.Session.Events.StepsChanged += OnSteps;
            services.Session.Events.MilestoneReached += Milestone;
            services.Session.Events.LevelUp += LevelUp;
            services.Session.Events.StreakUnlocked += StreakUnlocked;
            services.Social.Toast += toasts.Show;
            services.Social.Changed += RefreshSocial;
            RefreshSocial();
            Refresh();
            if (CanvasLaunch.AutoPaint)
            {
                nextPaint = Time.unscaledTime + 3;
                Debug.Log("[Step Canvas] dev autopaint enabled");
            }
            Debug.Log($"[Step Canvas] ready uid={services.Backend.Uid} backend={(services.Backend.IsMock ? "MOCK" : "Firebase")}");
            LoadDay();
        }

        private async void LoadDay()
        {
            if (loadingWall)
                return;
            loadingWall = true;
            try
            {
                day = services.Session.State.dayKey;
                selected = -1;
                selectionVersion++;
                lastBy.text = "";
                stamp = -1;
                await paint.Load(day);
            }
            catch (Exception error)
            {
                if (this != null)
                {
                    Debug.LogWarning($"[Step Canvas] wall load failed: {error}");
                    toasts.Show("Wall could not sync. Waiting for connection.");
                }
            }
            finally
            {
                loadingWall = false;
                if (this != null && day != services.Session.State.dayKey)
                    LoadDay();
            }
        }

        private void Update()
        {
            if (paint == null)
                return;
            viewport.AcceptInput = !(missions.gameObject.activeSelf || debug.gameObject.activeSelf ||
                leaderboard.gameObject.activeSelf || squad.gameObject.activeSelf);
            displayInk = Mathf.MoveTowards(displayInk, services.Session.Ink, Time.unscaledDeltaTime * 55);
            ink.text = $"{Mathf.RoundToInt(displayInk)} Coins";

            if (CanvasLaunch.AutoPaint && paint.Loaded && !busy && Time.unscaledTime >= nextPaint)
            {
                nextPaint = Time.unscaledTime + 3;
                if (!triedFixture && services.Session.Ink < rules.pixelCost && CanvasLaunch.FixtureSteps > 0)
                {
                    triedFixture = true;
                    Debug.Log($"[Step Canvas] dev fixture simulated steps={CanvasLaunch.FixtureSteps}");
                    services.Simulator.Add(CanvasLaunch.FixtureSteps);
                }
                if (services.Session.Ink >= rules.pixelCost && services.Backend.Connected)
                {
                    selected = random.Next(rules.canvasSize * rules.canvasSize);
                    viewport.Cursor(selected);
                    PlaceSelection(automatic: true);
                }
            }
        }

        private void OpenSocial()
        {
            if (services.SquadMode)
                squad.Open();
            else
                leaderboard.Open();
        }

        private async void Select(int index)
        {
            selected = index;
            viewport.Cursor(index);
            long requested = ++selectionVersion;
            var pixel = paint.PixelAt(index);
            lastBy.text = "";
            Refresh();
            if (!pixel.HasValue)
                return;
            string uid = pixel.Value.Uid;
            string handle = uid == services.Backend.Uid ? services.Handle : services.Social.Leaderboard[uid]["handle"].Text;
            if (handle.Length == 0)
            {
                try { handle = (await services.Backend.Read($"leaderboard/{day}/{uid}"))["handle"].Text; }
                catch (Exception error) { Debug.LogWarning($"[Step Canvas] handle lookup: {error.Message}"); }
            }
            if (this != null && requested == selectionVersion)
                lastBy.text = "Last placed by " + (handle.Length > 0 ? handle : uid);
        }

        private async void PlaceSelection(bool automatic = false)
        {
            if (busy || selected < 0 || !paint.Loaded)
                return;
            busy = true;
            Refresh();
            try
            {
                int usePalette = automatic ? 0 : palette;
                int first = PaletteOffset(usePalette);
                var colors = Enumerable.Range(first, paletteSet.palettes[usePalette].colors.Length).ToArray();
                var selectedBrush = rules.brushes[automatic ? 0 : brush];
                int chosen = automatic ? colors[random.Next(colors.Length)] : first + shade;
                bool stamping = !automatic && stamp >= 0;
                string bitmap = stamping ? stamps[stamp].bitmap : null;
                var pixels = pixelRules.Shape(selected % rules.canvasSize, selected / rules.canvasSize,
                    chosen, selectedBrush, random, colors, bitmap);
                await paint.Place(pixels, selectedBrush, stamping, Time.unscaledTimeAsDouble);
                if (this != null && stamping)
                    stamp = -1;
            }
            catch (Exception error)
            {
                if (this != null)
                {
                    if (automatic) Debug.LogWarning($"[Step Canvas] autopaint skipped: {error.Message}");
                    else toasts.Show(error.GetBaseException().Message);
                }
            }
            finally
            {
                busy = false;
                if (this != null)
                    Refresh();
            }
        }

        private int PaletteOffset(int index) => paletteSet.palettes.Take(index).Sum(p => p.colors.Length);

        private Color32 ColorFor(int id)
        {
            foreach (var colors in paletteSet.palettes)
            {
                if (id >= 0 && id < colors.colors.Length) return colors.colors[id];
                id -= colors.colors.Length;
            }
            return new Color32(77, 85, 101, 255);
        }

        private void Draw(int index, WallPixel? pixel, bool flash) =>
            viewport.Draw(index, pixel.HasValue ? ColorFor(pixel.Value.Color) : new Color32(30, 39, 55, 255), flash);

        private void NextPalette()
        {
            do { palette = (palette + 1) % paletteSet.palettes.Length; }
            while (!PixelRules.Unlocked(paletteSet.palettes[palette].unlock, services.Session.State.unlocks));
            shade = 0;
            Refresh();
        }

        private void NextBrush()
        {
            do { brush = (brush + 1) % rules.brushes.Length; }
            while (!PixelRules.Unlocked(rules.brushes[brush].unlock, services.Session.State.unlocks));
            stamp = -1;
            Refresh();
        }

        private void SetSwatches()
        {
            var colors = paletteSet.palettes[palette].colors;
            for (int i = 0; i < swatches.Length; i++)
            {
                swatches[i].gameObject.SetActive(i < colors.Length);
                if (i < colors.Length)
                {
                    swatchColors[i].color = colors[i];
                    swatches[i].interactable = i != shade;
                }
            }
        }

        private void Refresh()
        {
            var session = services.Session;
            if (!PixelRules.Unlocked(paletteSet.palettes[palette].unlock, session.State.unlocks)) { palette = 0; shade = 0; }
            if (!PixelRules.Unlocked(rules.brushes[brush].unlock, session.State.unlocks)) brush = 0;
            if (!session.CanStamp) stamp = -1;
            stepRing.SetProgress(session.State.todaySteps, rules);
            streak.text = $"{session.State.streak.count} day streak";
            goal.text = services.SquadMode ? "Squad goal · view squad" :
                $"Personal goal  {LobbyView.Number(session.State.todaySteps)} / {LobbyView.Number(rules.dailyGoal)}";
            paletteLabel.text = paletteSet.palettes[palette].name;
            brushLabel.text = stamp < 0 ? rules.brushes[brush].name : stamps[stamp].title;
            stampControls.SetActive(session.CanStamp);
            SetSwatches();
            placeLabel.text = stamp >= 0 ? "Place stamp · free" : $"Place ({rules.brushes[brush].cost} Coins)";
            place.interactable = !busy && selected >= 0 && services.Backend.Connected;
        }

        private void OnSteps(int steps, StepSource source)
        {
            if (day != services.Session.State.dayKey)
                LoadDay();
            Refresh();
        }

        private void RefreshSocial()
        {
            connection.SetState(services.Social.IsMock, services.Social.Connected);
            leaderboard.Refresh();
            squad.Refresh();
            if (!paint.Loaded && services.Backend.Connected && day != null && !reloading)
                RetryWall();
        }

        private bool reloading;
        private async void RetryWall()
        {
            reloading = true;
            await Task.Delay(2000);
            if (this != null && !paint.Loaded && services.Backend.Connected)
                LoadDay();
            reloading = false;
        }

        private void Milestone(MilestoneRule rule) => toasts.Show($"{LobbyView.Number(rule.steps)} reached, +{rule.ink} Coins");
        private void LevelUp(int level) => toasts.Show($"Level {level} unlocked");
        private void StreakUnlocked(string unlock) => toasts.Show($"Streak unlock · {unlock}");

        private void OnDestroy()
        {
            paint?.Dispose();
            if (services == null || services.Session == null)
                return;
            services.Session.Events.StepsChanged -= OnSteps;
            services.Session.Events.MilestoneReached -= Milestone;
            services.Session.Events.LevelUp -= LevelUp;
            services.Session.Events.StreakUnlocked -= StreakUnlocked;
            services.Social.Toast -= toasts.Show;
            services.Social.Changed -= RefreshSocial;
        }
    }
}
