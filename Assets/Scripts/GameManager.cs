using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.MLAgents.Policies; // for BehaviorType

public class GameManager : MonoBehaviour
{
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] Button restartButton;
    [SerializeField] float autoRestartDelay = 3f; // Seconds the end message stays up

    public static GameManager instance;

    private bool gameRunning = true;
    private bool gameCompleted = false; // Add this field

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    private void Start()
    {
        Time.timeScale = 1f; // Ensure time scale is normal
        restartButton.onClick.AddListener(RestartGame);
        gameRunning = true;
    }

    public void RestartGame()
    {
        StopAllCoroutines();
        SceneManager.LoadScene(0);
    }

    private IEnumerator RestartAfterDelay()
    {
        yield return new WaitForSeconds(autoRestartDelay);
        RestartGame();
    }

    public bool IsGameRunning()
    {
        return gameRunning && !gameCompleted;
    }

    public void GameOver()
    {
        gameRunning = false;
        WaveManager.instance.StopWaves();

        // The agent restarts at once; a human sees the Game Over panel first
        var agentBP = Object.FindFirstObjectByType<BrotatoAgent>()?.GetComponent<BehaviorParameters>();
        if (agentBP != null && agentBP.BehaviorType != BehaviorType.HeuristicOnly)
        {
            RestartGame();
        }
        else
        {
            if (gameOverPanel != null)
                gameOverPanel.SetActive(true);
            StartCoroutine(RestartAfterDelay());
        }
    }

    public void CompleteGame() // Add this method
    {
        gameCompleted = true;
        gameRunning = false;
        StartCoroutine(RestartAfterDelay());
    }

    public void StartGame()
    {
        // Resume game state after GameOver or episode reset
        gameCompleted = false;
        gameRunning = true;
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }
}
