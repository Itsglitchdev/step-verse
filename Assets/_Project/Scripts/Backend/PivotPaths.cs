namespace StepVerse
{
    public static class PivotPaths
    {
        public static string Wardrobe(string uid) => $"users/{uid}/wardrobe";
        public static string PlayerLeague(string uid) => $"users/{uid}/league";
        public static string Vault(string uid) => $"users/{uid}/vault";
        public static string Group(string week, string group) => $"league/{week}/{group}";
        public static string Scores(string week, string group) => Group(week, group) + "/scores";
    }
}
