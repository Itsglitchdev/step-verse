namespace StepVerse
{
    public sealed class Logger
    {
        public void Warning(string message) => UnityEngine.Debug.LogWarning("[StepVerse] " + message);
    }
}
