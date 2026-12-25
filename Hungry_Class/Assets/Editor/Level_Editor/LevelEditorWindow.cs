using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/* The Level Editor window. Open it from the top menu: Hungry Class > Level Editor.

   This script only draws the window. The settings it shares with the Sandbox window are drawn
   by LevelSettingsGUI. The work is done in LevelBuilder,
   and LevelChecker tells if the level can be won. */

public class LevelEditorWindow : EditorWindow
{
    [SerializeField] private LevelSettings settings = new LevelSettings();
    [SerializeField] private string newLevelName = "";
    [SerializeField] private Vector2 scroll;

    // the layout of the open level, to know if the students have to be placed again
    [SerializeField] private int openLevelRows;
    [SerializeField] private int openLevelStudentsPerRow;

    [MenuItem("Hungry Class/Level Editor")]
    public static void Open()
    {
        LevelEditorWindow window = GetWindow<LevelEditorWindow>("Level Editor");
        window.minSize = new Vector2(360, 480);
        window.ReadOpenLevel();
    }

    private void OnEnable()
    {
        LevelSettingsGUI.FindFoods();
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
        LevelSettingsGUI.FindFoods();
        if (string.IsNullOrEmpty(newLevelName) || LevelNames.Exists(newLevelName))
            newLevelName = LevelNames.FindFree();

        if (!LevelBuilder.IsLevelOpen())
        {
            if (settings.foods.Count == 0) LevelSettingsGUI.AddFood(settings);
            return;
        }

        settings = LevelBuilder.ReadLevel();
        openLevelRows = settings.rows;
        openLevelStudentsPerRow = settings.studentsPerRow;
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
        LevelSettingsGUI.DrawGoal(settings);
        DrawStudents();
        LevelSettingsGUI.DrawFoods(settings);
        LevelSettingsGUI.DrawTeacher(settings);
        LevelSettingsGUI.DrawTimer(settings);
        bool settingsAreFine = DrawChecks();
        DrawCreateButton(settingsAreFine);
        DrawUpdateButton(settingsAreFine);
        EditorGUILayout.EndScrollView();
    }

    private void DrawStudents()
    {
        LevelSettingsGUI.Title("Students");
        settings.rows = EditorGUILayout.IntSlider("Rows", settings.rows, 1, LevelSettings.Max_Rows);
        settings.studentsPerRow = EditorGUILayout.IntSlider("Students in each row", settings.studentsPerRow, 1, LevelSettings.Max_Students_Per_Row);
        LevelSettingsGUI.DrawStudentEnergy(settings);
    }

    // Returns false when the settings contain a mistake that has to be fixed first
    private bool DrawChecks()
    {
        LevelSettingsGUI.Title("Check");
        string mistake = LevelSettingsGUI.FindMistake(settings);

        if (mistake != null)
        {
            EditorGUILayout.HelpBox(mistake, MessageType.Error);
            return false;
        }

        LevelChecker.Result result = LevelChecker.Check(settings, settings.StudentCount);
        EditorGUILayout.HelpBox(result.message, result.canBeWon ? MessageType.Info : MessageType.Warning);
        return true;
    }

    private void DrawCreateButton(bool settingsAreFine)
    {
        LevelSettingsGUI.Title("New level");
        newLevelName = EditorGUILayout.TextField("Name", newLevelName);

        string nameMistake = LevelNames.FindMistake(newLevelName);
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
        LevelSettingsGUI.Title("Open level: " + SceneManager.GetActiveScene().name);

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
}
