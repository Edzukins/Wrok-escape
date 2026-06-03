using System.Collections;
using System;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    public static event Action<bool> OnAnyEnemyAlertChanged;
    private static int alertedEnemyCount;

    private enum EnemyState
    {
        Wander,
        Chase,
        Attack
    }

    [SerializeField] private Transform player;
    [SerializeField] private float viewDistance = 10f;
    [SerializeField] private float viewAngle = 90f;
    [SerializeField] private float loseSightDistance = 14f;
    [SerializeField] private float attackDistance = 1.6f;
    [SerializeField] private float attackCooldown = 1.4f;
    [SerializeField] private float attackHitDelay = 0.45f;
    [SerializeField] private float attackDuration = 1.75f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackFacingOffsetDegrees = 20f;
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private float attackSoundVolume = 0.8f;
    [SerializeField] private float wanderRadius = 10f;
    [SerializeField] private float minWanderWait = 1f;
    [SerializeField] private float maxWanderWait = 3f;
    [SerializeField] private LayerMask visionBlockers = ~0;
    [SerializeField] private string speedParameter = "Speed";
    [SerializeField] private string attackTrigger = "Attack";

    private NavMeshAgent agent;
    private Animator animator;
    private AudioSource audioSource;
    private EnemyState state = EnemyState.Wander;
    private Coroutine wanderRoutine;
    private Coroutine attackRoutine;
    private float nextAttackTime;
    private bool isAlerted;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        wanderRoutine = StartCoroutine(WanderRoutine());
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            agent.isStopped = true;
            SetAlerted(false);
            UpdateAnimatorSpeed();
            return;
        }

        if (player == null || !agent.isOnNavMesh)
        {
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (CanSeePlayer())
        {
            if (distanceToPlayer <= attackDistance)
            {
                SetState(EnemyState.Attack);
                SetAlerted(true);
            }
            else
            {
                SetState(EnemyState.Chase);
                SetAlerted(true);
            }
        }
        else if (state != EnemyState.Wander && distanceToPlayer > loseSightDistance)
        {
            SetState(EnemyState.Wander);
            SetAlerted(false);
        }

        if (state == EnemyState.Chase)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else if (state == EnemyState.Attack)
        {
            AttackPlayer();
        }

        UpdateAnimatorSpeed();
    }

    private IEnumerator WanderRoutine()
    {
        yield return new WaitUntil(() => agent != null && agent.isOnNavMesh);

        while (true)
        {
            if (state == EnemyState.Wander && TryGetRandomNavMeshPoint(transform.position, wanderRadius, out Vector3 destination))
            {
                agent.isStopped = false;
                agent.SetDestination(destination);
            }

            yield return new WaitForSeconds(UnityEngine.Random.Range(minWanderWait, maxWanderWait));
        }
    }

    private void SetState(EnemyState newState)
    {
        if (state == newState)
        {
            return;
        }

        state = newState;

        if (state == EnemyState.Wander)
        {
            agent.isStopped = false;
            SetAlerted(false);
        }
    }

    private bool CanSeePlayer()
    {
        Vector3 toPlayer = player.position - transform.position;
        if (toPlayer.magnitude > viewDistance)
        {
            return false;
        }

        Vector3 flatDirection = toPlayer;
        flatDirection.y = 0f;
        if (Vector3.Angle(transform.forward, flatDirection) > viewAngle * 0.5f)
        {
            return false;
        }

        Vector3 eyePosition = transform.position + Vector3.up * 1.6f;
        Vector3 targetPosition = player.position + Vector3.up * 1.2f;
        Vector3 rayDirection = targetPosition - eyePosition;

        if (Physics.Raycast(eyePosition, rayDirection.normalized, out RaycastHit hit, viewDistance, visionBlockers, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.GetComponentInParent<PlayerHealth>() != null;
        }

        return false;
    }

    private void AttackPlayer()
    {
        agent.ResetPath();
        agent.isStopped = true;
        FacePlayer();

        if (Time.time < nextAttackTime || attackRoutine != null)
        {
            return;
        }

        attackRoutine = StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        if (animator != null)
        {
            animator.SetTrigger(attackTrigger);
        }

        PlayAttackSound();

        yield return new WaitForSeconds(attackHitDelay);

        if (player != null && CanAttackPlayerNow())
        {
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health == null)
            {
                health = player.GetComponentInParent<PlayerHealth>();
            }

            if (health != null)
            {
                health.TakeDamage(attackDamage);
            }
        }

        float remainingAttackTime = Mathf.Max(0f, attackDuration - attackHitDelay);
        if (remainingAttackTime > 0f)
        {
            yield return new WaitForSeconds(remainingAttackTime);
        }

        nextAttackTime = Time.time + attackCooldown;
        attackRoutine = null;
    }

    private void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, attackFacingOffsetDegrees, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 10f);
    }

    private void PlayAttackSound()
    {
        if (attackSound == null || audioSource == null)
        {
            return;
        }

        audioSource.PlayOneShot(attackSound, attackSoundVolume);
    }

    private bool CanAttackPlayerNow()
    {
        if (Vector3.Distance(transform.position, player.position) > attackDistance + 0.25f)
        {
            return false;
        }

        return CanSeePlayer();
    }

    private void SetAlerted(bool alerted)
    {
        if (isAlerted == alerted)
        {
            return;
        }

        isAlerted = alerted;
        alertedEnemyCount += alerted ? 1 : -1;
        alertedEnemyCount = Mathf.Max(0, alertedEnemyCount);
        OnAnyEnemyAlertChanged?.Invoke(alertedEnemyCount > 0);
    }

    private void UpdateAnimatorSpeed()
    {
        if (animator == null || agent == null)
        {
            return;
        }

        animator.SetFloat(speedParameter, agent.velocity.magnitude);
    }

    private static bool TryGetRandomNavMeshPoint(Vector3 center, float radius, out Vector3 result)
    {
        for (int i = 0; i < 30; i++)
        {
            Vector3 randomPoint = center + UnityEngine.Random.insideUnitSphere * radius;

            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, radius, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
        }

        result = center;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, viewDistance);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackDistance);
    }
}
