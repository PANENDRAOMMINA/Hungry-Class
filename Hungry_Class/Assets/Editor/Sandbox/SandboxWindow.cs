using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/* The Sandbox window. Open it from the top menu: Hungry Class > Sandbox.

   Choose a tool here and click in the Scene view to place things. When the level is finished,
   save it as one of the levels of the game.

   This script draws the window. SandboxPlacer handles the mouse in the Scene view,
   SandboxDrawing shows the route and foods, SandboxScene does the work, LevelFiles opens and saves levels,
   and LevelGenerator makes 12 levels. */

public class SandboxWindow : EditorWindow
{
    private static readonly string[] Tool_Names = { "Normal Unity", "Students", "Patrol points" };

    [SerializeField] private int chosenLevel; // 0 is the first level
    [SerializeField] private int seed = 1;    // for Generate 12 Levels
    [SerializeField] private Vector2 scroll;

    // ---------- Opening ----------

    [MenuItem("Hungry Class/Sandbox")]
    public static void Open()
    {
        if (!EditorApplication.isPlaying && !SandboxScene.IsOpen()) OpenScene();

        SandboxWindow window = GetWindow<SandboxWindow>("Sandbox");
        window.minSize = new Vector2(360, 480);
        SandboxPlacer.SetTool(SandboxPlacer.Tool.Students);
        ShowClassroom();
    }

    private static void OpenScene()
    {
        // asks to save the open scene if it has changes
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(SandboxScene.Scene_Path);
    }

