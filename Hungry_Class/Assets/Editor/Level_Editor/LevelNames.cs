using System.IO;

/* Checks and suggests names for new levels. */

public static class LevelNames
{
    // Returns what is wrong with the name, or null when it can be used
    public static string FindMistake(string levelName)
    {
        if (string.IsNullOrWhiteSpace(levelName))
            return "Give the level a name.";
        if (levelName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return "The name can't contain characters like / \\ : * ?";
        if (Exists(levelName))
            return "There is already a level with this name.";
        return null;
    }

    public static bool Exists(string levelName)
    {
        return File.Exists(LevelBuilder.GetLevelPath(levelName));
    }

    // Level_01, Level_02 and so on
    public static string FindFree()
    {
        int number = 1;
        while (Exists("Level_" + number.ToString("00")))
            number++;

        return "Level_" + number.ToString("00");
    }
}
