using UnityEngine;

namespace StepVerse
{
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip pixelTick;

        [SerializeField] private AudioClip tap, chestShake, stageUp, coin, banner, chestOpen, itemCommon, itemRare, itemEpic;

        public void SetMuted(bool muted)
        {
            if (source != null) source.mute = muted;
        }

        public void PlayPixelTick() => Play(pixelTick, 0.25f);
        public void PlayTap() => Play(tap);
        public void PlayChestShake() => Play(chestShake);
        public void PlayStageUp() => Play(stageUp);
        public void PlayCoin() => Play(coin);
        public void PlayBanner() => Play(banner);
        public void PlayChestOpen() => Play(chestOpen);
        public void PlayItem(ItemRarity rarity) => Play(rarity switch
        {
            ItemRarity.Rare => itemRare, ItemRarity.Epic => itemEpic, _ => itemCommon
        });

        private void Play(AudioClip clip, float volume = 1)
        {
            if (clip != null && source != null && !source.mute)
                source.PlayOneShot(clip, volume);
        }
    }
}
