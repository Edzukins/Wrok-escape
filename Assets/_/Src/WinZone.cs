using UnityEngine;

public class WinZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (GameManager.Instance == null || !GameManager.Instance.ExitUnlocked)
        {
            return;
        }

        if (other.CompareTag("Player") || other.GetComponentInParent<PlayerInteraction>() != null)
        {
            GameManager.Instance.EndGame(true);
        }
    }
}
