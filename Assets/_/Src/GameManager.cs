using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public event Action<int, int> OnRobotCountChanged;
    public event Action<int> OnScoreChanged;
    public event Action<float> OnTimerChanged;
    public event Action<bool> OnGameOver;
    public event Action OnExitUnlocked;

    [SerializeField] private ExitDoor exitDoor;
    [SerializeField] private float restartDelay = 3f;
    [SerializeField] private bool restartAfterGameOver = false;
    [Min(1f)]
    [SerializeField] private float gameDurationSeconds = 300f;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private float returnToMenuDelay = 3f;
    [SerializeField] private bool returnToMenuAfterGameOver = true;

    private readonly List<FreeableRobot> robots = new();
    private readonly HashSet<FreeableRobot> scoredRobots = new();
    private FreeableRobot activeEscortRobot;
    private int freedRobotCount;
    private int score;
    private float timeRemaining;
    private bool gameOver;

    public int FreedRobotCount => freedRobotCount;
    public int TotalRobotCount => robots.Count;
    public int Score => score;
    public float TimeRemaining => timeRemaining;
    public int LastGameOverScore { get; private set; }
    public int LastGameOverBestScore { get; private set; }
    public bool LastGameOverWasNewBest { get; private set; }
    public bool HasActiveEscort => activeEscortRobot != null;
    public bool ExitUnlocked { get; private set; }
    public bool IsGameOver => gameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        timeRemaining = Mathf.Max(0f, gameDurationSeconds);
        ClearRegisteredRobots();

        foreach (FreeableRobot robot in FindObjectsByType<FreeableRobot>(FindObjectsSortMode.None))
        {
            RegisterRobot(robot);
        }

        OnRobotCountChanged?.Invoke(freedRobotCount, robots.Count);
        OnScoreChanged?.Invoke(score);
        OnTimerChanged?.Invoke(timeRemaining);
    }

    private void Update()
    {
        if (gameOver)
        {
            return;
        }

        timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
        OnTimerChanged?.Invoke(timeRemaining);

        if (timeRemaining <= 0f)
        {
            EndGame(false);
        }
    }

    public bool TryStartEscort(FreeableRobot robot)
    {
        if (robot == null || activeEscortRobot != null)
        {
            return false;
        }

        activeEscortRobot = robot;
        return true;
    }

    public void FinishEscort(FreeableRobot robot)
    {
        if (activeEscortRobot == robot)
        {
            activeEscortRobot = null;
        }
    }

    private void OnDestroy()
    {
        foreach (FreeableRobot robot in robots)
        {
            if (robot != null)
            {
                robot.OnFreed -= HandleRobotFreed;
            }
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void HandleRobotFreed(FreeableRobot robot)
    {
        if (gameOver || robot == null || scoredRobots.Contains(robot))
        {
            return;
        }

        scoredRobots.Add(robot);
        freedRobotCount++;
        score += robot.PointsForRescue;
        OnRobotCountChanged?.Invoke(freedRobotCount, robots.Count);
        OnScoreChanged?.Invoke(score);

        if (freedRobotCount >= robots.Count)
        {
            UnlockExit();
        }
    }

    public void RegisterRobot(FreeableRobot robot)
    {
        if (robot == null || robots.Contains(robot))
        {
            return;
        }

        robots.Add(robot);
        robot.OnFreed -= HandleRobotFreed;
        robot.OnFreed += HandleRobotFreed;
        OnRobotCountChanged?.Invoke(freedRobotCount, robots.Count);
    }

    public void UnregisterRobot(FreeableRobot robot)
    {
        if (robot == null || !robots.Remove(robot))
        {
            return;
        }

        robot.OnFreed -= HandleRobotFreed;
        OnRobotCountChanged?.Invoke(freedRobotCount, robots.Count);
    }

    private void ClearRegisteredRobots()
    {
        foreach (FreeableRobot robot in robots)
        {
            if (robot != null)
            {
                robot.OnFreed -= HandleRobotFreed;
            }
        }

        robots.Clear();
        scoredRobots.Clear();
    }

    private void UnlockExit()
    {
        if (ExitUnlocked)
        {
            return;
        }

        ExitUnlocked = true;
        OnExitUnlocked?.Invoke();

        if (exitDoor != null)
        {
            exitDoor.Open();
        }
    }

    public void EndGame(bool playerWon)
    {
        if (gameOver)
        {
            return;
        }

        gameOver = true;
        LastGameOverScore = score;
        LastGameOverWasNewBest = ScoreStorage.TrySaveBestScore(score);
        LastGameOverBestScore = ScoreStorage.BestScore;
        OnGameOver?.Invoke(playerWon);

        if (restartAfterGameOver)
        {
            StartCoroutine(RestartSceneRoutine());
        }
        else if (returnToMenuAfterGameOver)
        {
            StartCoroutine(ReturnToMenuRoutine());
        }
    }

    private IEnumerator RestartSceneRoutine()
    {
        yield return new WaitForSeconds(restartDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private IEnumerator ReturnToMenuRoutine()
    {
        yield return new WaitForSeconds(returnToMenuDelay);

        if (!string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
