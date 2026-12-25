using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/* Checks if a level can be won, by quickly playing it with numbers only.

   There is no teacher in this pretend round, so a real round is always harder.
   If even the fast player loses, the level needs to be easier. */

public static class LevelChecker
{
    public const float Fast_Player = 1f; // seconds the player needs to bring one food to a student
    public const float Slow_Player = 2f;

    private const float Step = 0.1f;           // seconds per step of the pretend round
    private const float Full_Energy = 100f;
    private const float Nearly_Starving = 20f; // students below this are fed first

    public struct Result
    {
        public bool canBeWon;
        public string message;
    }

    public struct Round
    {
        public bool won;
        public float seconds;  // how long the round lasted
        public string problem; // why it was lost
    }

    private class Student
    {
        public float energy;
        public float busySeconds;   // more than 0 while eating
        public float energyComing;  // added when the food is finished
        public bool satisfied;      // only with the goal "fill to full"
    }

    private class Tray
    {
        public float energy;
        public float eatingSeconds;
        public int amount;
        public float busySeconds;   // the next food appears when the last one is finished
    }

    // ---------- For the windows ----------

    // Spreads the starting energy evenly between the lowest and the highest value
    public static Result Check(LevelSettings settings, int studentCount)
    {
        List<float> energies = new List<float>();
        for (int i = 0; i < studentCount; i++)
            energies.Add(Mathf.Lerp(settings.minStartEnergy, settings.maxStartEnergy, (i + 0.5f) / studentCount));

        return Check(settings, energies);
    }

    public static Result Check(LevelSettings settings, List<float> startEnergies)
    {
        Round round = Play(settings, startEnergies, Fast_Player);

        if (!round.won)
        {
            string tips = " Try less energy lost per second, a higher starting energy, more food or a different time.";
            return new Result { canBeWon = false, message = "This level probably can't be won. " + round.problem + tips };
        }

        if (settings.goal == GameGoal.KeepAlive)
            return CheckKeepAlive(settings, startEnergies);

        string message = "This level can be won. A fast player needs about " + round.seconds.ToString("0")
            + " of the " + settings.roundSeconds + " seconds, without waiting for the teacher.";
        if (round.seconds > settings.roundSeconds * 0.7f)
            message += " That is tight, so expect a hard level.";

        return new Result { canBeWon = true, message = message };
    }

    private static Result CheckKeepAlive(LevelSettings settings, List<float> startEnergies)
    {
        // too easy when the player wins without doing anything
        float energyLost = settings.energyLostPerSecond * settings.roundSeconds;
        bool nobodyNeedsFood = startEnergies.All(energy => energy > energyLost);

        string message = nobodyNeedsFood
            ? "This level is won without feeding anyone. Try more time or more energy lost per second."
            : "This level can be won. A fast player keeps everyone alive, without waiting for the teacher.";
        return new Result { canBeWon = true, message = message };
    }

    // ---------- The pretend round ----------

    public static Round Play(LevelSettings settings, List<float> startEnergies, float secondsToFeed)
    {
        bool fillToFull = settings.goal == GameGoal.FillToFull;
        Student[] students = startEnergies.Select(energy => new Student { energy = energy }).ToArray();
        Tray[] trays = CreateTrays(settings);
        float playerBusySeconds = 0;

        for (float time = 0; time < settings.roundSeconds; time += Step)
        {
            foreach (Tray tray in trays) tray.busySeconds -= Step;
            foreach (Student student in students) UpdateStudent(student, settings.energyLostPerSecond, fillToFull);
            playerBusySeconds -= Step;

            if (students.All(student => student.satisfied))
                return new Round { won = true, seconds = time };

            if (students.Any(student => !student.satisfied && student.energy <= 0))
                return new Round { seconds = time, problem = "A student starves after about " + time.ToString("0") + " seconds, even with a fast player." };

            if (playerBusySeconds <= 0 && FeedSomeone(students, trays, secondsToFeed, fillToFull))
                playerBusySeconds = secondsToFeed;

            bool outOfFood = trays.All(tray => tray.amount == 0) && students.All(student => student.busySeconds <= 0);
            if (fillToFull && outOfFood)
                return new Round { seconds = time, problem = "The food runs out before every student is satisfied." };
        }

        if (fillToFull)
            return new Round { seconds = settings.roundSeconds, problem = "There is not enough time to satisfy every student." };

        return new Round { won = true, seconds = settings.roundSeconds };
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

    private static void UpdateStudent(Student student, float energyLostPerSecond, bool fillToFull)
    {
        if (student.satisfied) return;

        student.energy -= energyLostPerSecond * Step;
        if (student.busySeconds <= 0) return;

        student.busySeconds -= Step;
        if (student.busySeconds > 0) return;

        student.energy = Mathf.Min(student.energy + student.energyComing, Full_Energy);
        student.satisfied = fillToFull && student.energy >= Full_Energy;
    }

    private static bool FeedSomeone(Student[] students, Tray[] trays, float secondsToFeed, bool fillToFull)
    {
        Student[] waiting = students.Where(student => !student.satisfied && student.busySeconds <= 0).ToArray();
        Tray[] ready = trays.Where(tray => tray.amount > 0 && tray.busySeconds <= 0).ToArray();
        if (waiting.Length == 0 || ready.Length == 0) return false;

        Student weakest = waiting.OrderBy(student => student.energy).First();
        Student strongest = waiting.OrderBy(student => student.energy).Last();
        Tray food = ready.OrderByDescending(tray => tray.energy).First();
        Student chosen;

        if (fillToFull)
        {
            // save a starving student first, otherwise finish the student who is almost full
            chosen = weakest.energy < Nearly_Starving ? weakest : strongest;
        }
        else
        {
            // always feed the weakest, but don't waste food on a student who is nearly full
            chosen = weakest;
            if (chosen.energy + food.energy > Full_Energy) return false;
        }

        food.amount--;
        food.busySeconds = food.eatingSeconds + secondsToFeed;
        chosen.busySeconds = food.eatingSeconds + secondsToFeed;
        chosen.energyComing = food.energy;
        return true;
    }
}
