using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum GameState { GAME_ON, PAUSE, GAME_OVER, GAME_WIN }

/* Runs one round: the timer, the goal, and the pause, win and game over screens.

   There are two goals (see GameGoal):
   - Fill to full: win when every student is satisfied. Lose when the time is up.
   - Keep alive:   win when the time is up. */

public class GameManager : MonoBehaviour
{
    [Header("Goal")]
    [SerializeField] private GameGoal goal = GameGoal.FillToFull;

    [Header("Satisfied students")]
    [SerializeField] private Slider progressBar;            // fills up as the player gets closer to winning
    [SerializeField] private TMP_Text satisfiedCounterText; // shows for example "1 / 2 students"

    [Header("Timer")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private int totalTime; // length of the round in seconds

    [Header("Screens")]
    [SerializeField] private GameObject pauseCanvas;
    [SerializeField] private GameObject gameOverCanvas;
    [SerializeField] private GameObject gameWinCanvas;

    [Header("Start")]
    [SerializeField] private bool startByItself = true; // off in the Game scene, there LevelManager starts every round

    private GameState gameState = GameState.GAME_ON;

    private string roundName = ""; // for example "Level 3"
    private int timeLeft;
    private int totalStudents;
    private int satisfiedStudents;

    public static GameManager _instance;

    public delegate void GameStateHandler(GameState gameState);
    public static event GameStateHandler OnGameStateChanged;

    public GameGoal Goal
    {
        get { return goal; }
    }

    private bool RoundIsOver
    {
        get { return gameState == GameState.GAME_OVER || gameState == GameState.GAME_WIN; }
    }

    private void Awake()
    {
        _instance = this;
    }

    private void Start()
    {
        if (startByItself) StartRound(goal, totalTime, "");
    }

    // The students must be in the scene before this is called
    public void StartRound(GameGoal roundGoal, int seconds, string nameOfRound)
    {
        goal = roundGoal;
        totalTime = seconds;
        roundName = nameOfRound;
        satisfiedStudents = 0;

        // counts every active student in the level, so adding students needs no extra setup
        totalStudents = FindObjectsByType<Human>(FindObjectsSortMode.None).Length;

        gameState = GameState.GAME_ON;
        Time.timeScale = 1f;

        StopAllCoroutines(); // the timer of the last round
        StartCoroutine(CountDown());
        UpdateGoalUI();
    }

    private void Update()
    {
        pauseCanvas.SetActive(gameState == GameState.PAUSE);
        gameOverCanvas.SetActive(gameState == GameState.GAME_OVER);
        gameWinCanvas.SetActive(gameState == GameState.GAME_WIN);

        if (gameState != GameState.GAME_ON)
            Time.timeScale = 0f; // freezes the game
    }

    // Counts down once per second
    private IEnumerator CountDown()
    {
        timeLeft = totalTime;
        scoreText.text = timeLeft.ToString();

        while (timeLeft > 0)
        {
            yield return new WaitForSeconds(1); // stands still while the game is paused
            if (RoundIsOver) yield break;

            timeLeft--;
            scoreText.text = timeLeft.ToString();
            UpdateGoalUI();
        }

        Debug.Log("Time is up");
        SetGameState(goal == GameGoal.KeepAlive ? GameState.GAME_WIN : GameState.GAME_OVER);
    }

    public void SetGameState(GameState newState)
    {
        if (RoundIsOver) return; // a finished round can't change anymore, only StartRound begins a new one

        gameState = newState;
        OnGameStateChanged?.Invoke(newState);
    }

    // Called by a Human once, when its energy becomes full (only with the goal "fill to full")
    public void StudentSatisfied()
    {
        satisfiedStudents++;
        Debug.Log("Satisfied students: " + satisfiedStudents + " / " + totalStudents);
        UpdateGoalUI();

        // you win when every student is satisfied
        if (satisfiedStudents >= totalStudents)
            SetGameState(GameState.GAME_WIN);
    }

    private void UpdateGoalUI()
    {
        string goalText;

        if (goal == GameGoal.KeepAlive)
        {
            goalText = "Keep them fed!";
            progressBar.value = 1f - (float)timeLeft / totalTime;
        }
        else
        {
            goalText = satisfiedStudents + " / " + totalStudents + " students";
            progressBar.value = totalStudents > 0 ? (float)satisfiedStudents / totalStudents : 0;
        }

        satisfiedCounterText.text = roundName == "" ? goalText : roundName + ":  " + goalText;
    }
}
