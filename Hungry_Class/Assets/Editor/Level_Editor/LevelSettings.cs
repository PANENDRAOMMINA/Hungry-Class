using System;
using System.Collections.Generic;
using UnityEngine;

/* Everything you can choose in the Level Editor window.
   The values here are the starting values of a new level. */

[Serializable]
public class LevelSettings
{
    public const int Max_Rows = 3;
    public const int Max_Students_Per_Row = 3;
    public const int Max_Foods = 5;

    // Goal
    public GameGoal goal = GameGoal.FillToFull;

    // Students
    public int rows = 1;
    public int studentsPerRow = 2;
    public float minStartEnergy = 30f;
    public float maxStartEnergy = 60f;
    public float energyLostPerSecond = 2f;

    // Food stall
    public List<FoodChoice> foods = new List<FoodChoice>();

    // Teacher
    public bool toAndFro = false; // false = full shape (A B C, A B C), true = to and fro (A B C, B A)
    public float walkSpeed = 2f;
    public float waitTime = 2f;
    public bool extendedView = true;
    public float normalAngle = 60f;
    public float extendedAngle = 90f;
    public float viewDistance = 7f;

    // Timer
    public int roundSeconds = 45;

    public int StudentCount
    {
        get { return rows * studentsPerRow; }
    }
}

[Serializable]
public class FoodChoice
{
    public GameObject prefab; // must have a Food_Item script
    public int amount = 5;
}
