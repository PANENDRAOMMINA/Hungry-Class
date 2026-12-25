using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/* Moves levels between the sandbox scene and the level files in Assets/Levels.

   - Open: puts a level file into the sandbox, so you can change it.
   - Save: writes the sandbox to a level file. */

public static class LevelFiles
{
    public const string Folder = "Assets/Levels";
    private const string List_Path = Folder + "/Level_List.asset";

    // All levels of the game, in playing order
    public static LevelList FindList()
    {
        LevelList list = AssetDatabase.LoadAssetAtPath<LevelList>(List_Path);
        if (list != null) return list;

        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Levels");
        list = ScriptableObject.CreateInstance<LevelList>();
        AssetDatabase.CreateAsset(list, List_Path);
        return list;
    }

    // Adds an empty level at the end of the game
    public static LevelData AddLevel()
    {
        LevelList list = FindList();
        LevelData level = ScriptableObject.CreateInstance<LevelData>();

        string path = Folder + "/Level_" + (list.levels.Count + 1).ToString("00") + ".asset";
        AssetDatabase.CreateAsset(level, AssetDatabase.GenerateUniqueAssetPath(path));

        list.levels.Add(level);
        EditorUtility.SetDirty(list);
        return level;
    }

    // ---------- Sandbox to file ----------

    public static void Save(LevelData level)
    {
        Undo.RecordObject(level, "Save level");
        LevelSettings settings = LevelBuilder.ReadLevel();
        CopySettings(settings, level);

        level.students = LevelBuilder.FindStudents().Select(ReadStudent).ToList();
        level.patrolStops = SandboxScene.FindPatrolPoints().Select(point => new PatrolStop
        {
            position = SandboxScene.FlatPosition(point),
            waitSeconds = SandboxScene.FindWaitTime(point)
        }).ToList();

        SaveToDisk(level);
    }

    private static StudentInfo ReadStudent(Human human)
    {
        SerializedObject student = new SerializedObject(human);
        return new StudentInfo
        {
            position = SandboxScene.FlatPosition(human.transform),
            minStartEnergy = student.FindProperty("minStartEnergy").floatValue,
            maxStartEnergy = student.FindProperty("maxStartEnergy").floatValue
        };
    }

    // Copies everything except the students and the patrol stops
    public static void CopySettings(LevelSettings settings, LevelData level)
    {
        level.goal = settings.goal;
        level.roundSeconds = settings.roundSeconds;
        level.energyLostPerSecond = settings.energyLostPerSecond;
        level.foods = settings.foods.Select(food => new FoodInfo { prefab = food.prefab, amount = food.amount }).ToList();
        level.toAndFro = settings.toAndFro;
        level.walkSpeed = settings.walkSpeed;
        level.extendedView = settings.extendedView;
        level.normalAngle = settings.normalAngle;
        level.extendedAngle = settings.extendedAngle;
        level.viewDistance = settings.viewDistance;
    }

    public static void SaveToDisk(LevelData level)
    {
        EditorUtility.SetDirty(level);
        AssetDatabase.SaveAssets();
    }

    // ---------- File to sandbox ----------

    public static void Open(LevelData level)
    {
        Undo.SetCurrentGroupName("Open level");
        LevelSettings settings = ReadSettings(level);

        SandboxScene.RemoveAll();
        foreach (PatrolStop stop in level.patrolStops)
            SandboxScene.SetWaitTime(SandboxScene.AddPatrolPoint(stop.position), stop.waitSeconds);
        foreach (StudentInfo info in level.students)
            SandboxScene.SetStartEnergy(SandboxScene.AddStudent(info.position), info.minStartEnergy, info.maxStartEnergy);

        SandboxScene.SetForAllStudents("energyLostPerSecond", level.energyLostPerSecond);
        LevelBuilder.ApplyFoods(settings);
        LevelBuilder.ApplyTeacher(settings);
        LevelBuilder.ApplyGoalAndTimer(settings);
    }

    private static LevelSettings ReadSettings(LevelData level)
    {
        return new LevelSettings
        {
            goal = level.goal,
            roundSeconds = level.roundSeconds,
            energyLostPerSecond = level.energyLostPerSecond,
            foods = level.foods.Select(food => new FoodChoice { prefab = food.prefab, amount = food.amount }).ToList(),
            toAndFro = level.toAndFro,
            walkSpeed = level.walkSpeed,
            waitTime = level.patrolStops.Count > 0 ? level.patrolStops[0].waitSeconds : 2f,
            extendedView = level.extendedView,
            normalAngle = level.normalAngle,
            extendedAngle = level.extendedAngle,
            viewDistance = level.viewDistance
        };
    }
}
