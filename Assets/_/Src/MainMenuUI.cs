using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private string gameScenePath = "Assets/_/Scenes/Game.unity";
    [SerializeField] private TextMeshProUGUI bestScoreText;

    private void Start()
    {
        RefreshBestScore();
    }

    public void StartGame()
    {
        Debug.Log($"Start button pressed. Loading {gameSceneName}.");

#if UNITY_EDITOR
        if (!string.IsNullOrWhiteSpace(gameScenePath))
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                gameScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif

        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quit requested.");
    }

    public void ClearBestScore()
    {
        ScoreStorage.ClearBestScore();
        RefreshBestScore();
    }

    private void RefreshBestScore()
    {
        if (bestScoreText != null)
        {
            bestScoreText.text = $"Best score: {ScoreStorage.BestScore}";
        }
    }
}
