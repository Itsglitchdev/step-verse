using UnityEngine;

namespace StepVerse
{
    /// <summary>Gives the authored streak flame a gentle flicker without changing the layout.</summary>
    public sealed class StreakFlameMotion : MonoBehaviour
    {
        private void Update()
        {
            float phase = Time.unscaledTime * 7f;
            transform.localScale = new Vector3(1f + .04f * Mathf.Sin(phase + 1f), 1f + .10f * Mathf.Sin(phase), 1f);
            transform.localRotation = Quaternion.Euler(0, 0, 5f * Mathf.Sin(phase * .8f));
        }
    }
}

