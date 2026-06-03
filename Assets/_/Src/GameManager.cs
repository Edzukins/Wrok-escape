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
    public event Action<bool> OnGameOver;
    public event Action OnExitUnlocked;

    [SerializeField] private ExitDoor exitDoor;
    [SerializeField] private float restartDelay = 3f;
    [SerializeField] private bool restartAfterGameOver = false;

    private readonly List<FreeableRobot> robots = new();
    private FreeableRobot activeEscortRobot;
    private int freedRobotCount;
    private int score;
    private bool gameOver;

    public int FreedRobotCount => freedRobotCount;
    public int TotalRobotCount => robots.Count;
    public int Score => score;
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
        robots.Clear();

        foreach (FreeableRobot robot in FindObjectsByType<FreeableRobot>(FindObjectsSortMode.None))
        {
            RegisterRobot(robot);
        }

        OnRobotCountChanged?.Invoke(freedRobotCount, robots.Count);
        OnScoreChanged?.Invoke(score);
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
        if (gameOver)
        {
            return;
        }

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
        OnGameOver?.Invoke(playerWon);

        if (restartAfterGameOver)
        {
            StartCoroutine(RestartSceneRoutine());
        }
    }

    private IEnumerator RestartSceneRoutine()
    {
        yield return new WaitForSeconds(restartDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
