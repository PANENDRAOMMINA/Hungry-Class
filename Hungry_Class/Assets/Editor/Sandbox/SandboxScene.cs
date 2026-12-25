using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/* Finds, places and checks the things in the sandbox scene. LevelFiles saves them as a level.

   The students and patrol points are normal objects in the scene, so you can also
   move, copy and delete them like anything else in Unity.

   Used only inside the Unity editor. Nothing here becomes part of the game. */

[InitializeOnLoad]
public static class SandboxScene
{
    public const string Scene_Path = "Assets/Scenes/LevelSandbox.unity";
    public const float Floor_Height = 0.5f;

    // Limits
    public const int Max_Students = 12;
    public const int Max_Patrol_Points = 10;
    public const int Min_Patrol_Points = 2;

    // Where things can be placed (x = left/right, y = front/back)
    private static readonly Rect Student_Area = Rect.MinMaxRect(-5.6f, -4.5f, 5.6f, 9.5f);
    private static readonly Rect Patrol_Area = Rect.MinMaxRect(-6.2f, -7.5f, 6.2f, 10f);
    private static readonly Vector2 Space_Between_Students = new Vector2(3.3f, 3f);
    private static readonly Rect Bench_Shape = Rect.MinMaxRect(-1.8f, -2.7f, 1.8f, 0.9f); // around a student, with room to walk
    private const float Space_Between_Points = 1f;

    private const float Patrol_Point_Height = 1.93f;
    private const string Patrol_Points_Name = "Patrol_Points";

