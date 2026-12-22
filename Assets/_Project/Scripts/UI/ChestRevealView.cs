using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class ChestRevealView : MonoBehaviour
    {
        [SerializeField] private TMP_Text title, coins, xp, level, itemName, nextLabel;
        [SerializeField] private Image chest, xpFill, itemIcon, rarityGlow;
        [SerializeField] private RectTransform burst;
        [SerializeField] private GameObject itemCard;
        [SerializeField] private Sprite closedSprite, openSprite;
        [SerializeField] private Button skip, next, equip;
        [SerializeField] private Color[] rarityColors;
        private GameServices services;
        private ChestReceipt current;
        private ItemDefinition item;
        private float elapsed;
        private int lastBeat;
        private bool opened, itemPlayed;

        private void Awake()
        {
            skip.onClick.AddListener(Finish);
            next.onClick.AddListener(Continue);
            equip.onClick.AddListener(() =>
            {
                if (item != null) services.Session.Equip(item.slot, item.id);
                Continue();
            });
        }

        public void Bind(GameServices owner) => services = owner;

        public void ShowPending()
        {
            if (current != null || services.Session.State.pendingReveals.Count == 0) return;
            current = services.Session.State.pendingReveals[0];
            item = services.Session.Items.FirstOrDefault(definition => definition.id == current.itemId);
            elapsed = 0;
            lastBeat = -1;
            opened = itemPlayed = false;
            title.text = current.away ? "Opened while you were away" : "Chest opened";
            itemName.text = item?.name ?? "";
            itemIcon.sprite = item?.sprite;
            if (item != null) rarityGlow.color = rarityColors[(int)item.rarity];
            nextLabel.text = services.Session.State.pendingReveals.Count > 1 ? "Next" : "Later";
            gameObject.SetActive(true);
            Render();
        }

        private void Update()
        {
            if (current == null) return;
            elapsed += Time.unscaledDeltaTime;
            Render();
        }

        private void Finish()
        {
            elapsed = services.Rules.pivot.chestBeatSeconds * services.Rules.pivot.chestShakeBeats +
                services.Rules.pivot.chestRevealStepSeconds * 3;
            Render();
        }

        private void Render()
        {
            var config = services.Rules.pivot;
            float shakeEnd = config.chestBeatSeconds * config.chestShakeBeats;
            float after = elapsed - shakeEnd;
            if (after < 0)
            {
                int beat = (int)(elapsed / config.chestBeatSeconds);
                if (beat != lastBeat)
                {
                    lastBeat = beat;
                    services.Audio.PlayChestShake();
                }
            }
            else if (!opened)
            {
                opened = true;
                services.Audio.PlayChestOpen();
                if (Application.isMobilePlatform && !services.Session.State.vibrationMuted) Handheld.Vibrate();
            }
            chest.sprite = opened ? openSprite : closedSprite;
            chest.rectTransform.localRotation = Quaternion.Euler(0, 0,
                opened ? 0 : Mathf.Sin(elapsed / config.chestBeatSeconds * 2 * Mathf.PI) * config.chestShakeAngle);
            float duration = config.chestRevealStepSeconds;
            burst.gameObject.SetActive(after >= 0 && after < duration);
            burst.localScale = Vector3.one * Mathf.Lerp(.35f, 1.4f, Mathf.Clamp01(after / duration));
            coins.text = opened ? $"+{Mathf.RoundToInt(current.coins * Mathf.Clamp01(after / duration))} Coins" : "";
            float xpProgress = Mathf.Clamp01((after - duration) / duration);
            xpFill.fillAmount = xpProgress;
            xp.text = xpProgress > 0 && current.xp > 0 ? $"+{current.xp} XP" : "";
            level.text = xpProgress >= 1 && current.level > current.priorLevel ? $"Level up · {current.level}" : "";
            bool last = after >= duration * 2;
            nextLabel.text = services.Session.State.pendingReveals.Count > 1 ? "Next" : "Later";
            itemCard.SetActive(last && item != null);
            equip.gameObject.SetActive(last && item != null);
            next.gameObject.SetActive(last);
            skip.gameObject.SetActive(!last);
            if (last && item != null && !itemPlayed)
            {
                itemPlayed = true;
                services.Audio.PlayItem(item.rarity);
            }
        }

        private void Continue()
        {
            services.Session.AcknowledgeChest(current);
            current = null;
            gameObject.SetActive(false);
            ShowPending();
        }
    }
}
