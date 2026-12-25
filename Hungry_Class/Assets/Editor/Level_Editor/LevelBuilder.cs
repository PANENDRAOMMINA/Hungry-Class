using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/* Does the work for the Level Editor window (the Sandbox uses parts of it too):

   - CreateLevel  copies the template level to a new scene and applies the settings.
   - ReadLevel    reads the settings from the open level.
   - ApplyLevel   changes the open level to match the settings. */

public static class LevelBuilder
{
    public const string Template_Path = "Assets/Scenes/Sandbox(Programming).unity";
    public const string Levels_Folder = "Assets/Scenes/Levels";
    public const string Student_Prefab_Path = "Assets/Prefabs/human (1).prefab";

    // Classroom layout (x = left/right, z = front/back, the food stall is at the front)
    public const float Student_Height = 2.61f;
    private const float Space_Between_Students = 3.8f;
    private const float Space_Between_Rows = 4.2f;
    private const float Class_Centre_Z = 2.5f;

    // The teacher's route goes around the desks
    private const float Route_Front_Z = -5.5f;
    private const float Route_Min_Back_Z = 7.9f;
    private const float Route_Min_Side_X = 4.3f;
    private const float Student_To_Route_Side = 2.2f;
    private const float Student_To_Route_Back = 1.8f;

    // ---------- Creating ----------

    public static string GetLevelPath(string levelName)
    {
        return Levels_Folder + "/" + levelName + ".unity";
    }

    public static void CreateLevel(string levelName, LevelSettings settings)
    {
        if (!AssetDatabase.IsValidFolder(Levels_Folder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Levels");

        string path = GetLevelPath(levelName);
        if (!AssetDatabase.CopyAsset(Template_Path, path))
        {
            Debug.LogError("Could not create the level at " + path);
            return;
        }

        EditorSceneManager.OpenScene(path);
        ApplyLevel(settings, true);
        AddToBuildList(path);
        Debug.Log("Created level: " + path);
    }

    // Unity can only load scenes that are in the build list
    public static void AddToBuildList(string path)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(scene => scene.path == path)) return;

        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ---------- Finding things in the open level ----------

    // A scene is a level if it has a game manager, a food stall and a teacher
    public static bool IsLevelOpen()
    {
        return Object.FindFirstObjectByType<GameManager>() != null
            && Object.FindFirstObjectByType<Stall>() != null
            && FindTeacher() != null;
    }

    public static bool IsTemplateOpen()
    {
        return SceneManager.GetActiveScene().path == Template_Path;
    }

    public static Patrol_Script FindTeacher()
    {
        // finds only active objects, so the old switched off TeacherMain is ignored
        return Object.FindFirstObjectByType<Patrol_Script>();
    }

    public static Human[] FindStudents()
    {
        return Object.FindObjectsByType<Human>(FindObjectsSortMode.None);
    }

    // ---------- Reading ----------

    public static LevelSettings ReadLevel()
    {
        LevelSettings settings = new LevelSettings();

        Human[] students = FindStudents();
        if (students.Length > 0)
        {
            // students with about the same z position are in the same row
            int rows = students.Select(student => Mathf.RoundToInt(student.transform.position.z / 2)).Distinct().Count();
            settings.rows = Mathf.Clamp(rows, 1, LevelSettings.Max_Rows);
            settings.studentsPerRow = Mathf.Clamp(Mathf.CeilToInt((float)students.Length / rows), 1, LevelSettings.Max_Students_Per_Row);

            List<SerializedObject> data = students.Select(student => new SerializedObject(student)).ToList();
            settings.minStartEnergy = data.Min(student => student.FindProperty("minStartEnergy").floatValue);
            settings.maxStartEnergy = data.Max(student => student.FindProperty("maxStartEnergy").floatValue);
            settings.energyLostPerSecond = data[0].FindProperty("energyLostPerSecond").floatValue;
        }

        foreach (Food_Item_Spawn food in Object.FindFirstObjectByType<Stall>().Food_Item_Spawn)
            settings.foods.Add(new FoodChoice { prefab = food.Food_Item, amount = food.Number_of_Fooditems });

        SerializedObject teacher = new SerializedObject(FindTeacher());
        settings.toAndFro = teacher.FindProperty("to_and_fro").boolValue;
        settings.walkSpeed = teacher.FindProperty("walk_speed").floatValue;
        settings.waitTime = teacher.FindProperty("wait_time").floatValue;
        settings.extendedView = teacher.FindProperty("extended_view").boolValue;
        settings.normalAngle = teacher.FindProperty("normal_angle").floatValue;
        settings.extendedAngle = teacher.FindProperty("extended_angle").floatValue;

        SerializedObject cone = new SerializedObject(FindTeacher().GetComponentInChildren<Vision_Cone>());
        settings.viewDistance = cone.FindProperty("view_distance").floatValue;

        SerializedObject gameManager = new SerializedObject(Object.FindFirstObjectByType<GameManager>());
        settings.roundSeconds = gameManager.FindProperty("totalTime").intValue;
        settings.goal = (GameGoal)gameManager.FindProperty("goal").enumValueIndex;

        return settings;
    }

    // ---------- Applying ----------

    // placeStudents: true puts all students and the teacher's route in place again.
    //                false keeps them where they are, so things you moved by hand stay there.
    public static void ApplyLevel(LevelSettings settings, bool placeStudents)
    {
        if (placeStudents)
        {
            PlaceStudents(settings);
            PlaceTeacherRoute(settings);
        }

        ApplyStudentEnergy(settings);
        ApplyFoods(settings);
        ApplyTeacher(settings);
        ApplyGoalAndTimer(settings);

        Scene level = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(level);
        EditorSceneManager.SaveScene(level);
    }

    private static void PlaceStudents(LevelSettings settings)
    {
        foreach (Human student in FindStudents())
            Object.DestroyImmediate(student.gameObject);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Student_Prefab_Path);

        for (int row = 0; row < settings.rows; row++)
        {
            for (int column = 0; column < settings.studentsPerRow; column++)
            {
                GameObject student = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                student.name = "Student row " + (row + 1) + " seat " + (column + 1);

                float x = CentredPosition(column, settings.studentsPerRow, Space_Between_Students);
                float z = Class_Centre_Z + CentredPosition(row, settings.rows, Space_Between_Rows);
                student.transform.position = new Vector3(x, Student_Height, z);

                student.GetComponentInChildren<Canvas>().worldCamera = Camera.main;
            }
        }
    }

