using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class FreeableRobot : MonoBehaviour
{
    public event Action<FreeableRobot> OnFreed;
    public event Action<FreeableRobot, float> OnUploadProgressChanged;

    [SerializeField] private float uploadDuration = 2.5f;
    [SerializeField] private Transform exitPoint;
    [SerializeField] private Renderer[] colorRenderers;
    [SerializeField] private Color controlledColor = new(1f, 0.35f, 0.2f);
    [SerializeField] private Color freedColor = new(0.2f, 0.9f, 1f);
    [SerializeField] private string speedAnimatorParameter = "Speed";
    [SerializeField] private string motionSpeedAnimatorParameter = "MotionSpeed";

    private NavMeshAgent agent;
    private Animator animator;
    private Coroutine uploadRoutine;
    private bool isFreed;

    public bool IsFreed => isFreed;
    public bool IsUploading => uploadRoutine != null;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }

        ApplyColor(controlledColor);
    }

    private void Update()
    {
        if (isFreed && agent != null && animator != null)
        {
            float speed = agent.velocity.magnitude;
            animator.SetFloat(speedAnimatorParameter, speed);
            animator.SetFloat(motionSpeedAnimatorParameter, speed > 0.05f ? 1f : 0f);
        }
    }

    public void StartUpload()
    {
        if (isFreed || uploadRoutine != null)
        {
            return;
        }

        uploadRoutine = StartCoroutine(UploadRoutine());
    }

    public void CancelUpload()
    {
        if (uploadRoutine == null)
        {
            return;
        }

        StopCoroutine(uploadRoutine);
        uploadRoutine = null;
        OnUploadProgressChanged?.Invoke(this, 0f);
    }

    private IEnumerator UploadRoutine()
    {
        float timer = 0f;

        while (timer < uploadDuration)
        {
            timer += Time.deltaTime;
            OnUploadProgressChanged?.Invoke(this, Mathf.Clamp01(timer / uploadDuration));
            yield return null;
        }

        uploadRoutine = null;
        FreeRobot();
    }

    private void FreeRobot()
    {
        if (isFreed)
        {
            return;
        }

        isFreed = true;
        ApplyColor(freedColor);
        OnUploadProgressChanged?.Invoke(this, 1f);
        OnFreed?.Invoke(this);

        if (agent != null && agent.isOnNavMesh && exitPoint != null)
        {
            agent.isStopped = false;
            agent.SetDestination(exitPoint.position);
        }
    }

    private void ApplyColor(Color color)
    {
        foreach (Renderer targetRenderer in colorRenderers)
        {
            if (targetRenderer != null)
            {
                targetRenderer.material.color = color;
            }
        }
    }
}
