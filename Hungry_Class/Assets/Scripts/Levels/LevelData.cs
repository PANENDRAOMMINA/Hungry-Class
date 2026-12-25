using System;
using System.Collections.Generic;
using UnityEngine;

/* Everything that makes one level. Each level is a small file in Assets/Levels.

   The levels are not scenes. The Game scene reads one of these files and builds the level from it
   (see LevelManager). Positions are x (left/right) and y (front/back of the classroom). */

[CreateAssetMenu(menuName = "Hungry Class/Level")]
public class LevelData : ScriptableObject
{
    [Header("Goal")]
    public GameGoal goal = GameGoal.FillToFull;
    public int roundSeconds = 45;

    [Header("Students")]
    public List<StudentInfo> students = new List<StudentInfo>();
    public float energyLostPerSecond = 1f;

    [Header("Food stall")]
    public List<FoodInfo> foods = new List<FoodInfo>();

    [Header("Teacher")]
    public List<PatrolStop> patrolStops = new List<PatrolStop>(); // in walking order
    public bool toAndFro = false;
    public float walkSpeed = 2f;
    public bool extendedView = true;
    public float normalAngle = 60f;
    public float extendedAngle = 90f;
    public float viewDistance = 7f;
}

[Serializable]
public class StudentInfo
{
    public Vector2 position;

    // the student starts with a random energy between these two. Make them equal for an exact number.
    public float minStartEnergy = 50f;
    public float maxStartEnergy = 50f;
}

[Serializable]
public class FoodInfo
{
    public GameObject prefab; // must have a Food_Item script
    public int amount = 5;
}

[Serializable]
public class PatrolStop
{
    public Vector2 position;
    public float waitSeconds = 2f;
}
