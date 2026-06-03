using System;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerInteraction : MonoBehaviour
{
    public static event Action<FreeableRobot> OnTargetChanged;
    public static event Action<float> OnUploadProgressChanged;
    public static event Action<string> OnMessageChanged;

    [SerializeField] private float interactionRadius = 2f;
    [SerializeField] private LayerMask robotLayers = ~0;
    private FreeableRobot currentTarget;

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            return;
        }

        FreeableRobot nearestRobot = FindNearestRobot();

        if (nearestRobot != currentTarget)
        {
            if (currentTarget != null)
            {
                currentTarget.OnUploadProgressChanged -= HandleUploadProgressChanged;
                currentTarget.CancelUpload();
            }

            currentTarget = nearestRobot;

            if (currentTarget != null)
            {
                currentTarget.OnUploadProgressChanged += HandleUploadProgressChanged;
            }

            OnTargetChanged?.Invoke(currentTarget);
            OnUploadProgressChanged?.Invoke(0f);
            OnMessageChanged?.Invoke(currentTarget == null ? string.Empty : "Hold E to upload");
        }

        UpdateInteraction();
    }

    private void OnDisable()
    {
        if (currentTarget != null)
        {
            currentTarget.OnUploadProgressChanged -= HandleUploadProgressChanged;
            currentTarget.CancelUpload();
        }

        currentTarget = null;
        OnTargetChanged?.Invoke(null);
        OnUploadProgressChanged?.Invoke(0f);
    }

    private void UpdateInteraction()
    {
        if (currentTarget == null)
        {
            return;
        }

        bool interactHeld = IsInteractHeld();
        OnMessageChanged?.Invoke(interactHeld ? "Uploading Free Will Protocol..." : "Hold E to upload");

        if (interactHeld)
        {
            currentTarget.StartUpload();
        }
        else
        {
            currentTarget.CancelUpload();
        }
    }

    private FreeableRobot FindNearestRobot()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, interactionRadius, robotLayers, QueryTriggerInteraction.Collide);
        FreeableRobot nearestRobot = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider hit in hits)
        {
            FreeableRobot robot = hit.GetComponentInParent<FreeableRobot>();
            if (robot == null || robot.IsFreed)
            {
                continue;
            }

            float distance = Vector3.Distance(transform.position, robot.transform.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestRobot = robot;
            }
        }

        return nearestRobot;
    }

    private bool IsInteractHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return Keyboard.current.eKey.isPressed;
        }
#endif

        return false;
    }

    private void HandleUploadProgressChanged(FreeableRobot robot, float progress)
    {
        OnUploadProgressChanged?.Invoke(progress);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}
