namespace StepVerse
{
    /// <summary>Tracks welcome progress independently of the scene.</summary>
    public sealed class WelcomeFlow
    {
        public enum Phase { FirstRun, ReturningAutoLogin, Validating, SigningIn, Claiming, Failed, Done }
        public Phase State { get; private set; }
        public WelcomeFlow(bool returning) => State = returning ? Phase.ReturningAutoLogin : Phase.FirstRun;
        public void Validate() => State = Phase.Validating;
        public void SignIn() => State = Phase.SigningIn;
        public void Claim() => State = Phase.Claiming;
        public void Fail() => State = Phase.Failed;
        public void Complete() => State = Phase.Done;
        public static bool CanContinueOffline(bool returning, bool timedOut, bool offline) => returning && (timedOut || offline);
    }
}