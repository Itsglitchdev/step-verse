using System;
using System.Linq;
using UnityEngine;

namespace StepVerse
{
    internal static class CanvasLaunch
    {
        private static string[] Args => Debug.isDebugBuild ? Environment.GetCommandLineArgs() : Array.Empty<string>();
        public static bool AutoPaint => Args.Contains("-autopaint");
        public static bool AutoOpen => AutoPaint || Args.Contains("-open-canvas");
        public static int FixtureSteps
        {
            get
            {
                const string prefix = "-autopaint-steps=";
                var value = Args.FirstOrDefault(a => a.StartsWith(prefix, StringComparison.Ordinal));
                return value != null && int.TryParse(value.Substring(prefix.Length), out int amount)
                    ? Mathf.Clamp(amount, 0, 20000) : 0;
            }
        }
    }
}
