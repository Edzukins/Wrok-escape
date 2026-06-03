using UnityEngine;
using UnityEngine.AI;

public class SecurityBotAI : MonoBehaviour
{
    private enum SecurityState
    {
        Patrol,
        Chase,
        Stopped
    }

    [SerializeField] private Transform player;
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float detectionRange = 8f;
    [SerializeField] private float loseInterestRange = 12f;
    [SerializeField] private float catchDistance = 1.2f;
    [SerializeField] private float patrolPointDistance = 0.6f;
    [SerializeField] private string speedAnimatorParameter = "Speed";
    [SerializeField] private string motionSpeedAnimatorParameter = "MotionSpeed";

    private NavMeshAgent agent;
    private Animator animator;
    private int patrolIndex;
    private SecurityState state = SecurityState.Patrol;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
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

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameOver += HandleGameOver;
        }

        MoveToCurrentPatrolPoint();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameOver -= HandleGameOver;
        }
    }

    private void Update()
    {
        if (state == SecurityState.Stopped || player == null || agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        float playerDistance = Vector3.Distance(transform.position, player.position);

        if (playerDistance <= catchDistance)
        {
            GameManager.Instance?.EndGame(false);
            return;
        }

        if (state == SecurityState.Patrol && playerDistance <= detectionRange)
        {
            state = SecurityState.Chase;
        }
        else if (state == SecurityState.Chase && playerDistance >= loseInterestRange)
        {
            state = SecurityState.Patrol;
            MoveToCurrentPatrolPoint();
        }

        if (state == SecurityState.Chase)
        {
            agent.SetDestination(player.position);
        }
        else
        {
            UpdatePatrol();
        }

        UpdateAnimator();
    }

    private void UpdatePatrol()
    {
        if (patrolPoints.Length == 0)
        {
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= patrolPointDistance)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            MoveToCurrentPatrolPoint();
        }
    }

    private void MoveToCurrentPatrolPoint()
    {
        if (agent != null && agent.isOnNavMesh && patrolPoints.Length > 0 && patrolPoints[patrolIndex] != null)
        {
            agent.isStopped = false;
            agent.SetDestination(patrolPoints[patrolIndex].position);
        }
    }

    private void UpdateAnimator()
    {
        if (animator == null)
        {
            return;
        }

        float speed = agent.velocity.magnitude;
        animator.SetFloat(speedAnimatorParameter, speed);
        animator.SetFloat(motionSpeedAnimatorParameter, speed > 0.05f ? 1f : 0f);
    }

    private void HandleGameOver(bool playerWon)
    {
        state = SecurityState.Stopped;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }

        UpdateAnimator();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, catchDistance);
    }
}
