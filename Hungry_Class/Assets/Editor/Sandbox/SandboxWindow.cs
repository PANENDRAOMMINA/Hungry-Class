using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/* The Sandbox window. Open it from the top menu: Hungry Class > Sandbox.

   Choose a tool here and click in the Scene view to place things. When the level is finished,
   Create New Level makes a new scene from it.

   This script draws the window. SandboxPlacer handles the mouse in the Scene view,
   SandboxDrawing shows the route and foods, and SandboxScene does the work. */

public class SandboxWindow : EditorWindow
{
    private static readonly string[] Tool_Names = { "Normal Unity", "Students", "Patrol points" };

    [SerializeField] private string newLevelName = "";
    [SerializeField] private string lastCreatedLevel = ""; // the path of the scene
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
        if (string.IsNullOrEmpty(newLevelName)) newLevelName = LevelNames.FindFree();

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
        DrawSettings(settings);
        bool levelIsFine = DrawChecks(settings);
        DrawCreateButton(levelIsFine);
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

    // Each part is only applied when you change something in it
    private void DrawSettings(LevelSettings settings)
    {
        EditorGUI.BeginChangeCheck();
        LevelSettingsGUI.Title("Students: " + SandboxScene.FindStudents().Count);
        LevelSettingsGUI.DrawStudentEnergy(settings);
        if (EditorGUI.EndChangeCheck()) LevelBuilder.ApplyStudentEnergy(settings);

        EditorGUI.BeginChangeCheck();
        LevelSettingsGUI.DrawFoods(settings);
        if (EditorGUI.EndChangeCheck()) LevelBuilder.ApplyFoods(settings);

        EditorGUI.BeginChangeCheck();
        LevelSettingsGUI.DrawTeacher(settings);
        if (EditorGUI.EndChangeCheck()) LevelBuilder.ApplyTeacher(settings);

        EditorGUI.BeginChangeCheck();
        LevelSettingsGUI.DrawTimer(settings);
        if (EditorGUI.EndChangeCheck()) LevelBuilder.ApplyTimer(settings);

        if (GUI.changed) SceneView.RepaintAll();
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

        LevelChecker.Result result = LevelChecker.Check(settings, SandboxScene.FindStudents().Count);
        EditorGUILayout.HelpBox(result.message, result.canBeWon ? MessageType.Info : MessageType.Warning);
        return true;
    }

    private void DrawCreateButton(bool levelIsFine)
    {
        LevelSettingsGUI.Title("Create a level from this sandbox");
        newLevelName = EditorGUILayout.TextField("Name", newLevelName);

        string nameMistake = LevelNames.FindMistake(newLevelName);
        if (nameMistake != null) EditorGUILayout.HelpBox(nameMistake, MessageType.Error);

        bool create;
        using (new EditorGUI.DisabledScope(!levelIsFine || nameMistake != null))
            create = GUILayout.Button("Create New Level", GUILayout.Height(30));

        if (create)
        {
            CreateLevel();
            GUIUtility.ExitGUI();
        }

        if (!string.IsNullOrEmpty(lastCreatedLevel) && GUILayout.Button("Open " + System.IO.Path.GetFileNameWithoutExtension(lastCreatedLevel)))
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(lastCreatedLevel);
            GUIUtility.ExitGUI();
        }
    }

    private void CreateLevel()
    {
        string path = SandboxScene.CreateLevel(newLevelName);
        if (path == null) return;

        lastCreatedLevel = path;
        ShowNotification(new GUIContent("Created " + newLevelName));
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)); // shows it in the Project window
        newLevelName = LevelNames.FindFree();
        GUI.FocusControl(null); // otherwise the text field keeps showing the old name
    }
}
