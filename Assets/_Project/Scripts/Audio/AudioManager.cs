using UnityEngine;

namespace StepVerse
{
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip pixelTick;

        public void PlayPixelTick()
        {
            if (pixelTick != null)
                source.PlayOneShot(pixelTick, 0.25f);
        }
    }
}
