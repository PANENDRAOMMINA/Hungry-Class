using System.Linq;
using UnityEngine;

/* Checks if a level can be won, by quickly playing it with numbers only.

   The pretend player is fast and there is no teacher, so a real round is always harder.
   If even this player loses, the level needs to be easier. */

public static class LevelChecker
{
    private const float Step = 0.1f;           // seconds per step of the pretend round
    private const float Seconds_To_Feed = 1f;  // time the player needs to bring one food to a student
    private const float Full_Energy = 100f;
    private const float Nearly_Starving = 20f; // students below this are fed first

    public struct Result
    {
        public bool canBeWon;
        public string message;
    }

    private class Student
    {
        public float energy;
        public float busySeconds;   // more than 0 while eating
        public float energyComing;  // added when the food is finished
        public bool satisfied;
    }

    private class Tray
    {
        public float energy;
        public float eatingSeconds;
        public int amount;
        public float busySeconds;   // the next food appears when the last one is finished
    }

    public static Result Check(LevelSettings settings, int studentCount)
    {
        Student[] students = CreateStudents(settings, studentCount);
        Tray[] trays = CreateTrays(settings);
        float playerBusySeconds = 0;

        for (float time = 0; time < settings.roundSeconds; time += Step)
        {
            foreach (Tray tray in trays) tray.busySeconds -= Step;
            foreach (Student student in students) UpdateStudent(student, settings.energyLostPerSecond);
            playerBusySeconds -= Step;

            if (students.All(student => student.satisfied))
                return Win(time, settings.roundSeconds);

            if (students.Any(student => !student.satisfied && student.energy <= 0))
                return Lose("A student starves after about " + time.ToString("0") + " seconds, even with a fast player.");

            if (playerBusySeconds <= 0 && FeedSomeone(students, trays))
                playerBusySeconds = Seconds_To_Feed;

            bool outOfFood = trays.All(tray => tray.amount == 0) && students.All(student => student.busySeconds <= 0);
            if (outOfFood)
                return Lose("The food runs out before every student is satisfied.");
        }

        return Lose("There is not enough time to satisfy every student.");
    }

    private static Student[] CreateStudents(LevelSettings settings, int studentCount)
    {
        Student[] students = new Student[studentCount];

        for (int i = 0; i < students.Length; i++)
        {
            // spread the starting energy evenly between the lowest and the highest value
            float position = (i + 0.5f) / students.Length;
            students[i] = new Student { energy = Mathf.Lerp(settings.minStartEnergy, settings.maxStartEnergy, position) };
        }

        return students;
    }

    private static Tray[] CreateTrays(LevelSettings settings)
    {
        return settings.foods
            .Where(food => food.prefab != null)
            .Select(food =>
            {
                Food_Item item = food.prefab.GetComponent<Food_Item>();
                return new Tray { energy = item.Energy, eatingSeconds = item.Eating_Time, amount = food.amount };
            })
            .ToArray();
    }

    private static void UpdateStudent(Student student, float energyLostPerSecond)
    {
        if (student.satisfied) return;

        student.energy -= energyLostPerSecond * Step;
        if (student.busySeconds <= 0) return;

        student.busySeconds -= Step;
        if (student.busySeconds > 0) return;

        student.energy += student.energyComing;
        student.satisfied = student.energy >= Full_Energy;
    }

    private static bool FeedSomeone(Student[] students, Tray[] trays)
    {
        Student[] waiting = students.Where(student => !student.satisfied && student.busySeconds <= 0).ToArray();
        Tray[] ready = trays.Where(tray => tray.amount > 0 && tray.busySeconds <= 0).ToArray();
        if (waiting.Length == 0 || ready.Length == 0) return false;

        // save a starving student first, otherwise finish the student who is almost full
        Student weakest = waiting.OrderBy(student => student.energy).First();
        Student strongest = waiting.OrderBy(student => student.energy).Last();
        Student chosen = weakest.energy < Nearly_Starving ? weakest : strongest;

        Tray food = ready.OrderByDescending(tray => tray.energy).First();
        food.amount--;
        food.busySeconds = food.eatingSeconds + Seconds_To_Feed;
        chosen.busySeconds = food.eatingSeconds + Seconds_To_Feed;
        chosen.energyComing = food.energy;
        return true;
    }

    private static Result Win(float time, int roundSeconds)
    {
        string message = "This level can be won. A fast player needs about " + time.ToString("0")
            + " of the " + roundSeconds + " seconds, without waiting for the teacher.";

        if (time > roundSeconds * 0.7f)
            message += " That is tight, so expect a hard level.";

        return new Result { canBeWon = true, message = message };
    }

    private static Result Lose(string reason)
    {
        string tips = " Try less energy lost per second, a higher starting energy, more food or more time.";
        return new Result { canBeWon = false, message = "This level probably can't be won. " + reason + tips };
    }
}
