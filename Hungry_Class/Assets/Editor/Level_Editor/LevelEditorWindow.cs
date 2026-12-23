using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/* The Level Editor window. Open it from the top menu: Hungry Class > Level Editor.

   This script only draws the window. The work is done in LevelBuilder,
   and LevelChecker tells if the level can be won. */

public class LevelEditorWindow : EditorWindow
{
    [SerializeField] private LevelSettings settings = new LevelSettings();
    [SerializeField] private string newLevelName = "";
    [SerializeField] private Vector2 scroll;

    // the layout of the open level, to know if the students have to be placed again
    [SerializeField] private int openLevelRows;
    [SerializeField] private int openLevelStudentsPerRow;

    private GameObject[] foodPrefabs; // every food that can be put on the stall
    private string[] foodNames;

    [MenuItem("Hungry Class/Level Editor")]
    public static void Open()
    {
        LevelEditorWindow window = GetWindow<LevelEditorWindow>("Level Editor");
        window.minSize = new Vector2(360, 480);
        window.ReadOpenLevel();
    }

    private void OnEnable()
    {
        FindFoods();
        EditorSceneManager.activeSceneChangedInEditMode += OnSceneChanged;
    }

    private void OnDisable()
    {
        EditorSceneManager.activeSceneChangedInEditMode -= OnSceneChanged;
    }

    private void OnSceneChanged(Scene oldScene, Scene newScene)
    {
        ReadOpenLevel();
        Repaint();
    }

    private void ReadOpenLevel()
    {
        FindFoods();
        if (string.IsNullOrEmpty(newLevelName) || LevelExists(newLevelName))
            newLevelName = FindFreeLevelName();

        if (!LevelBuilder.IsLevelOpen())
        {
            if (settings.foods.Count == 0) AddFood();
            return;
        }

        settings = LevelBuilder.ReadLevel();
        openLevelRows = settings.rows;
        openLevelStudentsPerRow = settings.studentsPerRow;
    }

    // A food can be used when its prefab has a Food_Item script and takes time to eat
    private void FindFoods()
    {
        foodPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(prefab => prefab.TryGetComponent(out Food_Item food) && food.Eating_Time > 0)
            .ToArray();
        foodNames = foodPrefabs.Select(prefab => prefab.name).ToArray();
    }

    // ---------- Drawing the window ----------

