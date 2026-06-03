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

    [SerializeField] private float interactionRadius = 2.2f;
    [SerializeField] private float verticalInteractionRange = 1.5f;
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
            currentTarget.StartUpload(transform);
            FaceTarget(currentTarget.transform);
        }
        else
        {
            currentTarget.CancelUpload();
        }
    }

    private FreeableRobot FindNearestRobot()
    {
        if (GameManager.Instance != null && GameManager.Instance.HasActiveEscort)
        {
            return null;
        }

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

            Vector3 toRobot = robot.transform.position - transform.position;
            if (Mathf.Abs(toRobot.y) > verticalInteractionRange)
            {
                continue;
            }

            Vector2 horizontalOffset = new(toRobot.x, toRobot.z);
            float horizontalDistance = horizontalOffset.magnitude;
            if (horizontalDistance < nearestDistance)
            {
                nearestDistance = horizontalDistance;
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

    private void FaceTarget(Transform target)
    {
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 8f);
    }

    private void HandleUploadProgressChanged(FreeableRobot robot, float progress)
    {
        OnUploadProgressChanged?.Invoke(progress);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 top = transform.position + Vector3.up * verticalInteractionRange;
        Vector3 bottom = transform.position - Vector3.up * verticalInteractionRange;
        Gizmos.DrawWireSphere(top, interactionRadius);
        Gizmos.DrawWireSphere(bottom, interactionRadius);
        Gizmos.DrawLine(top + Vector3.forward * interactionRadius, bottom + Vector3.forward * interactionRadius);
        Gizmos.DrawLine(top - Vector3.forward * interactionRadius, bottom - Vector3.forward * interactionRadius);
        Gizmos.DrawLine(top + Vector3.right * interactionRadius, bottom + Vector3.right * interactionRadius);
        Gizmos.DrawLine(top - Vector3.right * interactionRadius, bottom - Vector3.right * interactionRadius);
    }
}
