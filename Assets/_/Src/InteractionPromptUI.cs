using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Slider uploadProgressSlider;

    private void OnEnable()
    {
        PlayerInteraction.OnTargetChanged += HandleTargetChanged;
        PlayerInteraction.OnUploadProgressChanged += HandleUploadProgressChanged;
        PlayerInteraction.OnMessageChanged += HandleMessageChanged;
        SetPromptVisible(false);
    }

    private void OnDisable()
    {
        PlayerInteraction.OnTargetChanged -= HandleTargetChanged;
        PlayerInteraction.OnUploadProgressChanged -= HandleUploadProgressChanged;
        PlayerInteraction.OnMessageChanged -= HandleMessageChanged;
    }

    private void HandleTargetChanged(FreeableRobot target)
    {
        SetPromptVisible(target != null);
        HandleUploadProgressChanged(0f);
    }

    private void HandleUploadProgressChanged(float progress)
    {
        if (uploadProgressSlider != null)
        {
            uploadProgressSlider.value = progress;
        }
    }

    private void HandleMessageChanged(string message)
    {
        if (messageText != null)
        {
            messageText.text = message;
        }
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptRoot != null)
        {
            promptRoot.SetActive(visible);
        }
    }
}