    static SandboxScene()
    {
        // keep the teacher's route up to date after every change, also after Delete, Ctrl+D or Ctrl+Z
        EditorApplication.hierarchyChanged += UpdateRoute;
        Undo.undoRedoPerformed += UpdateRoute;
        EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.ExitingEditMode) UpdateRoute();
        };
    }

    public static bool IsOpen()
    {
        return SceneManager.GetActiveScene().path == Scene_Path && LevelBuilder.IsLevelOpen();
    }

    // ---------- Finding ----------

    public static List<Transform> FindStudents()
    {
        return LevelBuilder.FindStudents().Select(student => student.transform).ToList();
    }

    // The patrol points in walking order: the order they have in the Hierarchy
    public static List<Transform> FindPatrolPoints()
    {
        GameObject parent = GameObject.Find(Patrol_Points_Name);
        return parent == null ? new List<Transform>() : parent.transform.Cast<Transform>().ToList();
    }

    public static Bounds FindBenchBounds(Transform student)
    {
        return new Bounds(student.position + BenchObstacle.Centre, BenchObstacle.Size);
    }

    public static Vector2 FlatPosition(Transform item)
    {
        return new Vector2(item.position.x, item.position.z);
    }

    // The middle of the class. The teacher looks there at every stop.
    public static Vector2 FindClassCentre()
    {
        List<Transform> students = FindStudents();
        if (students.Count == 0) return Vector2.zero;

        Vector2 total = Vector2.zero;
        foreach (Transform student in students) total += FlatPosition(student);
        return total / students.Count;
    }

    // ---------- Placing ----------

    public static Transform AddStudent(Vector2 position)
    {
        Human otherStudent = LevelBuilder.FindStudents().FirstOrDefault();

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LevelBuilder.Student_Prefab_Path);
        GameObject student = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        student.name = "Student";
        student.transform.position = new Vector3(position.x, LevelBuilder.Student_Height, position.y);
        student.GetComponentInChildren<Canvas>().worldCamera = Camera.main;

        BenchObstacle.AddTo(student);

        // a new student gets the same energy settings as the others
        if (otherStudent != null) CopyEnergy(otherStudent, student.GetComponent<Human>());

        Undo.RegisterCreatedObjectUndo(student, "Place student");
        return student.transform;
    }

    private static void CopyEnergy(Human from, Human to)
    {
        SerializedObject source = new SerializedObject(from);
        SerializedObject target = new SerializedObject(to);
        foreach (string setting in new[] { "minStartEnergy", "maxStartEnergy", "energyLostPerSecond" })
            target.FindProperty(setting).floatValue = source.FindProperty(setting).floatValue;
        target.ApplyModifiedPropertiesWithoutUndo();
    }

    public static Transform AddPatrolPoint(Vector2 position)
    {
        GameObject parent = GameObject.Find(Patrol_Points_Name);
        if (parent == null)
        {
            parent = new GameObject(Patrol_Points_Name);
            Undo.RegisterCreatedObjectUndo(parent, "Place patrol point");
        }

        GameObject point = new GameObject("Patrol Point");
        point.transform.SetParent(parent.transform);
        point.transform.position = new Vector3(position.x, Patrol_Point_Height, position.y);
        point.AddComponent<Patrol_Point>().wait_seconds = LevelBuilder.FindTeacher().wait_time;

        Undo.RegisterCreatedObjectUndo(point, "Place patrol point");
        UpdateRoute();
        return point.transform;
    }

    public static void MoveTo(Transform item, Vector2 position)
    {
        item.position = new Vector3(position.x, item.position.y, position.y);
    }

    public static void Remove(Transform item)
    {
        Undo.DestroyObjectImmediate(item.gameObject);
        UpdateRoute();
    }

    public static void RemoveAll()
    {
        foreach (Transform student in FindStudents()) Undo.DestroyObjectImmediate(student.gameObject);
        foreach (Transform point in FindPatrolPoints()) Undo.DestroyObjectImmediate(point.gameObject);
    }

    // Back to two students and a simple route. The other settings stay the same.
    public static void ClearClassroom()
    {
        foreach (Transform student in FindStudents().Skip(2)) Undo.DestroyObjectImmediate(student.gameObject);
        while (FindStudents().Count < 2) AddStudent(Vector2.zero);
        PutAt(FindStudents(), new Vector2(-2f, 3f), new Vector2(2f, 3f));

        foreach (Transform point in FindPatrolPoints().Skip(4)) Undo.DestroyObjectImmediate(point.gameObject);
        while (FindPatrolPoints().Count < 4) AddPatrolPoint(Vector2.zero);
        PutAt(FindPatrolPoints(), new Vector2(4.5f, -5f), new Vector2(-4.5f, -5f), new Vector2(-4.5f, 8f), new Vector2(4.5f, 8f));

        UpdateRoute();
    }

    private static void PutAt(List<Transform> items, params Vector2[] positions)
    {
        for (int i = 0; i < positions.Length; i++)
        {
            Undo.RecordObject(items[i], "Clear classroom");
            MoveTo(items[i], positions[i]);
        }
    }

    // ---------- Settings of one student or patrol point ----------

    public static void SetStartEnergy(Transform student, float min, float max)
    {
        SerializedObject data = new SerializedObject(student.GetComponent<Human>());
        data.FindProperty("minStartEnergy").floatValue = min;
        data.FindProperty("maxStartEnergy").floatValue = max;
        data.ApplyModifiedProperties();
    }

    public static Vector2 FindStartEnergy(Transform student) // x = lowest, y = highest
    {
        SerializedObject data = new SerializedObject(student.GetComponent<Human>());
        return new Vector2(data.FindProperty("minStartEnergy").floatValue, data.FindProperty("maxStartEnergy").floatValue);
    }

    public static void SetForAllStudents(string setting, float value)
    {
        foreach (Human student in LevelBuilder.FindStudents())
        {
            SerializedObject data = new SerializedObject(student);
            data.FindProperty(setting).floatValue = value;
            data.ApplyModifiedProperties();
        }
    }

    public static void SetWaitTime(Transform point, float seconds)
    {
        Patrol_Point stop = point.GetComponent<Patrol_Point>();
        if (stop == null) stop = Undo.AddComponent<Patrol_Point>(point.gameObject);

        Undo.RecordObject(stop, "Change waiting time");
        stop.wait_seconds = seconds;
        EditorUtility.SetDirty(stop);
    }

    public static float FindWaitTime(Transform point)
    {
        return point.TryGetComponent(out Patrol_Point stop) ? stop.wait_seconds : LevelBuilder.FindTeacher().wait_time;
    }

    // Gives the patrol points to the teacher, and puts the teacher at the first one
    public static void UpdateRoute()
    {
        if (EditorApplication.isPlaying || !IsOpen()) return;

        List<Transform> points = FindPatrolPoints();
        for (int i = 0; i < points.Count; i++)
        {
            string pointName = "Patrol Point-" + (i + 1);
            if (points[i].name != pointName) points[i].name = pointName;
        }

        Patrol_Script teacher = LevelBuilder.FindTeacher();
        GameObject[] route = points.Select(point => point.gameObject).ToArray();
        if (!route.SequenceEqual(teacher.patrol_points))
        {
            teacher.patrol_points = route;
            EditorUtility.SetDirty(teacher);
            EditorSceneManager.MarkSceneDirty(teacher.gameObject.scene);
        }

        if (points.Count > 0 && FlatPosition(teacher.transform) != FlatPosition(points[0]))
        {
            MoveTo(teacher.transform, FlatPosition(points[0]));
            EditorUtility.SetDirty(teacher.transform);
        }
    }

    // ---------- Checking ----------

    // Returns why a student can't be here, or null when the place is fine
    public static string FindStudentProblem(Vector2 position, Transform itemToIgnore)
    {
        if (!Student_Area.Contains(position)) return "Too close to a wall or the stall";

        foreach (Transform student in FindStudents())
        {
            Vector2 distance = position - FlatPosition(student);
            if (student != itemToIgnore && Mathf.Abs(distance.x) < Space_Between_Students.x && Mathf.Abs(distance.y) < Space_Between_Students.y)
                return "Too close to another student";
        }

        if (FindPatrolPoints().Any(point => Bench_Shape.Contains(FlatPosition(point) - position)))
            return "The teacher stops here, move the patrol point first";

        return null;
    }

    // Returns why a patrol point can't be here, or null when the place is fine
    public static string FindPatrolPointProblem(Vector2 position, Transform itemToIgnore)
    {
        if (!Patrol_Area.Contains(position)) return "Too close to a wall or the stall";

        if (FindStudents().Any(student => Bench_Shape.Contains(position - FlatPosition(student))))
            return "The teacher can't stand on a bench";

        if (FindPatrolPoints().Any(point => point != itemToIgnore && Vector2.Distance(position, FlatPosition(point)) < Space_Between_Points))
            return "Too close to another patrol point";

        return null;
    }

    // Returns the first mistake in the classroom, or null. Also finds things that were moved by hand to a bad place.
    public static string FindMistake()
    {
        List<Transform> students = FindStudents();
        List<Transform> points = FindPatrolPoints();

        if (students.Count == 0) return "Place at least one student.";
        if (points.Count < Min_Patrol_Points) return "The teacher needs at least " + Min_Patrol_Points + " patrol points.";

        foreach (Transform student in students)
        {
            string problem = FindStudentProblem(FlatPosition(student), student);
            if (problem != null) return "A student is in a bad place: " + problem + ".";
        }

        foreach (Transform point in points)
        {
            string problem = FindPatrolPointProblem(FlatPosition(point), point);
            if (problem != null) return point.name + " is in a bad place: " + problem + ".";
        }

        return null;
    }
}