    private void OnGUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox("Stop the game to use the Level Editor.", MessageType.Info);
            return;
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        DrawStudents();
        DrawFoods();
        DrawTeacher();
        DrawTimer();
        bool settingsAreFine = DrawChecks();
        DrawCreateButton(settingsAreFine);
        DrawUpdateButton(settingsAreFine);
        EditorGUILayout.EndScrollView();
    }

    private void DrawStudents()
    {
        Title("Students");
        settings.rows = EditorGUILayout.IntSlider("Rows", settings.rows, 1, LevelSettings.Max_Rows);
        settings.studentsPerRow = EditorGUILayout.IntSlider("Students in each row", settings.studentsPerRow, 1, LevelSettings.Max_Students_Per_Row);
        settings.minStartEnergy = Mathf.Round(EditorGUILayout.Slider("Lowest starting energy", settings.minStartEnergy, 1, 99));
        settings.maxStartEnergy = Mathf.Round(EditorGUILayout.Slider("Highest starting energy", settings.maxStartEnergy, 1, 99));
        settings.energyLostPerSecond = EditorGUILayout.Slider("Energy lost per second", settings.energyLostPerSecond, 0, 10);
    }

    private void DrawFoods()
    {
        Title("Food stall");

        for (int i = 0; i < settings.foods.Count; i++)
        {
            FoodChoice food = settings.foods[i];
            EditorGUILayout.BeginHorizontal();

            int current = System.Array.IndexOf(foodPrefabs, food.prefab);
            int chosen = EditorGUILayout.Popup(current, foodNames);
            if (chosen >= 0) food.prefab = foodPrefabs[chosen];

            food.amount = Mathf.Clamp(EditorGUILayout.IntField(food.amount, GUILayout.Width(50)), 1, 99);

            bool remove = GUILayout.Button("Remove", GUILayout.Width(70));
            EditorGUILayout.EndHorizontal();

            if (remove)
            {
                settings.foods.RemoveAt(i);
                GUIUtility.ExitGUI(); // draw the shorter list next time
            }
        }

        using (new EditorGUI.DisabledScope(settings.foods.Count >= LevelSettings.Max_Foods || foodPrefabs.Length == 0))
        {
            if (GUILayout.Button("Add food")) AddFood();
        }
    }

    private void AddFood()
    {
        if (foodPrefabs.Length == 0) return;

        // prefer a food that isn't on the stall yet
        GameObject prefab = foodPrefabs.FirstOrDefault(food => settings.foods.All(used => used.prefab != food));
        settings.foods.Add(new FoodChoice { prefab = prefab != null ? prefab : foodPrefabs[0] });
    }

    private void DrawTeacher()
    {
        Title("Teacher");
        settings.walkSpeed = EditorGUILayout.Slider("Walking speed", settings.walkSpeed, 0.5f, 6);
        settings.waitTime = EditorGUILayout.Slider("Seconds at each stop", settings.waitTime, 0, 10);
        settings.normalAngle = Mathf.Round(EditorGUILayout.Slider("View angle", settings.normalAngle, 10, 170));
        settings.extendedView = EditorGUILayout.Toggle("Wider view when stopped", settings.extendedView);

        using (new EditorGUI.DisabledScope(!settings.extendedView))
            settings.extendedAngle = Mathf.Round(EditorGUILayout.Slider("Wider view angle", settings.extendedAngle, 10, 170));

        settings.viewDistance = EditorGUILayout.Slider("View distance", settings.viewDistance, 2, 12);
    }

    private void DrawTimer()
    {
        Title("Timer");
        settings.roundSeconds = EditorGUILayout.IntSlider("Round length (seconds)", settings.roundSeconds, 10, 300);
    }

    // Returns false when the settings contain a mistake that has to be fixed first
    private bool DrawChecks()
    {
        Title("Check");
        string mistake = FindMistake();

        if (mistake != null)
        {
            EditorGUILayout.HelpBox(mistake, MessageType.Error);
            return false;
        }

        LevelChecker.Result result = LevelChecker.Check(settings);
        EditorGUILayout.HelpBox(result.message, result.canBeWon ? MessageType.Info : MessageType.Warning);
        return true;
    }

    private string FindMistake()
    {
        if (settings.foods.Count == 0)
            return "Add at least one food.";
        if (settings.foods.Any(food => food.prefab == null))
            return "Choose a food for every line of the food stall.";
        if (settings.minStartEnergy > settings.maxStartEnergy)
            return "The lowest starting energy is higher than the highest starting energy.";
        return null;
    }

    private void DrawCreateButton(bool settingsAreFine)
    {
        Title("New level");
        newLevelName = EditorGUILayout.TextField("Name", newLevelName);

        string nameMistake = FindNameMistake();
        if (nameMistake != null)
            EditorGUILayout.HelpBox(nameMistake, MessageType.Error);

        using (new EditorGUI.DisabledScope(!settingsAreFine || nameMistake != null))
        {
            if (!GUILayout.Button("Create New Level", GUILayout.Height(30))) return;
        }

        // asks to save the open scene if it has changes
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            LevelBuilder.CreateLevel(newLevelName, settings);
            ReadOpenLevel();
        }

        GUIUtility.ExitGUI();
    }

    private void DrawUpdateButton(bool settingsAreFine)
    {
        Title("Open level: " + SceneManager.GetActiveScene().name);

        if (!LevelBuilder.IsLevelOpen())
        {
            EditorGUILayout.HelpBox("The open scene is not a level. Create a new level, or open one from " + LevelBuilder.Levels_Folder + ".", MessageType.Info);
            return;
        }

        if (LevelBuilder.IsTemplateOpen())
        {
            EditorGUILayout.HelpBox("This is the template that new levels are copied from, so it can't be updated here.", MessageType.Info);
            return;
        }

        if (GUILayout.Button("Read settings from this level again"))
        {
            ReadOpenLevel();
            GUIUtility.ExitGUI();
        }

        using (new EditorGUI.DisabledScope(!settingsAreFine))
        {
            if (!GUILayout.Button("Update This Level", GUILayout.Height(30))) return;
        }

        UpdateOpenLevel();
        GUIUtility.ExitGUI();
    }

    private void UpdateOpenLevel()
    {
        bool layoutChanged = settings.rows != openLevelRows || settings.studentsPerRow != openLevelStudentsPerRow;

        if (layoutChanged)
        {
            bool confirmed = EditorUtility.DisplayDialog("Place the students again?",
                "You changed the rows or students. All students and the teacher's route will be placed again, "
                + "so anything you moved by hand there is lost.", "Place again", "Cancel");
            if (!confirmed) return;
        }

        LevelBuilder.ApplyLevel(settings, layoutChanged);
        ReadOpenLevel();
        ShowNotification(new GUIContent("Level updated and saved"));
    }

    private static void Title(string text)
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }

    // ---------- Level names ----------

    private string FindNameMistake()
    {
        if (string.IsNullOrWhiteSpace(newLevelName))
            return "Give the level a name.";
        if (newLevelName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return "The name can't contain characters like / \\ : * ?";
        if (LevelExists(newLevelName))
            return "There is already a level with this name.";
        return null;
    }

    private static bool LevelExists(string levelName)
    {
        return File.Exists(LevelBuilder.GetLevelPath(levelName));
    }

    // Level_01, Level_02 and so on
    private static string FindFreeLevelName()
    {
        int number = 1;
        while (LevelExists("Level_" + number.ToString("00")))
            number++;

        return "Level_" + number.ToString("00");
    }
}
