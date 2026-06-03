using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI freedRobotsText;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Slider uploadProgressSlider;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject winPanel;

    private bool subscribedToGameManager;

    private void OnEnable()
    {
        PlayerInteraction.OnTargetChanged += HandleTargetChanged;
        PlayerInteraction.OnUploadProgressChanged += HandleUploadProgressChanged;
        PlayerInteraction.OnMessageChanged += HandleMessageChanged;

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
        GameManager.Instance.OnExitUnlocked += HandleExitUnlocked;
        GameManager.Instance.OnGameOver += HandleGameOver;
    }

    private void OnDisable()
    {
        PlayerInteraction.OnTargetChanged -= HandleTargetChanged;
        PlayerInteraction.OnUploadProgressChanged -= HandleUploadProgressChanged;
        PlayerInteraction.OnMessageChanged -= HandleMessageChanged;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRobotCountChanged -= HandleRobotCountChanged;
            GameManager.Instance.OnExitUnlocked -= HandleExitUnlocked;
            GameManager.Instance.OnGameOver -= HandleGameOver;
        }

        subscribedToGameManager = false;
    }

    private void HandleRobotCountChanged(int freed, int total)
    {
        if (freedRobotsText != null)
        {
            freedRobotsText.text = $"Robots freed {freed}/{total}";
        }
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
        HandleMessageChanged(playerWon ? "Escape successful." : "Caught by security.");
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
