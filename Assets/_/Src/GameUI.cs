using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI freedRobotsText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Slider uploadProgressSlider;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI gameOverTitleText;
    [SerializeField] private TextMeshProUGUI gameOverScoreText;
    [SerializeField] private GameObject winPanel;

    private bool subscribedToGameManager;

    private void OnEnable()
    {
        PlayerInteraction.OnTargetChanged += HandleTargetChanged;
        PlayerInteraction.OnUploadProgressChanged += HandleUploadProgressChanged;
        PlayerInteraction.OnMessageChanged += HandleMessageChanged;
        PlayerHealth.OnHealthChanged += HandleHealthChanged;

        TrySubscribeToGameManager();
    }

    private void Start()
    {
        TrySubscribeToGameManager();
        SetPanel(gameOverPanel, false);
        SetPanel(winPanel, false);
        SetUploadVisible(false);

        if (GameManager.Instance != null)
        {
            HandleRobotCountChanged(GameManager.Instance.FreedRobotCount, GameManager.Instance.TotalRobotCount);
            HandleScoreChanged(GameManager.Instance.Score);
            HandleTimerChanged(GameManager.Instance.TimeRemaining);
        }
    }

    private void TrySubscribeToGameManager()
    {
        if (subscribedToGameManager || GameManager.Instance == null)
        {
            return;
        }

        subscribedToGameManager = true;
        GameManager.Instance.OnRobotCountChanged += HandleRobotCountChanged;
        GameManager.Instance.OnScoreChanged += HandleScoreChanged;
        GameManager.Instance.OnTimerChanged += HandleTimerChanged;
        GameManager.Instance.OnExitUnlocked += HandleExitUnlocked;
        GameManager.Instance.OnGameOver += HandleGameOver;
    }

    private void OnDisable()
    {
        PlayerInteraction.OnTargetChanged -= HandleTargetChanged;
        PlayerInteraction.OnUploadProgressChanged -= HandleUploadProgressChanged;
        PlayerInteraction.OnMessageChanged -= HandleMessageChanged;
        PlayerHealth.OnHealthChanged -= HandleHealthChanged;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRobotCountChanged -= HandleRobotCountChanged;
            GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
            GameManager.Instance.OnTimerChanged -= HandleTimerChanged;
            GameManager.Instance.OnExitUnlocked -= HandleExitUnlocked;
            GameManager.Instance.OnGameOver -= HandleGameOver;
        }

        subscribedToGameManager = false;
    }

    private void HandleRobotCountChanged(int freed, int total)
    {
        if (freedRobotsText != null)
        {
            freedRobotsText.text = $"Robots rescued {freed}/{total}";
        }
    }

    private void HandleScoreChanged(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score {score}";
        }
    }

    private void HandleHealthChanged(float health01)
    {
        if (healthSlider != null)
        {
            healthSlider.value = health01;
        }
    }

    private void HandleTimerChanged(float secondsRemaining)
    {
        if (timerText == null)
        {
            return;
        }

        int seconds = Mathf.CeilToInt(secondsRemaining);
        int minutesPart = seconds / 60;
        int secondsPart = seconds % 60;
        timerText.text = $"{minutesPart:0}:{secondsPart:00}";
    }

    private void HandleTargetChanged(FreeableRobot target)
    {
        SetUploadVisible(target != null);
    }

    private void HandleUploadProgressChanged(float progress)
    {
        if (uploadProgressSlider != null)
        {
            uploadProgressSlider.value = progress;
        }
    }

    private void HandleMessageChanged(string message)
    {
        if (messageText != null)
        {
            messageText.text = message;
        }
    }

    private void HandleExitUnlocked()
    {
        HandleMessageChanged("All robots freed. Exit unlocked.");
    }

    private void HandleGameOver(bool playerWon)
    {
        SetUploadVisible(false);
        SetPanel(winPanel, playerWon);
        SetPanel(gameOverPanel, !playerWon);
        HandleMessageChanged(playerWon ? "Escape successful." : "Game over.");

        if (gameOverTitleText != null)
        {
            gameOverTitleText.text = playerWon ? "ESCAPED" : "GAME OVER";
        }

        if (gameOverScoreText != null && GameManager.Instance != null)
        {
            int score = GameManager.Instance.LastGameOverScore;
            int best = GameManager.Instance.LastGameOverBestScore;

            gameOverScoreText.text = GameManager.Instance.LastGameOverWasNewBest
                ? $"NEW BEST SCORE\n{score}"
                : $"Score {score}\nBest {best}";
        }
    }

    private void SetUploadVisible(bool visible)
    {
        if (uploadProgressSlider != null)
        {
            uploadProgressSlider.gameObject.SetActive(visible);
            uploadProgressSlider.value = 0f;
        }
    }

    private static void SetPanel(GameObject panel, bool visible)
    {
        if (panel != null)
        {
            panel.SetActive(visible);
        }
    }
}
