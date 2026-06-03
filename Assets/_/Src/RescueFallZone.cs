using UnityEngine;

public class RescueFallZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        FreeableRobot robot = other.GetComponentInParent<FreeableRobot>();
        if (robot != null && robot.IsDelivered)
        {
            robot.DestroyImmediately();
        }
    }
}
