using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/* Runs all levels in one scene (the Game scene).

   ShowLevel puts the objects of the last level away and builds the next one with them (see ObjectPool).
   After a win the next level starts by itself. After the last level the player goes to the menu. */

public class LevelManager : MonoBehaviour
{
    [Header("Levels")]
    [SerializeField] private LevelList levelList;
    [SerializeField] private int firstLevel = 1; // change this to test a later level
    [SerializeField] private float secondsBeforeNextLevel = 2.5f; // how long the win screen is shown

    [Header("Prefabs")]
    [SerializeField] private GameObject studentPrefab;
    [SerializeField] private GameObject patrolPointPrefab;

    [Header("Things in the scene")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Stall stall;
    [SerializeField] private Patrol_Script teacher;
    [SerializeField] private TapToFeed tapToFeed;
    [SerializeField] private TMP_Text winText;

    public static LevelManager Instance { get; private set; } // null in scenes with only one level

    public int LevelNumber { get; private set; } // 1 is the first level

    private const float Student_Height = 2.61f;
    private const float Patrol_Point_Height = 1.93f;

    private ObjectPool pool;

    private bool IsLastLevel
    {
        get { return LevelNumber >= levelList.levels.Count; }
    }

    private void Awake()
    {
        Instance = this;
        pool = new ObjectPool(transform);
    }

    private void OnEnable()
    {
        GameManager.OnGameStateChanged += OnGameStateChanged;
    }

    private void OnDisable()
    {
        GameManager.OnGameStateChanged -= OnGameStateChanged;
    }

    private void Start()
    {
        ShowLevel(Mathf.Clamp(firstLevel, 1, levelList.levels.Count));
    }

    public void RestartLevel()
    {
        ShowLevel(LevelNumber);
    }

    // ---------- After a win ----------

    private void OnGameStateChanged(GameState state)
    {
        if (state != GameState.GAME_WIN) return;

        winText.text = IsLastLevel ? "ALL LEVELS\nCOMPLETE!" : "LEVEL " + LevelNumber + "\nCOMPLETE!";
        StartCoroutine(GoOn());
    }

    private IEnumerator GoOn()
    {
        yield return new WaitForSecondsRealtime(secondsBeforeNextLevel); // Realtime, because the game is frozen now

        if (IsLastLevel)
            SceneManager.LoadScene("MenuScene");
        else
            ShowLevel(LevelNumber + 1);
    }

    // ---------- Building a level ----------

    private void ShowLevel(int number)
    {
        LevelNumber = number;
        LevelData level = levelList.levels[number - 1];

        tapToFeed.PutFoodBack();
        pool.ReturnAll();

        PlaceStudents(level);
        PlaceFoods(level);
        PlaceTeacher(level); // after the students, because the teacher looks at the middle of the class
        gameManager.StartRound(level.goal, level.roundSeconds, "Level " + number);
    }

    private void PlaceStudents(LevelData level)
    {
        foreach (StudentInfo info in level.students)
        {
            GameObject student = pool.Take(studentPrefab, OnFloor(info.position, Student_Height));
            student.GetComponentInChildren<Canvas>().worldCamera = Camera.main;
            student.GetComponent<Human>().Setup(info.minStartEnergy, info.maxStartEnergy, level.energyLostPerSecond);
            BenchObstacle.AddTo(student);
        }
    }

    private void PlaceFoods(LevelData level)
    {
        Food_Item_Spawn[] foods = new Food_Item_Spawn[level.foods.Count];

        for (int i = 0; i < foods.Length; i++)
        {
            foods[i] = new Food_Item_Spawn
            {
                Food_Item = level.foods[i].prefab,
                Number_of_Fooditems = level.foods[i].amount,
                Basket_Position_Left = Stall.FindFoodX(i, foods.Length)
            };
        }

        stall.ShowFoods(foods);
    }

    private void PlaceTeacher(LevelData level)
    {
        List<GameObject> points = new List<GameObject>();

        foreach (PatrolStop stop in level.patrolStops)
        {
            GameObject point = pool.Take(patrolPointPrefab, OnFloor(stop.position, Patrol_Point_Height));
            point.GetComponent<Patrol_Point>().wait_seconds = stop.waitSeconds;
            points.Add(point);
        }

        teacher.Setup(level, points.ToArray());
    }

    private static Vector3 OnFloor(Vector2 position, float height)
    {
        return new Vector3(position.x, height, position.y);
    }
}
