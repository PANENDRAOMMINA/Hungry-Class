using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum GameState { GAME_ON, PAUSE, GAME_OVER, GAME_WIN }

public class GameManager : MonoBehaviour
{


    [Header("Satisfied students")]
    [SerializeField] private Slider progressBar;            // fills up as students are satisfied
    [SerializeField] private TMP_Text satisfiedCounterText; // shows for example "1 / 2 students"

    [Header("Timer")]

    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private int totalTime; // length of the round in seconds

    [Header("Screens")]
    [SerializeField] private GameObject pauseCanvas;
    [SerializeField] private GameObject gameOverCanvas;
    [SerializeField] private GameObject gameWinCanvas;



    private GameState gameState = GameState.GAME_ON;

    private int totalStudents;
    private int satisfiedStudents;

    public static GameManager _instance;

    public void Awake()
    {
        if (_instance == null)
            _instance = this;
        if (Time.timeScale == 0)
            Time.timeScale = 1f;
        StartCoroutine(CountDown());
    }

    private void Start()
    {
        // counts every active student in the level, so adding students needs no extra setup
        totalStudents = FindObjectsByType<Human>(FindObjectsSortMode.None).Length;
        UpdateSatisfiedUI();
    }

    public void Update()
    {
        switch (gameState)
        {
            case GameState.PAUSE:
                pauseCanvas.SetActive(true);
                Time.timeScale = 0f;
                break;
            case GameState.GAME_OVER:
                gameOverCanvas.SetActive(true);
                Time.timeScale = 0f;
                break;
            case GameState.GAME_WIN:
                gameWinCanvas.SetActive(true);
                Time.timeScale = 0f;
                break;

        }
        if (gameState == GameState.GAME_ON)
        {
            if (pauseCanvas.activeInHierarchy || gameOverCanvas.activeInHierarchy || gameWinCanvas.activeInHierarchy)
            {
                pauseCanvas.SetActive(false);
                gameOverCanvas.SetActive(false);
                gameWinCanvas.SetActive(false);
            }
        }

    }

    // Counts down once per second. Reaching 0 loses the game.
    IEnumerator CountDown()
    {
        int timeLeft = totalTime;
        scoreText.text = timeLeft.ToString();

        while (timeLeft > 0)
        {
            yield return new WaitForSeconds(1); // stands still while the game is paused

            bool roundIsOver = gameState == GameState.GAME_OVER || gameState == GameState.GAME_WIN;
            if (roundIsOver) yield break;

            timeLeft--;
            scoreText.text = timeLeft.ToString();
        }

        Debug.Log("Time is up");
        SetGameState(GameState.GAME_OVER);
    }

    public void SetGameState(GameState gameState)
    {
        _instance.gameState = gameState;

        if (OnGameStateChanged != null) // checks if the number of game states are more than one 
        {
            OnGameStateChanged(gameState);
        }
    }

    // Called by a Human once, when its energy becomes full
    public void StudentSatisfied()
    {
        satisfiedStudents++;
        Debug.Log("Satisfied students: " + satisfiedStudents + " / " + totalStudents);
        UpdateSatisfiedUI();

        // you win when every student is satisfied
        if (gameState == GameState.GAME_ON && satisfiedStudents >= totalStudents)
        {
            Debug.Log("You_Win");
            SetGameState(GameState.GAME_WIN);
        }
    }

    private void UpdateSatisfiedUI()
    {
        satisfiedCounterText.text = satisfiedStudents + " / " + totalStudents + " students";

        if (totalStudents > 0)
            progressBar.value = (float)satisfiedStudents / totalStudents;
    }

    public delegate void GameStateHandler(GameState gameState);
    public static event GameStateHandler OnGameStateChanged;
}

    

