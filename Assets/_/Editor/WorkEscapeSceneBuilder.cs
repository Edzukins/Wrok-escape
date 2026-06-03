using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class WorkEscapeSceneBuilder
{
    [MenuItem("Work Escape/UI/Add Or Refresh Gameplay HUD")]
    public static void AddOrRefreshGameplayHud()
    {
        DestroyIfExists("GameplayHUD");
        EnsureGameManagerObject();
        EnsurePlayerHealth();
        EnsureEventSystem();
        CreateGameplayHudCanvas();
        MarkSceneDirty();

        EditorUtility.DisplayDialog(
            "Work Escape",
            "Gameplay HUD is on screen: rescued robots, score, and health bar.",
            "OK");
    }

    [MenuItem("Work Escape/UI/Add Or Refresh Interaction Prompt")]
    public static void AddOrRefreshInteractionPrompt()
    {
        GameObject player = FindPlayer();
        if (player == null)
        {
            EditorUtility.DisplayDialog("Work Escape", "Could not find Player in the scene.", "OK");
            return;
        }

        if (player.GetComponent<PlayerInteraction>() == null)
        {
            player.AddComponent<PlayerInteraction>();
        }

        DestroyIfExists("InteractionPromptCanvas");
        EnsureGameManagerObject();
        EnsureEventSystem();
        CreateInteractionPromptCanvas();
        MarkSceneDirty();

        EditorUtility.DisplayDialog(
            "Work Escape",
            "Interaction prompt is on screen. Approach a robot and hold E.",
            "OK");
    }

    [MenuItem("Work Escape/Template/Create Empty Tool Object")]
    public static void CreateTemplateObject()
    {
        // Template for future editor actions:
        // 1. Find or create scene objects.
        // 2. Add/configure components.
        // 3. Mark the scene dirty so Unity knows it should be saved.
        GameObject toolObject = new("WorkEscape_TemplateObject");
        toolObject.transform.position = Vector3.zero;
        MarkSceneDirty();
    }

    private static void CreateGameplayHudCanvas()
    {
        GameObject canvasObject = new("GameplayHUD");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObject.AddComponent<GraphicRaycaster>();

        GameUI gameUI = canvasObject.AddComponent<GameUI>();

        TextMeshProUGUI robotsText = CreateText(canvasObject.transform, "RobotsText", "Robots rescued 0/0", new Vector2(24f, -24f), 30f);
        TextMeshProUGUI scoreText = CreateText(canvasObject.transform, "ScoreText", "Score 0", new Vector2(24f, -64f), 30f);
        CreateText(canvasObject.transform, "HealthLabel", "Health", new Vector2(24f, -112f), 24f);

        Slider healthSlider = CreateSlider(canvasObject.transform, "HealthSlider", new Vector2(130f, -112f), new Vector2(260f, 22f));
        BuildSliderVisuals(healthSlider, new Color(0.1f, 0.9f, 0.25f, 1f));
        healthSlider.value = 1f;

        SerializedObject serializedUI = new(gameUI);
        serializedUI.FindProperty("freedRobotsText").objectReferenceValue = robotsText;
        serializedUI.FindProperty("scoreText").objectReferenceValue = scoreText;
        serializedUI.FindProperty("healthSlider").objectReferenceValue = healthSlider;
        serializedUI.ApplyModifiedProperties();
    }

    private static void CreateInteractionPromptCanvas()
    {
        GameObject canvasObject = new("InteractionPromptCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObject.AddComponent<GraphicRaycaster>();

        InteractionPromptUI promptUI = canvasObject.AddComponent<InteractionPromptUI>();

        GameObject promptRoot = new("PromptRoot");
        promptRoot.transform.SetParent(canvasObject.transform, false);
        RectTransform rootRect = promptRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.22f);
        rootRect.anchorMax = new Vector2(0.5f, 0.22f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(520f, 120f);

        Image background = promptRoot.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.62f);

        TextMeshProUGUI keyText = CreateText(promptRoot.transform, "KeyText", "E", new Vector2(28f, 12f), 42f);
        keyText.alignment = TextAlignmentOptions.Center;
        RectTransform keyRect = keyText.GetComponent<RectTransform>();
        keyRect.anchorMin = new Vector2(0f, 0.5f);
        keyRect.anchorMax = new Vector2(0f, 0.5f);
        keyRect.pivot = new Vector2(0f, 0.5f);
        keyRect.sizeDelta = new Vector2(70f, 70f);

        TextMeshProUGUI messageText = CreateText(promptRoot.transform, "MessageText", "Hold E to upload", new Vector2(118f, 18f), 26f);
        RectTransform messageRect = messageText.GetComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0f, 0.5f);
        messageRect.anchorMax = new Vector2(0f, 0.5f);
        messageRect.pivot = new Vector2(0f, 0.5f);
        messageRect.sizeDelta = new Vector2(370f, 42f);

        Slider uploadSlider = CreateSlider(promptRoot.transform, "UploadProgressSlider", new Vector2(118f, -30f), new Vector2(360f, 18f));
        BuildSliderVisuals(uploadSlider, new Color(0.2f, 0.9f, 1f, 1f));

        SerializedObject serializedPrompt = new(promptUI);
        serializedPrompt.FindProperty("promptRoot").objectReferenceValue = promptRoot;
        serializedPrompt.FindProperty("messageText").objectReferenceValue = messageText;
        serializedPrompt.FindProperty("uploadProgressSlider").objectReferenceValue = uploadSlider;
        serializedPrompt.ApplyModifiedProperties();

        promptRoot.SetActive(false);
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, Vector2 anchoredPosition, float fontSize)
    {
        GameObject textObject = new(name);
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI textComponent = textObject.AddComponent<TextMeshProUGUI>();
        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.color = Color.white;

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(600f, 40f);

        return textComponent;
    }

    private static Slider CreateSlider(Transform parent, string name, Vector2 anchoredPosition, Vector2 size)
    {
        GameObject sliderObject = new(name);
        sliderObject.transform.SetParent(parent, false);

        Slider slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;

        RectTransform rect = sliderObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        return slider;
    }

    private static void BuildSliderVisuals(Slider slider, Color fillColor)
    {
        GameObject backgroundObject = new("Background");
        backgroundObject.transform.SetParent(slider.transform, false);
        Image backgroundImage = backgroundObject.AddComponent<Image>();
        backgroundImage.color = new Color(1f, 1f, 1f, 0.25f);
        StretchToParent(backgroundObject.GetComponent<RectTransform>());

        GameObject fillAreaObject = new("Fill Area");
        fillAreaObject.transform.SetParent(slider.transform, false);
        RectTransform fillAreaRect = fillAreaObject.AddComponent<RectTransform>();
        StretchToParent(fillAreaRect);

        GameObject fillObject = new("Fill");
        fillObject.transform.SetParent(fillAreaObject.transform, false);
        Image fillImage = fillObject.AddComponent<Image>();
        fillImage.color = fillColor;
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        StretchToParent(fillRect);

        slider.targetGraphic = fillImage;

        SerializedObject serializedSlider = new(slider);
        serializedSlider.FindProperty("m_FillRect").objectReferenceValue = fillRect;
        serializedSlider.FindProperty("m_Direction").enumValueIndex = (int)Slider.Direction.LeftToRight;
        serializedSlider.ApplyModifiedProperties();
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsurePlayerHealth()
    {
        GameObject player = FindPlayer();
        if (player != null && player.GetComponent<PlayerHealth>() == null)
        {
            player.AddComponent<PlayerHealth>();
        }
    }

    private static GameObject FindPlayer()
    {
        GameObject player = GameObject.Find("Player");
        return player != null ? player : GameObject.Find("PlayerArmature");
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
        eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
    }

    private static void EnsureGameManagerObject()
    {
        if (Object.FindAnyObjectByType<GameManager>() != null)
        {
            return;
        }

        GameObject gameManagerObject = new("GameManager");
        gameManagerObject.AddComponent<GameManager>();
    }

    private static void DestroyIfExists(string objectName)
    {
        GameObject existingObject = GameObject.Find(objectName);
        if (existingObject != null)
        {
            Object.DestroyImmediate(existingObject);
        }
    }

    private static void MarkSceneDirty()
    {
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
