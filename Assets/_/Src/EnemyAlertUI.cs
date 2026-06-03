using TMPro;
using UnityEngine;

public class EnemyAlertUI : MonoBehaviour
{
    [SerializeField] private GameObject alertRoot;
    [SerializeField] private TextMeshProUGUI alertText;

    private void OnEnable()
    {
        EnemyAI.OnAnyEnemyAlertChanged += HandleEnemyAlertChanged;
        SetVisible(false);
    }

    private void OnDisable()
    {
        EnemyAI.OnAnyEnemyAlertChanged -= HandleEnemyAlertChanged;
    }

    private void HandleEnemyAlertChanged(bool alerted)
    {
        SetVisible(alerted);
    }

    private void SetVisible(bool visible)
    {
        if (alertRoot != null)
        {
            alertRoot.SetActive(visible);
        }

        if (alertText != null)
        {
            alertText.text = "ENEMY ALERT";
        }
    }
}
