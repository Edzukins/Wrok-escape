using UnityEngine;

public class RescueZone : MonoBehaviour
{
    private Collider zoneCollider;

    private void Awake()
    {
        zoneCollider = GetComponent<Collider>();
    }

    private void OnTriggerEnter(Collider other)
    {
        FreeableRobot robot = other.GetComponentInParent<FreeableRobot>();
        if (robot != null && robot.IsFollowingPlayer)
        {
            robot.DeliverToRescueZone(this);
        }
    }

    public bool Contains(Vector3 point)
    {
        if (zoneCollider == null)
        {
            zoneCollider = GetComponent<Collider>();
        }

        return zoneCollider != null && zoneCollider.bounds.Contains(point);
    }

    public Vector3 GetRandomPointNearCenter(float radius)
    {
        if (zoneCollider == null)
        {
            zoneCollider = GetComponent<Collider>();
        }

        Vector3 center = zoneCollider != null ? zoneCollider.bounds.center : transform.position;
        Vector2 randomCircle = Random.insideUnitCircle * radius;
        return new Vector3(center.x + randomCircle.x, center.y, center.z + randomCircle.y);
    }
}