    // Turns the Scene view to about the same side as the game camera
    private static void ShowClassroom()
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null) return;

        view.in2DMode = false;
        view.LookAt(new Vector3(0, 0, -0.5f), Quaternion.Euler(65, 0, 0), 12, false, true);
    }

    private void OnEnable()
    {
        LevelSettingsGUI.FindFoods();

        SceneView.duringSceneGui += OnSceneView;
        Camera.onPreCull += OnCameraDraws;
        Undo.undoRedoPerformed += Repaint;
        EditorApplication.hierarchyChanged += Repaint;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneView;
        Camera.onPreCull -= OnCameraDraws;
        Undo.undoRedoPerformed -= Repaint;
        EditorApplication.hierarchyChanged -= Repaint;
        SandboxPlacer.SetTool(SandboxPlacer.Tool.Off);
    }

    private void OnFocus()
    {
        LevelSettingsGUI.FindFoods(); // maybe a new food was made
    }

    // ---------- Scene view ----------

    private static bool CanEdit()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && SandboxScene.IsOpen();
    }

    private void OnSceneView(SceneView view)
    {
        // our tools only work in the sandbox, so other scenes get Unity's normal tools back
        if (!CanEdit())
        {
            if (SandboxPlacer.CurrentTool != SandboxPlacer.Tool.Off) SandboxPlacer.SetTool(SandboxPlacer.Tool.Off);
            return;
        }

        HideTeacherCone();
        view.wantsMouseMove = true;
        SandboxPlacer.HandleMouse(view);
        SandboxDrawing.Draw(LevelBuilder.ReadLevel());
    }

    // The teacher's own cone only gets its real shape in the game, so SandboxDrawing shows the view instead.
    // This hides it in the Scene view only. It is still there in the game.
    private static void HideTeacherCone()
    {
        GameObject cone = LevelBuilder.FindTeacher().GetComponentInChildren<Vision_Cone>().gameObject;
        if (!SceneVisibilityManager.instance.IsHidden(cone))
            SceneVisibilityManager.instance.Hide(cone, true);
    }

    private void OnCameraDraws(Camera camera)
    {
        bool isUserView = camera.cameraType == CameraType.SceneView || camera.cameraType == CameraType.Game;
        if (isUserView && CanEdit())
            SandboxDrawing.DrawFoodModels(camera, FindFirstObjectByType<Stall>());
    }

    // ---------- Drawing the window ----------

    private void OnGUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox("Stop the game to change the sandbox.", MessageType.Info);
            return;
        }

        if (!SandboxScene.IsOpen())
        {
            EditorGUILayout.HelpBox("The sandbox scene is not open.", MessageType.Info);
            if (GUILayout.Button("Open Sandbox Scene", GUILayout.Height(30)))
            {
                Open();
                GUIUtility.ExitGUI();
            }
            return;
        }

        // the scene itself is always the truth, so changes made by hand are shown here too
        LevelSettings settings = LevelBuilder.ReadLevel();

        scroll = EditorGUILayout.BeginScrollView(scroll);
        DrawTools();
        DrawSelected();
        DrawSettings(settings);
        bool levelIsFine = DrawChecks(settings);
        DrawLevels(levelIsFine);
        EditorGUILayout.EndScrollView();
    }

    private void DrawTools()
    {
        LevelSettingsGUI.Title("Place in the Scene view");

        int tool = GUILayout.Toolbar((int)SandboxPlacer.CurrentTool, Tool_Names, GUILayout.Height(28));
        if (tool != (int)SandboxPlacer.CurrentTool) SandboxPlacer.SetTool((SandboxPlacer.Tool)tool);

        string help = SandboxPlacer.CurrentTool == SandboxPlacer.Tool.Off
            ? "Use Unity's own tools. Choose Students or Patrol points to place things by clicking."
            : "Click the floor to place, drag to move, click to select. Delete removes it and Ctrl+Z undoes.";
        EditorGUILayout.HelpBox(help, MessageType.None);

        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(FindSelectedItem() == null))
        {
            if (GUILayout.Button("Remove Selected")) SandboxScene.Remove(FindSelectedItem());
        }
        if (GUILayout.Button("Clear Classroom")) SandboxScene.ClearClassroom();
        if (GUILayout.Button("Show Classroom")) ShowClassroom();
        EditorGUILayout.EndHorizontal();
    }

    private static Transform FindSelectedItem()
    {
        Transform selected = Selection.activeTransform;
        if (selected == null) return null;

        bool isItem = SandboxScene.FindStudents().Contains(selected) || SandboxScene.FindPatrolPoints().Contains(selected);
        return isItem ? selected : null;
    }

    // Settings of the student or patrol point you clicked
    private static void DrawSelected()
    {
        Transform item = FindSelectedItem();
        if (item == null) return;

        EditorGUI.BeginChangeCheck();

        if (item.TryGetComponent(out Human _))
        {
            LevelSettingsGUI.Title("Selected student");
            float energy = Mathf.Round(EditorGUILayout.Slider("Starting energy", SandboxScene.FindStartEnergy(item).x, 1, 99));
            if (EditorGUI.EndChangeCheck()) SandboxScene.SetStartEnergy(item, energy, energy);
        }
        else
        {
            LevelSettingsGUI.Title("Selected stop: " + item.name);
            float seconds = EditorGUILayout.Slider("Seconds at this stop", SandboxScene.FindWaitTime(item), 0, 10);
            if (EditorGUI.EndChangeCheck()) SandboxScene.SetWaitTime(item, seconds);
        }
    }

    // Each part is only applied when you change something in it
    private void DrawSettings(LevelSettings settings)
    {
        EditorGUI.BeginChangeCheck();
        LevelSettingsGUI.DrawGoal(settings);
        LevelSettingsGUI.DrawTimer(settings);
        if (EditorGUI.EndChangeCheck()) LevelBuilder.ApplyGoalAndTimer(settings);

        DrawAllStudents(settings);

        EditorGUI.BeginChangeCheck();
        LevelSettingsGUI.DrawFoods(settings);
        if (EditorGUI.EndChangeCheck()) LevelBuilder.ApplyFoods(settings);

        EditorGUI.BeginChangeCheck();
        float oldWaitTime = settings.waitTime;
        LevelSettingsGUI.DrawTeacher(settings);
        if (EditorGUI.EndChangeCheck())
        {
            LevelBuilder.ApplyTeacher(settings);
            if (settings.waitTime != oldWaitTime)
                SandboxScene.FindPatrolPoints().ForEach(point => SandboxScene.SetWaitTime(point, settings.waitTime));
        }

        if (GUI.changed) SceneView.RepaintAll();
    }

    // Changes all students at once. Only what you change is applied, so students keep their own energy.
    private static void DrawAllStudents(LevelSettings settings)
    {
        float oldMin = Mathf.Round(settings.minStartEnergy);
        float oldMax = Mathf.Round(settings.maxStartEnergy);
        float oldLoss = settings.energyLostPerSecond;

        EditorGUI.BeginChangeCheck();
        LevelSettingsGUI.Title("All students: " + SandboxScene.FindStudents().Count);
        LevelSettingsGUI.DrawStudentEnergy(settings);
        if (!EditorGUI.EndChangeCheck()) return;

        if (settings.energyLostPerSecond != oldLoss)
            SandboxScene.SetForAllStudents("energyLostPerSecond", settings.energyLostPerSecond);

        if (settings.minStartEnergy != oldMin || settings.maxStartEnergy != oldMax)
        {
            SandboxScene.SetForAllStudents("minStartEnergy", settings.minStartEnergy);
            SandboxScene.SetForAllStudents("maxStartEnergy", settings.maxStartEnergy);
        }
    }

    // Returns false when there is a mistake that has to be fixed first
    private static bool DrawChecks(LevelSettings settings)
    {
        LevelSettingsGUI.Title("Check");
        string mistake = SandboxScene.FindMistake() ?? LevelSettingsGUI.FindMistake(settings);

        if (mistake != null)
        {
            EditorGUILayout.HelpBox(mistake, MessageType.Error);
            return false;
        }

        List<float> energies = SandboxScene.FindStudents()
            .Select(student => SandboxScene.FindStartEnergy(student))
            .Select(energy => (energy.x + energy.y) / 2)
            .ToList();
        LevelChecker.Result result = LevelChecker.Check(settings, energies);
        EditorGUILayout.HelpBox(result.message, result.canBeWon ? MessageType.Info : MessageType.Warning);
        return true;
    }

    // ---------- Levels of the game ----------

    private void DrawLevels(bool levelIsFine)
    {
        LevelSettingsGUI.Title("Levels of the game");
        LevelList list = LevelFiles.FindList();

        if (list.levels.Count > 0)
        {
            string[] names = list.levels.Select((level, i) => "Level " + (i + 1)).ToArray();
            chosenLevel = Mathf.Clamp(EditorGUILayout.Popup("Level", chosenLevel, names), 0, names.Length - 1);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Open in Sandbox", GUILayout.Height(26))) OpenLevel(list.levels[chosenLevel]);
            using (new EditorGUI.DisabledScope(!levelIsFine))
            {
                if (GUILayout.Button("Save to Level " + (chosenLevel + 1), GUILayout.Height(26))) SaveLevel(list.levels[chosenLevel]);
            }
            EditorGUILayout.EndHorizontal();
        }

        using (new EditorGUI.DisabledScope(!levelIsFine))
        {
            if (GUILayout.Button("Save as New Level at the End"))
            {
                SaveLevel(LevelFiles.AddLevel());
                chosenLevel = list.levels.Count - 1;
            }
        }

        EditorGUILayout.Space(6);
        seed = EditorGUILayout.IntField(new GUIContent("Seed", "Another number gives other levels"), seed);
        if (GUILayout.Button("Generate 12 Levels")) GenerateLevels();
    }

    private void OpenLevel(LevelData level)
    {
        LevelFiles.Open(level);
        ShowNotification(new GUIContent("Opened level " + (chosenLevel + 1)));
        SceneView.RepaintAll();
        GUIUtility.ExitGUI(); // the settings above were drawn for the old level
    }

    private void SaveLevel(LevelData level)
    {
        LevelFiles.Save(level);
        ShowNotification(new GUIContent("Saved"));
    }

    private void GenerateLevels()
    {
        bool confirmed = EditorUtility.DisplayDialog("Generate 12 levels?",
            "Levels 1 to 12 are replaced, so changes you made to them are lost. The sandbox itself stays the same.",
            "Generate", "Cancel");

        if (confirmed)
        {
            LevelGenerator.GenerateAll(seed);
            ShowNotification(new GUIContent("Generated 12 levels"));
        }

        GUIUtility.ExitGUI();
    }
}