    // Spreads items evenly around 0. For example 3 items with space 2 are at -2, 0 and 2.
    private static float CentredPosition(int index, int count, float space)
    {
        return (index - (count - 1) / 2f) * space;
    }

    private static void PlaceTeacherRoute(LevelSettings settings)
    {
        float outerStudentX = CentredPosition(settings.studentsPerRow - 1, settings.studentsPerRow, Space_Between_Students);
        float backStudentZ = Class_Centre_Z + CentredPosition(settings.rows - 1, settings.rows, Space_Between_Rows);

        float side = Mathf.Max(Route_Min_Side_X, outerStudentX + Student_To_Route_Side);
        float back = Mathf.Max(Route_Min_Back_Z, backStudentZ + Student_To_Route_Back);
        float front = Route_Front_Z;

        List<Vector2> route = new List<Vector2>(); // x and z of each stop, in walking order
        bool bigClass = settings.rows > 1;         // also stop halfway, or the middle students are never seen

        route.Add(new Vector2(side, front));
        route.Add(new Vector2(-side, front));
        if (bigClass) route.Add(new Vector2(-side, Class_Centre_Z));
        route.Add(new Vector2(-side, back));
        route.Add(new Vector2(side, back));
        if (bigClass) route.Add(new Vector2(side, Class_Centre_Z));

        SetPatrolPoints(route);
    }

    private static void SetPatrolPoints(List<Vector2> route)
    {
        Patrol_Script teacher = FindTeacher();
        List<GameObject> points = teacher.patrol_points.ToList();

        while (points.Count < route.Count)
            points.Add(Object.Instantiate(points[0], points[0].transform.parent));

        while (points.Count > route.Count)
        {
            Object.DestroyImmediate(points[points.Count - 1]);
            points.RemoveAt(points.Count - 1);
        }

        for (int i = 0; i < route.Count; i++)
        {
            points[i].name = "Patrol Point-" + (i + 1);
            float height = points[i].transform.position.y;
            points[i].transform.position = new Vector3(route[i].x, height, route[i].y);
        }

        teacher.patrol_points = points.ToArray();
        EditorUtility.SetDirty(teacher);
    }

    // These four change one part of the level each. They can be undone with Ctrl+Z.

    public static void ApplyStudentEnergy(LevelSettings settings)
    {
        foreach (Human human in FindStudents())
        {
            SerializedObject student = new SerializedObject(human);
            student.FindProperty("minStartEnergy").floatValue = settings.minStartEnergy;
            student.FindProperty("maxStartEnergy").floatValue = settings.maxStartEnergy;
            student.FindProperty("energyLostPerSecond").floatValue = settings.energyLostPerSecond;
            student.ApplyModifiedProperties();
        }
    }

    public static void ApplyFoods(LevelSettings settings)
    {
        Stall stall = Object.FindFirstObjectByType<Stall>();
        Undo.RecordObject(stall, "Change foods");
        stall.Food_Item_Spawn = new Food_Item_Spawn[settings.foods.Count];

        for (int i = 0; i < settings.foods.Count; i++)
        {
            stall.Food_Item_Spawn[i] = new Food_Item_Spawn
            {
                Food_Item = settings.foods[i].prefab,
                Number_of_Fooditems = settings.foods[i].amount,
                Basket_Position_Left = Stall.FindFoodX(i, settings.foods.Count)
            };
        }

        EditorUtility.SetDirty(stall);
    }

    public static void ApplyTeacher(LevelSettings settings)
    {
        SerializedObject teacher = new SerializedObject(FindTeacher());
        teacher.FindProperty("to_and_fro").boolValue = settings.toAndFro;
        teacher.FindProperty("walk_speed").floatValue = settings.walkSpeed;
        teacher.FindProperty("wait_time").floatValue = settings.waitTime;
        teacher.FindProperty("extended_view").boolValue = settings.extendedView;
        teacher.FindProperty("normal_angle").floatValue = settings.normalAngle;
        teacher.FindProperty("extended_angle").floatValue = settings.extendedAngle;
        teacher.ApplyModifiedProperties();

        SerializedObject cone = new SerializedObject(FindTeacher().GetComponentInChildren<Vision_Cone>());
        cone.FindProperty("view_distance").floatValue = settings.viewDistance;
        cone.ApplyModifiedProperties();
    }

    public static void ApplyGoalAndTimer(LevelSettings settings)
    {
        SerializedObject gameManager = new SerializedObject(Object.FindFirstObjectByType<GameManager>());
        gameManager.FindProperty("totalTime").intValue = settings.roundSeconds;
        gameManager.FindProperty("goal").enumValueIndex = (int)settings.goal;
        gameManager.ApplyModifiedProperties();
    }
}
