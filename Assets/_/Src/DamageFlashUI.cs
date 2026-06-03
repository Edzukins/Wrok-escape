using UnityEngine;
using UnityEngine.UI;

public class DamageFlashUI : MonoBehaviour
{
    [SerializeField] private Image flashImage;
    [SerializeField] private float maxAlpha = 0.45f;
    [SerializeField] private float fadeSpeed = 3.5f;

    private float currentAlpha;

    private void OnEnable()
    {
        PlayerHealth.OnDamaged += HandlePlayerDamaged;
        SetAlpha(0f);
    }

    private void OnDisable()
    {
        PlayerHealth.OnDamaged -= HandlePlayerDamaged;
    }

    private void Update()
    {
        if (currentAlpha <= 0f)
        {
            return;
        }

        SetAlpha(Mathf.MoveTowards(currentAlpha, 0f, fadeSpeed * Time.deltaTime));
    }

    private void HandlePlayerDamaged()
    {
        SetAlpha(maxAlpha);
    }

    private void SetAlpha(float alpha)
    {
        currentAlpha = alpha;

        if (flashImage == null)
        {
            return;
        }

        Color color = flashImage.color;
        color.a = currentAlpha;
        flashImage.color = color;
    }
}
