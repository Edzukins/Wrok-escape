using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class FreeableRobot : MonoBehaviour
{
    public event Action<FreeableRobot> OnFreed;
    public event Action<FreeableRobot, float> OnUploadProgressChanged;

    [SerializeField] private float uploadDuration = 2.5f;
    [SerializeField] private int pointsForRescue = 10;
    [SerializeField] private Transform exitPoint;
    [SerializeField] private Renderer[] colorRenderers;
    [SerializeField] private Color controlledColor = new(1f, 0.35f, 0.2f);
    [SerializeField] private Color freedColor = new(0.1f, 1f, 0.25f);
    [SerializeField] private float uploadTurnSpeed = 8f;
    [SerializeField] private float followDistance = 2f;
    [SerializeField] private float repathDistance = 0.5f;
    [SerializeField] private float rescueZoneCenterRadius = 1.5f;
    [SerializeField] private float rescueArrivalDistance = 0.7f;
    [SerializeField] private float celebrationJumpTime = 0.8f;
    [SerializeField] private float fallZoneRunSpeed = 7f;
    [SerializeField] private float fallZoneArrivalDistance = 0.4f;
    [SerializeField] private float fallZoneMoveTimeout = 8f;
    [SerializeField] private string speedAnimatorParameter = "Speed";
    [SerializeField] private string motionSpeedAnimatorParameter = "MotionSpeed";

    private NavMeshAgent agent;
    private Animator animator;
    private RobotWanderer wanderer;
    private Coroutine uploadRoutine;
    private Transform uploadSource;
    private Transform followTarget;
    private Vector3 lastFollowDestination;
    private Coroutine rescueRoutine;
    private bool wasAgentStoppedBeforeUpload;
    private float animatorSpeedBeforeUpload = 1f;
    private bool isFreed;
    private bool isDelivered;

    public bool IsFreed => isFreed;
    public bool IsFollowingPlayer => isFreed && !isDelivered && followTarget != null;
    public bool IsDelivered => isDelivered;
    public bool IsUploading => uploadRoutine != null;
    public int PointsForRescue => pointsForRescue;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        wanderer = GetComponent<RobotWanderer>();

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }

        ApplyColor(controlledColor);
    }

    private void OnEnable()
    {
        GameManager.Instance?.RegisterRobot(this);
    }

    private void OnDisable()
    {
        if (!isDelivered)
        {
            GameManager.Instance?.UnregisterRobot(this);
        }
    }

    public void ConfigurePoints(int points)
    {
        pointsForRescue = Mathf.Max(0, points);
    }

    private void Update()
    {
        if (isFreed && agent != null && animator != null)
        {
            float speed = agent.velocity.magnitude;
            animator.SetFloat(speedAnimatorParameter, speed);
            animator.SetFloat(motionSpeedAnimatorParameter, speed > 0.05f ? 1f : 0f);
        }

        if (IsUploading && uploadSource != null)
        {
            FaceUploadSource();
        }

        if (IsFollowingPlayer)
        {
            UpdateFollowTarget();
        }
    }

    public void StartUpload(Transform source)
    {
        if (isFreed || uploadRoutine != null)
        {
            return;
        }

        uploadSource = source;
        PauseForUpload();
        uploadRoutine = StartCoroutine(UploadRoutine());
    }

    public void StartUpload()
    {
        StartUpload(null);
    }

    public void CancelUpload()
    {
        if (uploadRoutine == null)
        {
            return;
        }

        StopCoroutine(uploadRoutine);
        uploadRoutine = null;
        uploadSource = null;
        ResumeAfterCancelledUpload();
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
        BeginFollowingPlayer();
        uploadSource = null;
    }

    private void BeginFollowingPlayer()
    {
        if (isFreed)
        {
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.TryStartEscort(this))
        {
            ResumeAfterCancelledUpload();
            OnUploadProgressChanged?.Invoke(this, 0f);
            return;
        }

        isFreed = true;
        followTarget = uploadSource;
        if (wanderer != null)
        {
            wanderer.enabled = false;
        }

        ApplyColor(freedColor);
        OnUploadProgressChanged?.Invoke(this, 1f);

        if (animator != null)
        {
            animator.speed = animatorSpeedBeforeUpload;
        }

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            lastFollowDestination = transform.position;
        }
    }

    public void DeliverToRescueZone(RescueZone rescueZone)
    {
        if (!IsFollowingPlayer || isDelivered)
        {
            return;
        }

        isDelivered = true;
        followTarget = null;
        GameManager.Instance?.FinishEscort(this);

        if (rescueRoutine != null)
        {
            StopCoroutine(rescueRoutine);
        }

        rescueRoutine = StartCoroutine(RescueSequenceRoutine(rescueZone));
    }

    public void DeliverToRescueZone()
    {
        DeliverToRescueZone(null);
    }

    public void DestroyAfterFallDelay()
    {
        DestroyImmediately();
    }

    public void DestroyImmediately()
    {
        Destroy(gameObject);
    }

    private IEnumerator RescueSequenceRoutine(RescueZone rescueZone)
    {
        Vector3 rescuePoint = rescueZone != null
            ? rescueZone.GetRandomPointNearCenter(rescueZoneCenterRadius)
            : transform.position;

        if (agent != null && agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(rescuePoint, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                rescuePoint = hit.position;
            }

            agent.isStopped = false;
            agent.SetDestination(rescuePoint);
            yield return new WaitUntil(() => !agent.pathPending && agent.remainingDistance <= rescueArrivalDistance);
            agent.ResetPath();
            agent.isStopped = true;
        }

        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }

        if (animator != null)
        {
            animator.SetFloat(speedAnimatorParameter, 0f);
            animator.SetFloat(motionSpeedAnimatorParameter, 0f);
        }

        OnFreed?.Invoke(this);
        yield return CelebrationRoutine();
        yield return MoveToFallZoneRoutine();
        DestroyImmediately();
    }

    private void UpdateFollowTarget()
    {
        if (agent == null || !agent.isOnNavMesh || followTarget == null)
        {
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, followTarget.position);
        if (distanceToPlayer <= followDistance)
        {
            agent.isStopped = true;
            return;
        }

        if (Vector3.Distance(lastFollowDestination, followTarget.position) >= repathDistance)
        {
            agent.isStopped = false;
            lastFollowDestination = followTarget.position;
            agent.SetDestination(lastFollowDestination);
        }
    }

    private void PauseForUpload()
    {
        if (wanderer != null)
        {
            wanderer.enabled = false;
        }

        if (agent != null && agent.isOnNavMesh)
        {
            wasAgentStoppedBeforeUpload = agent.isStopped;
            agent.ResetPath();
            agent.isStopped = true;
        }

        if (animator != null)
        {
            animatorSpeedBeforeUpload = animator.speed;
            animator.SetFloat(speedAnimatorParameter, 0f);
            animator.SetFloat(motionSpeedAnimatorParameter, 0f);
            animator.speed = 0f;
        }
    }

    private void ResumeAfterCancelledUpload()
    {
        if (isFreed)
        {
            return;
        }

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = wasAgentStoppedBeforeUpload;
        }

        if (wanderer != null)
        {
            wanderer.enabled = true;
        }

        if (animator != null)
        {
            animator.speed = animatorSpeedBeforeUpload;
        }
    }

    private void FaceUploadSource()
    {
        Vector3 direction = uploadSource.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * uploadTurnSpeed);
    }

    private IEnumerator CelebrationRoutine()
    {
        if (animator != null && HasAnimatorParameter("Jump"))
        {
            animator.SetBool("Jump", true);
        }

        float timer = 0f;
        while (timer < celebrationJumpTime)
        {
            timer += Time.deltaTime;
            transform.Rotate(Vector3.up, 180f * Time.deltaTime);
            yield return null;
        }

        if (animator != null && HasAnimatorParameter("Jump"))
        {
            animator.SetBool("Jump", false);
        }

        ResetAirborneAnimatorState();
    }

    private void ResetAirborneAnimatorState()
    {
        if (animator == null)
        {
            return;
        }

        SetAnimatorBoolIfExists("Jump", false);
        SetAnimatorBoolIfExists("FreeFall", false);
        SetAnimatorBoolIfExists("Grounded", true);
    }

    private IEnumerator MoveToFallZoneRoutine()
    {
        Transform fallZone = FindFallZone();
        if (fallZone == null)
        {
            yield break;
        }

        Vector3 destination = fallZone.position;
        Collider fallCollider = fallZone.GetComponent<Collider>();
        if (fallCollider != null)
        {
            destination = fallCollider.bounds.center;
        }

        if (agent != null)
        {
            agent.isStopped = false;
            agent.ResetPath();
            agent.enabled = false;
        }

        float timer = 0f;
        while (timer < fallZoneMoveTimeout && Vector3.Distance(transform.position, destination) > fallZoneArrivalDistance)
        {
            timer += Time.deltaTime;
            Vector3 nextPosition = Vector3.MoveTowards(transform.position, destination, fallZoneRunSpeed * Time.deltaTime);
            Vector3 direction = nextPosition - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 12f);
            }

            transform.position = nextPosition;
            SetAnimatorMoveSpeed(fallZoneRunSpeed);
            yield return null;
        }

        SetAnimatorMoveSpeed(0f);
    }

    private void SetAnimatorMoveSpeed(float speed)
    {
        if (animator == null)
        {
            return;
        }

        animator.SetFloat(speedAnimatorParameter, speed);
        animator.SetFloat(motionSpeedAnimatorParameter, speed > 0.05f ? 1f : 0f);
    }

    private static Transform FindFallZone()
    {
        RescueFallZone fallZone = FindAnyObjectByType<RescueFallZone>();
        if (fallZone != null)
        {
            return fallZone.transform;
        }

        GameObject fallZoneObject = GameObject.Find("FallZone");
        return fallZoneObject != null ? fallZoneObject.transform : null;
    }

    private bool HasAnimatorParameter(string parameterName)
    {
        if (animator == null)
        {
            return false;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName)
            {
                return true;
            }
        }

        return false;
    }

    private void SetAnimatorBoolIfExists(string parameterName, bool value)
    {
        if (!HasAnimatorParameter(parameterName))
        {
            return;
        }

        animator.SetBool(parameterName, value);
    }

    private void ApplyColor(Color color)
    {
        Renderer[] targetRenderers = colorRenderers;
        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            targetRenderers = GetComponentsInChildren<Renderer>();
        }

        foreach (Renderer targetRenderer in targetRenderers)
        {
            if (targetRenderer != null)
            {
                targetRenderer.material.color = color;
            }
        }
    }
}
