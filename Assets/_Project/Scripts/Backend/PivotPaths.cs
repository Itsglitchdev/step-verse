namespace StepVerse
{
    public static class PivotPaths
    {
        public static string Wardrobe(string uid) => $"users/{uid}/wardrobe";
        public static string PlayerLeague(string uid) => $"users/{uid}/league";
        public static string Vault(string uid) => $"users/{uid}/vault";
        public static string Groups(string week, int tier) => tier > 0 ? $"league/{week}/{tier}" : $"league/{week}";
        public static string Group(string week, string group, int tier = 0) => $"{Groups(week, tier)}/{group}";
        public static string Scores(string week, string group, int tier = 0) => Group(week, group, tier) + "/scores";
    }
}
