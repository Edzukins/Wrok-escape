using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class RobotWanderer : MonoBehaviour
{
    [SerializeField] private float wanderRadius = 12f;
    [SerializeField] private float minWaitTime = 1f;
    [SerializeField] private float maxWaitTime = 4f;
    [SerializeField] private float closeEnoughDistance = 0.7f;
    [SerializeField] private string speedAnimatorParameter = "Speed";
    [SerializeField] private string motionSpeedAnimatorParameter = "MotionSpeed";

    private NavMeshAgent agent;
    private Animator animator;
    private Coroutine wanderRoutine;

    public void Configure(float radius)
    {
        wanderRadius = radius;
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        wanderRoutine = StartCoroutine(WanderRoutine());
    }

    private void OnDisable()
    {
        if (wanderRoutine != null)
        {
            StopCoroutine(wanderRoutine);
            wanderRoutine = null;
        }
    }

    private void Update()
    {
        UpdateAnimator();
    }

    private IEnumerator WanderRoutine()
    {
        yield return new WaitUntil(() => agent != null && agent.isOnNavMesh);

        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minWaitTime, maxWaitTime));

            if (TryGetRandomNavMeshPoint(transform.position, wanderRadius, out Vector3 destination))
            {
                agent.isStopped = false;
                agent.SetDestination(destination);
                yield return new WaitUntil(() => !agent.pathPending && agent.remainingDistance <= closeEnoughDistance);
            }
        }
    }

    private static bool TryGetRandomNavMeshPoint(Vector3 center, float radius, out Vector3 result)
    {
        for (int i = 0; i < 30; i++)
        {
            Vector3 randomPoint = center + Random.insideUnitSphere * radius;

            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, radius, NavMesh.AllAreas))
            {
                if (!IsInsideRescueZone(hit.position))
                {
                    result = hit.position;
                    return true;
                }
            }
        }

        result = center;
        return false;
    }

    private static bool IsInsideRescueZone(Vector3 point)
    {
        foreach (RescueZone rescueZone in FindObjectsByType<RescueZone>(FindObjectsSortMode.None))
        {
            if (rescueZone.Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateAnimator()
    {
        if (animator == null || agent == null)
        {
            return;
        }

        float speed = agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
        animator.SetFloat(speedAnimatorParameter, speed);
        animator.SetFloat(motionSpeedAnimatorParameter, speed > 0.05f ? 1f : 0f);
    }
}
