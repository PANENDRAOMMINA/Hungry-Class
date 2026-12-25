using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/* Makes 12 levels, from easy to hard.

   Every level gets a difficulty from 0 (level 1) to 1 (level 12). The students and the teacher follow from that.
   The food and the timer are then calculated by playing the level with numbers only (see LevelChecker),
   so every level can be won, even by a slow player.

   The same seed always gives the same levels. Another seed gives other levels. */

public static class LevelGenerator
{
    public const int Level_Count = 12;

    private const string Pizza_Path = "Assets/Prefabs/Food_Items/PIZZA.prefab";
    private const string Burger_Path = "Assets/Prefabs/Food_Items/BURGER.prefab";
    private const string Chocolate_Path = "Assets/Prefabs/Food_Items/CHOCOLATE.prefab";

    // Classroom layout (z = front/back, the food stall is at the front)
    private const float Class_Centre_Z = 2.6f;
    private const float Space_Between_Rows = 3.2f;
    private const float Column_X = 2.2f;             // left and right column
    private const float Column_X_With_Aisle = 3f;    // more space, so the teacher fits between them
    private const float Student_To_Side = 2.8f;      // from a student to the teacher's route
    private const float Student_To_Back = 1.6f;
    private const float Student_To_Front = 3f;
    private const float Furthest_Back = 9.95f;
    private const float Nearest_Front = -4.5f;       // far enough to look at the students from the front

    private const int Most_Foods = 90;

    private static System.Random random;

    // ---------- Difficulty ----------

    // Change these numbers to make the game easier or harder. The first value is for level 1, the second for level 12.
    private static void ChooseSettings(LevelSettings level, int number, float difficulty)
    {
        bool keepAlive = number == 4 || number == 7 || number == 10; // all other levels: fill to 100
        level.goal = keepAlive ? GameGoal.KeepAlive : GameGoal.FillToFull;

        level.minStartEnergy = Mathf.Lerp(60, 35, difficulty);
        level.maxStartEnergy = Mathf.Lerp(70, 60, difficulty);
        level.energyLostPerSecond = keepAlive ? Mathf.Lerp(1.5f, 2f, difficulty) : Mathf.Lerp(0.5f, 1f, difficulty);

        level.walkSpeed = Mathf.Lerp(1.5f, 2.5f, difficulty);
        level.viewDistance = Mathf.Lerp(7f, 8f, difficulty);
        level.normalAngle = 60f;
        level.extendedAngle = 90f;
        level.extendedView = number >= 5; // new in level 5: a wider view when the teacher stops
        level.waitTime = 2f;
    }

    private static int CountStudents(float difficulty)
    {
        return Mathf.RoundToInt(Mathf.Lerp(2, 9, difficulty));
    }

    // How much more food than needed: twice as much in level 1, a quarter more in level 12
    private static float FindSpareFood(float difficulty)
    {
        return Mathf.Lerp(2f, 1.25f, difficulty);
    }

    // How much more time than a fast player needs
    private static float FindSpareTime(float difficulty)
    {
        return Mathf.Lerp(3.5f, 2f, difficulty);
    }

    private static string[] ChooseFoods(int number)
    {
        if (number == 1) return new[] { Pizza_Path };
        if (number <= 4) return new[] { Pizza_Path, Burger_Path };
        return new[] { Pizza_Path, Burger_Path, Chocolate_Path };
    }

    // ---------- Generating ----------

    // Writes levels 1 to 12. Levels after 12 stay as they are.
    public static void GenerateAll(int seed)
    {
        LevelList list = LevelFiles.FindList();
        while (list.levels.Count < Level_Count) LevelFiles.AddLevel();

        for (int number = 1; number <= Level_Count; number++)
        {
            random = new System.Random(seed * 100 + number);
            Generate(list.levels[number - 1], number);
        }

        AssetDatabase.SaveAssets();
    }

    private static void Generate(LevelData level, int number)
    {
        float difficulty = (number - 1f) / (Level_Count - 1f);

        LevelSettings settings = new LevelSettings();
        ChooseSettings(settings, number, difficulty);

        bool aisle = number >= 9; // new in level 9: the teacher also walks between the students
        List<Vector2> places = PlaceStudents(CountStudents(difficulty), aisle);
        List<float> energies = places.Select(place => (float)random.Next((int)settings.minStartEnergy, (int)settings.maxStartEnergy + 1)).ToList();

        ChooseTime(settings, difficulty);
        ChooseFoodAmounts(settings, energies, ChooseFoods(number), FindSpareFood(difficulty));
        if (settings.goal == GameGoal.FillToFull) CalculateTimer(settings, energies, FindSpareTime(difficulty));

        List<PatrolStop> route = ChooseRoute(settings, number, places);

        Undo.RecordObject(level, "Generate levels");
        LevelFiles.CopySettings(settings, level);
        level.patrolStops = route;
        level.students = places.Select((place, i) => new StudentInfo
        {
            position = place,
            minStartEnergy = energies[i],
            maxStartEnergy = energies[i]
        }).ToList();
        EditorUtility.SetDirty(level);
    }

