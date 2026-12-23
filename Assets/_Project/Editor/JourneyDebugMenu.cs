using UnityEditor;
using UnityEngine;

namespace StepVerse.Editor
{
    internal static class JourneyDebugMenu
    {
        private const string Root = "StepVerse/The Next Stop/Simulate/";

        [MenuItem(Root + "Add 500 Steps", false, 0)]
        private static void Add500() => Journey()?.SimulateStepsFromEditor(500);

        [MenuItem(Root + "Add 1,000 Steps", false, 1)]
        private static void Add1000() => Journey()?.SimulateStepsFromEditor(1000);

        [MenuItem(Root + "Complete 3-Day Streak", false, 20)]
        private static void Streak3() => Journey()?.SimulateStreakFromEditor(3);

        [MenuItem(Root + "Complete 7-Day Streak", false, 21)]
        private static void Streak7() => Journey()?.SimulateStreakFromEditor(7);

        [MenuItem(Root + "Add 500 Steps", true)]
        [MenuItem(Root + "Add 1,000 Steps", true)]
        [MenuItem(Root + "Complete 3-Day Streak", true)]
        [MenuItem(Root + "Complete 7-Day Streak", true)]
        private static bool CanSimulate() => Journey()?.CanSimulateFromEditor == true;

        private static NextStopJourneyView Journey() =>
            EditorApplication.isPlaying ? Object.FindAnyObjectByType<NextStopJourneyView>() : null;
    }
}
