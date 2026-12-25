using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    public static MenuManager instance;
    // Start is called before the first frame update
    public GameObject settingCanvas;
    
    private void Awake()
    {
        instance = this;
        Time.timeScale = 1f; // the last scene may have left the game frozen (paused, won or lost)
    }

    public void play()
    {
        AudioManager.PlayClick();
        SceneManager.LoadScene("Game");
    }

    public void exit()
    {
        AudioManager.PlayClick();
        Application.Quit();
    }

    public void Menu()
    {
        AudioManager.PlayClick();
        SceneManager.LoadScene("MenuScene");
        
    }
    public void pause()
    {
        AudioManager.PlayClick();
        Time.timeScale = 0f;
        GameManager._instance.SetGameState(GameState.PAUSE);
        
    }

    public void Resume()
    {
        AudioManager.PlayClick();
        Time.timeScale = 1f;
        GameManager._instance.SetGameState(GameState.GAME_ON);
        
    }

    public void Restart()
    {
        AudioManager.PlayClick();

        if (LevelManager.Instance != null)
            LevelManager.Instance.RestartLevel(); // all levels are in one scene, so only the level starts again
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void SettingsEnable()
    {
        AudioManager.PlayClick();
        settingCanvas.SetActive(true);

    }
    
}
