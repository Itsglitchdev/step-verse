using TMPro;
using UnityEngine;

namespace StepVerse
{
    public sealed class WorldStageController : MonoBehaviour
    {
        [SerializeField] private RectTransform world, grass;
        [SerializeField] private CanvasGroup[] layers;
        [SerializeField] private ParticleSystem birds, burst;
        [SerializeField] private TMP_Text banner;
        [SerializeField] private GremlinView gremlin;
        [SerializeField] private ChestSlotView[] chests;
        private float[] startAlpha;
        private GameServices owner;
        private PivotConfig config;
        private float elapsed;
        private bool resuming;
        public int Stage { get; private set; } = -1;

        public void Bind(GameServices services)
        {
            owner = services;
            config = services.Rules.pivot;
            startAlpha = new float[layers.Length];
            for (int i = 0; i < chests.Length; i++)
            {
                int index = i;
                chests[i].Bind(config, () => owner.Session.ClaimChest(index));
            }
        }

        public void Refresh(int steps, bool instant = false)
        {
            for (int i = 0; i < chests.Length; i++)
                chests[i].Refresh(steps, config.worldStageThresholds[i], config.chests[i],
                    (owner.Session.State.chestClaimedMask & (1 << i)) != 0);

            gremlin.SetLook(owner.Session.State.wardrobe, owner.Session.Items, config.worldPulseRate);
            gremlin.Tint(ProfilePalette.Color(owner.Session.State.profileColor));
            instant |= resuming;
            int next = WorldStage.FromSteps(steps, config.worldStageThresholds);
            if (next == Stage && !instant) return;
            bool animate = Stage >= 0 && !instant;
            bool stageUp = next > Stage;
            Stage = next;
            banner.text = config.stageBanners[next];
            gremlin.SetPose(next);
            for (int i = 0; i < layers.Length; i++) startAlpha[i] = layers[i].alpha;
            elapsed = animate ? 0 : config.worldTransitionSeconds;
            ApplyLayers(animate ? 0 : 1);
            if (next == 2) birds.Play();
            else birds.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!animate) burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (animate && stageUp)
            {
                burst.Emit(next == layers.Length - 1 ? config.goldenBurstCount : config.stageBurstCount);
                owner.Audio?.PlayStageUp();
                owner.Audio?.PlayBanner();
            }
        }

        private void Update()
        {
            if (config == null || Stage < 0) return;
            if (elapsed < config.worldTransitionSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                ApplyLayers(Mathf.SmoothStep(0, 1, elapsed / config.worldTransitionSeconds));
            }
            float t = Mathf.Clamp01(elapsed / config.worldTransitionSeconds);
            float arc = t < 1 ? Mathf.Sin(t * Mathf.PI) : 0;
            world.anchoredPosition = new Vector2(Mathf.Sin(t * config.worldShakeFrequency) *
                config.worldShakeDistance * arc, 0);
            gremlin.Move(Mathf.Sin(Time.unscaledTime * config.worldPulseRate) * config.gremlinBob +
                arc * config.gremlinJump, arc * config.gremlinSquash);
            grass.localScale = Vector3.one * (Stage == 3 ? Mathf.Lerp(.25f, 1, t) : 1);
        }

        private void ApplyLayers(float t)
        {
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].alpha = Mathf.Lerp(startAlpha[i], i == Stage ? 1 : 0, t);
                layers[i].gameObject.SetActive(i == Stage || layers[i].alpha > 0);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused && owner != null && owner.Session != null)
            {
                resuming = true;
                owner.Session.RefreshDay();
                resuming = false;
                Refresh(owner.Session.State.todaySteps, true);
            }
        }
    }
}
