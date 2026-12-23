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
    [SerializeField] private float totalTime;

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
        StartCoroutine(CountDown(1));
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

    IEnumerator CountDown(int time)
    {
        scoreText.text = totalTime.ToString();
        yield return new WaitForSecondsRealtime(time);
       
            if (gameState == GameState.GAME_ON)
            {
                if (totalTime == 0)
                    Debug.Log("You Lose");
                    scoreText.text = totalTime.ToString();
                
                    if (totalTime < 1)
                    {
                        SetGameState(GameState.GAME_OVER);
                    }
               totalTime--;
            }
        StartCoroutine(CountDown(1));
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

    

