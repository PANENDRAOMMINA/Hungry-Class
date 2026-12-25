using System.Linq;
using UnityEditor;
using UnityEngine;

/* Draws the settings that the Level Editor window and the Sandbox window have in common.
   To add a new setting: add it to LevelSettings, draw it here, and read/apply it in LevelBuilder. */

public static class LevelSettingsGUI
{
    private static GameObject[] foodPrefabs = new GameObject[0]; // every food that can be put on the stall
    private static string[] foodNames = new string[0];

    private static readonly string[] Goal_Names = { "Fill to 100", "Keep alive" }; // same order as GameGoal
    private static readonly string[] Movement_Names = { "Full shape", "To and fro" };

    // A food can be used when its prefab has a Food_Item script and takes time to eat
    public static void FindFoods()
    {
        foodPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(prefab => prefab.TryGetComponent(out Food_Item food) && food.Eating_Time > 0)
            .ToArray();
        foodNames = foodPrefabs.Select(prefab => prefab.name).ToArray();
    }

    public static void DrawGoal(LevelSettings settings)
    {
        Title("Game goal");
        settings.goal = (GameGoal)GUILayout.Toolbar((int)settings.goal, Goal_Names);

        string explanation = settings.goal == GameGoal.FillToFull
            ? "Win: every student reaches 100 before the time is up"
            : "Win: no student reaches 0 until the time is up";
        EditorGUILayout.LabelField(explanation, EditorStyles.miniLabel);
    }

    public static void DrawStudentEnergy(LevelSettings settings)
    {
        settings.minStartEnergy = Mathf.Round(EditorGUILayout.Slider("Lowest starting energy", settings.minStartEnergy, 1, 99));
        settings.maxStartEnergy = Mathf.Round(EditorGUILayout.Slider("Highest starting energy", settings.maxStartEnergy, 1, 99));
        settings.energyLostPerSecond = EditorGUILayout.Slider("Energy lost per second", settings.energyLostPerSecond, 0, 10);
    }

    public static void DrawFoods(LevelSettings settings)
    {
        Title("Food stall");
        FoodChoice foodToRemove = null;

        foreach (FoodChoice food in settings.foods)
        {
            EditorGUILayout.BeginHorizontal();

            int current = System.Array.IndexOf(foodPrefabs, food.prefab);
            int chosen = EditorGUILayout.Popup(current, foodNames);
            if (chosen >= 0) food.prefab = foodPrefabs[chosen];

            food.amount = Mathf.Clamp(EditorGUILayout.IntField(food.amount, GUILayout.Width(50)), 1, 99);

            if (GUILayout.Button("Remove", GUILayout.Width(70))) foodToRemove = food;
            EditorGUILayout.EndHorizontal();
        }

        if (foodToRemove != null) settings.foods.Remove(foodToRemove);

        using (new EditorGUI.DisabledScope(settings.foods.Count >= LevelSettings.Max_Foods || foodPrefabs.Length == 0))
        {
            if (GUILayout.Button("Add food")) AddFood(settings);
        }
    }

    public static void AddFood(LevelSettings settings)
    {
        if (foodPrefabs.Length == 0) return;

        // prefer a food that isn't on the stall yet
        GameObject prefab = foodPrefabs.FirstOrDefault(food => settings.foods.All(used => used.prefab != food));
        settings.foods.Add(new FoodChoice { prefab = prefab != null ? prefab : foodPrefabs[0] });
    }

    public static void DrawTeacher(LevelSettings settings)
    {
        Title("Teacher");
        settings.toAndFro = GUILayout.Toolbar(settings.toAndFro ? 1 : 0, Movement_Names) == 1;
        EditorGUILayout.LabelField(settings.toAndFro ? "Walks 1, 2, 3 and back: 2, 1" : "Walks 1, 2, 3 and then to 1 again", EditorStyles.miniLabel);
        settings.walkSpeed = EditorGUILayout.Slider("Walking speed", settings.walkSpeed, 0.5f, 6);
        settings.waitTime = EditorGUILayout.Slider("Seconds at each stop", settings.waitTime, 0, 10);
        settings.normalAngle = Mathf.Round(EditorGUILayout.Slider("View angle", settings.normalAngle, 10, 170));
        settings.extendedView = EditorGUILayout.Toggle("Wider view when stopped", settings.extendedView);

        using (new EditorGUI.DisabledScope(!settings.extendedView))
            settings.extendedAngle = Mathf.Round(EditorGUILayout.Slider("Wider view angle", settings.extendedAngle, 10, 170));

        settings.viewDistance = EditorGUILayout.Slider("View distance", settings.viewDistance, 2, 12);
    }

    public static void DrawTimer(LevelSettings settings)
    {
        Title("Timer");
        settings.roundSeconds = EditorGUILayout.IntSlider("Round length (seconds)", settings.roundSeconds, 10, 300);
    }

    // Returns a mistake that has to be fixed first, or null when the settings are fine
    public static string FindMistake(LevelSettings settings)
    {
        if (settings.foods.Count == 0)
            return "Add at least one food.";
        if (settings.foods.Any(food => food.prefab == null))
            return "Choose a food for every line of the food stall.";
        if (settings.minStartEnergy > settings.maxStartEnergy)
            return "The lowest starting energy is higher than the highest starting energy.";
        return null;
    }

    public static void Title(string text)
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }
}
