using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace StepVerse
{
    internal static class FirebaseStartupTrace
    {
        private static string[] DeveloperArgs => Debug.isDebugBuild ? Environment.GetCommandLineArgs() : Array.Empty<string>();
        public static int AutowalkSteps => int.TryParse(DeveloperArgs.FirstOrDefault(arg =>
            arg.StartsWith("-autowalk=", StringComparison.Ordinal))?.Substring("-autowalk=".Length), out int steps) ? steps : 0;
        public static bool AutoLogin => DeveloperArgs.Contains("-autologin");
        public static string Probe => DeveloperArgs.FirstOrDefault(arg => arg.StartsWith("-firebase-probe=", StringComparison.Ordinal))?
            .Substring("-firebase-probe=".Length);

        public static void Phase(string message) =>
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null,
                "[The Next Stop Firebase] {0} (thread {1})", message, Thread.CurrentThread.ManagedThreadId);
        public static void Failure(string phase, Exception error) => Debug.LogWarning($"[The Next Stop Firebase] {phase} failed: {error}");

        public static async Task CompleteProbe(string stage, int exitCode = 0)
        {
            Phase($"probe {stage} finished, exit={exitCode}; observing native workers for 10 seconds");
            await Task.Delay(TimeSpan.FromSeconds(10));
            Phase($"probe {stage} survived observation; quitting with {exitCode}");
            Application.Quit(exitCode);
        }
    }

    internal sealed class FirebaseStartupException : Exception
    {
        public FirebaseStartupException(Exception cause) : base("Firebase initialization failed: " + cause.GetBaseException().Message, cause) { }
    }
}