    // Two columns. With an odd number, the last student sits alone at the front.
    private static List<Vector2> PlaceStudents(int count, bool aisle)
    {
        float columnX = aisle ? Column_X_With_Aisle : Column_X;
        int rows = (count + 1) / 2;
        List<Vector2> places = new List<Vector2>();

        for (int i = 0; i < count; i++)
        {
            int row = i / 2; // row 0 is at the back
            float z = Class_Centre_Z + ((rows - 1) / 2f - row) * Space_Between_Rows;

            bool sitsAlone = i == count - 1 && count % 2 == 1;
            float x = i % 2 == 0 ? -columnX : columnX;
            places.Add(new Vector2(sitsAlone ? 0 : x, z));
        }

        return places;
    }

    // ---------- Food and time ----------

    private static void ChooseTime(LevelSettings settings, float difficulty)
    {
        settings.roundSeconds = settings.goal == GameGoal.KeepAlive
            ? RoundToFive(Mathf.Lerp(30, 60, difficulty))
            : 300; // plenty for now, CalculateTimer chooses the real time
    }

    // Finds the least food a slow player can win with, and adds some spare food
    private static void ChooseFoodAmounts(LevelSettings settings, List<float> energies, string[] foodPaths, float spareFood)
    {
        while (true)
        {
            for (int total = foodPaths.Length; total <= Most_Foods; total++)
            {
                settings.foods = DivideFoods(total, foodPaths);
                if (!LevelChecker.Play(settings, energies, LevelChecker.Slow_Player).won) continue;

                settings.foods = DivideFoods(Mathf.CeilToInt(total * spareFood), foodPaths);
                return;
            }

            // too hard, even with a lot of food: make the students less hungry and try again
            settings.energyLostPerSecond *= 0.9f;
        }
    }

    // For example 8 foods of 3 kinds: 3, 3 and 2
    private static List<FoodChoice> DivideFoods(int total, string[] foodPaths)
    {
        return foodPaths.Select((path, i) => new FoodChoice
        {
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
            amount = total / foodPaths.Length + (i < total % foodPaths.Length ? 1 : 0)
        }).ToList();
    }

    private static void CalculateTimer(LevelSettings settings, List<float> energies, float spareTime)
    {
        float fast = LevelChecker.Play(settings, energies, LevelChecker.Fast_Player).seconds;
        float slow = LevelChecker.Play(settings, energies, LevelChecker.Slow_Player).seconds;
        settings.roundSeconds = RoundToFive(Mathf.Max(fast * spareTime, slow * 1.15f));
    }

    private static int RoundToFive(float seconds)
    {
        return Mathf.CeilToInt(seconds / 5) * 5;
    }

    // ---------- Teacher ----------

    private static List<PatrolStop> ChooseRoute(LevelSettings settings, int number, List<Vector2> students)
    {
        float side = students.Max(student => student.x) + Student_To_Side;
        float back = Mathf.Min(students.Max(student => student.y) + Student_To_Back, Furthest_Back);
        float front = Mathf.Min(students.Min(student => student.y) - Student_To_Front, Nearest_Front);

        Vector2 frontRight = new Vector2(side, front);
        Vector2 frontLeft = new Vector2(-side, front);
        Vector2 backLeft = new Vector2(-side, back);
        Vector2 backRight = new Vector2(side, back);

        Vector2[] route;
        if (number == 1)
        {
            settings.toAndFro = true;
            route = new[] { frontRight, backRight }; // only one side of the class
        }
        else if (number == 2)
        {
            settings.toAndFro = true;
            route = new[] { frontRight, frontLeft, backLeft };
        }
        else if (number < 9)
        {
            route = new[] { frontRight, frontLeft, backLeft, backRight };
        }
        else if (number == 11)
        {
            // up one side, through the aisle, up the other side, and the same way back
            settings.toAndFro = true;
            route = new[] { frontRight, backRight, new Vector2(0, back), new Vector2(0, front), frontLeft, backLeft };
        }
        else
        {
            // around the class, with a walk into the aisle and out again
            Vector2 aisleEnd = new Vector2(0, FindAisleEnd(students));
            route = new[] { frontRight, frontLeft, backLeft, new Vector2(-0.7f, back), aisleEnd, new Vector2(0.7f, back), backRight };
        }

        // sometimes start on the other side
        bool mirror = random.Next(2) == 0;
        bool mixedWaits = number >= 7; // new in level 7: a different waiting time at every stop

        return route.Select(position => new PatrolStop
        {
            position = mirror ? new Vector2(-position.x, position.y) : position,
            waitSeconds = mixedWaits ? random.Next(2, 7) / 2f : settings.waitTime // 1 to 3 seconds, in steps of a half
        }).ToList();
    }

    // The aisle ends before the student who sits alone at the front
    private static float FindAisleEnd(List<Vector2> students)
    {
        Vector2 last = students[students.Count - 1];
        bool sitsAlone = last.x == 0;
        return sitsAlone ? last.y + 1.4f : last.y - 0.5f;
    }
}
