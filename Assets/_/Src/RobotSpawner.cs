using StarterAssets;
using UnityEngine;
using UnityEngine.AI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class RobotSpawner : MonoBehaviour
{
    [SerializeField] private GameObject robotPrefab;
    [SerializeField] private int robotCount = 5;
    [SerializeField] private Vector3 spawnCenter = Vector3.zero;
    [SerializeField] private Vector3 spawnSize = new(20f, 8f, 20f);
    [SerializeField] private float sampleDistance = 6f;
    [SerializeField] private float robotSpeed = 2.5f;
    [SerializeField] private float robotWanderRadius = 12f;
    [SerializeField] private int pointsPerRobot = 10;
    [SerializeField] private Color robotColor = new(0.2f, 0.75f, 1f);

    private void Start()
    {
        for (int i = 0; i < robotCount; i++)
        {
            if (TryGetSpawnPoint(out Vector3 spawnPoint))
            {
                SpawnRobot(i + 1, spawnPoint);
            }
            else
            {
                Debug.LogWarning("Could not find a NavMesh spawn point for NPC robot.", this);
            }
        }
    }

    private bool TryGetSpawnPoint(out Vector3 spawnPoint)
    {
        Bounds spawnBounds = new(transform.position + spawnCenter, spawnSize);

        for (int i = 0; i < 50; i++)
        {
            Vector3 randomPoint = spawnBounds.center + new Vector3(
                Random.Range(-spawnSize.x * 0.5f, spawnSize.x * 0.5f),
                Random.Range(-spawnSize.y * 0.5f, spawnSize.y * 0.5f),
                Random.Range(-spawnSize.z * 0.5f, spawnSize.z * 0.5f));

            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, sampleDistance, NavMesh.AllAreas))
            {
                if (spawnBounds.Contains(hit.position))
                {
                    spawnPoint = hit.position;
                    return true;
                }
            }
        }

        spawnPoint = transform.position;
        return false;
    }

    private void SpawnRobot(int index, Vector3 spawnPoint)
    {
        if (robotPrefab == null)
        {
            return;
        }

        GameObject robot = Instantiate(robotPrefab, spawnPoint, Quaternion.identity);
        robot.name = $"NPC_Robot_{index:00}";
        robot.tag = "Untagged";

        RemovePlayerOnlyComponents(robot);
        EnsureAnimationEventReceiver(robot);

        NavMeshAgent agent = robot.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = robot.AddComponent<NavMeshAgent>();
        }

        agent.speed = robotSpeed;
        agent.angularSpeed = 240f;
        agent.acceleration = 10f;
        agent.radius = 0.28f;
        agent.height = 1.8f;

        CapsuleCollider robotCollider = robot.GetComponent<CapsuleCollider>();
        if (robotCollider == null)
        {
            robotCollider = robot.AddComponent<CapsuleCollider>();
        }

        robotCollider.radius = 0.45f;
        robotCollider.height = 1.8f;
        robotCollider.center = new Vector3(0f, 0.9f, 0f);

        Rigidbody robotRigidbody = robot.GetComponent<Rigidbody>();
        if (robotRigidbody == null)
        {
            robotRigidbody = robot.AddComponent<Rigidbody>();
        }

        robotRigidbody.isKinematic = true;
        robotRigidbody.useGravity = false;

        RobotWanderer wanderer = robot.GetComponent<RobotWanderer>();
        if (wanderer == null)
        {
            wanderer = robot.AddComponent<RobotWanderer>();
        }

        wanderer.Configure(robotWanderRadius);

        FreeableRobot freeableRobot = robot.GetComponent<FreeableRobot>();
        if (freeableRobot == null)
        {
            freeableRobot = robot.AddComponent<FreeableRobot>();
        }

        freeableRobot.ConfigurePoints(pointsPerRobot);
        ApplyRobotColor(robot);
    }

    private static void RemovePlayerOnlyComponents(GameObject robot)
    {
        Destroy(robot.GetComponent<ThirdPersonController>());
        Destroy(robot.GetComponent<StarterAssetsInputs>());
        Destroy(robot.GetComponent<CharacterController>());
        Destroy(robot.GetComponent<PlayerInteraction>());

#if ENABLE_INPUT_SYSTEM
        Destroy(robot.GetComponent<PlayerInput>());
#endif
    }

    private static void EnsureAnimationEventReceiver(GameObject robot)
    {
        if (robot.GetComponent<AnimationEventReceiver>() == null)
        {
            robot.AddComponent<AnimationEventReceiver>();
        }
    }

    private void ApplyRobotColor(GameObject robot)
    {
        foreach (Renderer targetRenderer in robot.GetComponentsInChildren<Renderer>())
        {
            foreach (Material material in targetRenderer.materials)
            {
                material.color = robotColor;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position + spawnCenter, spawnSize);
    }
}
