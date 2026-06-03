#if false
// Disabled after the scene setup was finished.
// Kept as a reference/template for earlier editor automation work.
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.AI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class WorkEscapeSceneBuilder
{
    private const string EnemyModelPath = "Assets/_/Enemy/Mixamo/Standing Idle.fbx";
    private const string EnemyAnimatorPath = "Assets/_/Enemy/Enemy.controller";
    private const string EnemyIdlePath = "Assets/_/Enemy/Mixamo/Standing Idle.fbx";
    private const string EnemyWalkPath = "Assets/_/Enemy/Mixamo/Standard Walk.fbx";
    private const string EnemyAttackPath = "Assets/_/Enemy/Mixamo/Boxing.fbx";
    private const string MainMenuScenePath = "Assets/_/Scenes/MainMenu.unity";
    private const string GameScenePath = "Assets/_/Scenes/Game.unity";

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

    [MenuItem("Work Escape/Menu/Create Or Refresh Main Menu Scene")]
    public static void CreateOrRefreshMainMenuScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        menuScene.name = "MainMenu";

        Camera camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.04f, 0.05f, 0.07f, 1f);
        camera.transform.position = new Vector3(0f, 1.5f, -8f);

        EnsureEventSystem();
        CreateMainMenuCanvas();

        EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
        EnsureBuildScenes();
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog(
            "Work Escape",
            "MainMenu scene was created. Press Start in that scene to load the Game scene.",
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

    [MenuItem("Work Escape/Audio/Add Enemy Alert Music To Gameplay HUD")]
    public static void AddEnemyAlertMusicToGameplayHud()
    {
        GameObject hud = GameObject.Find("GameplayHUD");
        if (hud == null)
        {
            EditorUtility.DisplayDialog("Work Escape", "Could not find GameplayHUD in the scene.", "OK");
            return;
        }

        EnsureEnemyAlertMusic(hud);
        MarkSceneDirty();

        EditorUtility.DisplayDialog(
            "Work Escape",
            "EnemyAlertMusic is on GameplayHUD. Assign your alert music AudioClip in the Inspector.",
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

    [MenuItem("Work Escape/Enemy/Create Enemy From Mixamo Model")]
    public static void CreateEnemyFromMixamoModel()
    {
        GameObject enemyModel = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyModelPath);
        if (enemyModel == null)
        {
            EditorUtility.DisplayDialog("Work Escape", $"Could not find enemy model at {EnemyModelPath}.", "OK");
            return;
        }

        GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(enemyModel);
        enemy.name = "Enemy";
        enemy.transform.position = GetSceneViewPosition(Vector3.zero);

        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = enemy.AddComponent<NavMeshAgent>();
        }

        agent.speed = 2.4f;
        agent.angularSpeed = 360f;
        agent.acceleration = 14f;
        agent.radius = 0.3f;
        agent.height = 1.8f;

        CapsuleCollider collider = enemy.GetComponent<CapsuleCollider>();
        if (collider == null)
        {
            collider = enemy.AddComponent<CapsuleCollider>();
        }

        collider.radius = 0.4f;
        collider.height = 1.8f;
        collider.center = new Vector3(0f, 0.9f, 0f);

        if (enemy.GetComponent<EnemyAI>() == null)
        {
            enemy.AddComponent<EnemyAI>();
        }

        if (enemy.GetComponent<AudioSource>() == null)
        {
            AudioSource audioSource = enemy.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0.75f;
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(EnemyAnimatorPath);
        if (controller != null)
        {
            Animator animator = enemy.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                EditorUtility.SetDirty(animator);
            }
        }

        MarkSceneDirty();

        EditorUtility.DisplayDialog(
            "Work Escape",
            "Enemy was created with NavMeshAgent, EnemyAI, AudioSource, and Animator Controller if available.",
            "OK");
    }

    [MenuItem("Work Escape/Enemy/Create Or Refresh Enemy Animator")]
    public static void CreateOrRefreshEnemyAnimator()
    {
        AnimationClip idleClip = LoadAnimationClip(EnemyIdlePath, "StandingIdle");
        AnimationClip walkClip = LoadAnimationClip(EnemyWalkPath, "StandardWalk");
        AnimationClip attackClip = LoadAnimationClip(EnemyAttackPath, "Boxing");

        if (idleClip == null || walkClip == null || attackClip == null)
        {
            EditorUtility.DisplayDialog(
                "Work Escape",
                "Could not find one or more clips. Expected StandingIdle, StandardWalk, and Boxing.",
                "OK");
            return;
        }

        AssetDatabase.DeleteAsset(EnemyAnimatorPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(EnemyAnimatorPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState idleState = stateMachine.AddState("Idle");
        AnimatorState walkState = stateMachine.AddState("Walk");
        AnimatorState attackState = stateMachine.AddState("Attack");

        idleState.motion = idleClip;
        walkState.motion = walkClip;
        attackState.motion = attackClip;
        stateMachine.defaultState = idleState;

        AnimatorStateTransition idleToWalk = idleState.AddTransition(walkState);
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = 0.15f;
        idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition walkToIdle = walkState.AddTransition(idleState);
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0.15f;
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        AnimatorStateTransition idleToAttack = idleState.AddTransition(attackState);
        idleToAttack.hasExitTime = false;
        idleToAttack.duration = 0.05f;
        idleToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        AnimatorStateTransition walkToAttack = walkState.AddTransition(attackState);
        walkToAttack.hasExitTime = false;
        walkToAttack.duration = 0.05f;
        walkToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        AnimatorStateTransition attackToIdle = attackState.AddTransition(idleState);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 0.9f;
        attackToIdle.duration = 0.1f;

        AssignEnemyAnimatorController(controller);
        AssetDatabase.SaveAssets();
        MarkSceneDirty();

        EditorUtility.DisplayDialog(
            "Work Escape",
            "Enemy Animator Controller was created and assigned to Enemy if present.",
            "OK");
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
        TextMeshProUGUI timerText = CreateText(canvasObject.transform, "TimerText", "5:00", new Vector2(-24f, -24f), 38f);
        timerText.alignment = TextAlignmentOptions.Right;
        RectTransform timerRect = timerText.GetComponent<RectTransform>();
        timerRect.anchorMin = new Vector2(1f, 1f);
        timerRect.anchorMax = new Vector2(1f, 1f);
        timerRect.pivot = new Vector2(1f, 1f);
        timerRect.sizeDelta = new Vector2(220f, 48f);

        CreateText(canvasObject.transform, "HealthLabel", "Health", new Vector2(24f, -112f), 24f);

        Slider healthSlider = CreateSlider(canvasObject.transform, "HealthSlider", new Vector2(130f, -112f), new Vector2(260f, 22f));
        BuildSliderVisuals(healthSlider, new Color(0.1f, 0.9f, 0.25f, 1f));
        healthSlider.value = 1f;

        GameObject gameOverPanel = CreateGameOverPanel(canvasObject.transform, out TextMeshProUGUI gameOverTitleText, out TextMeshProUGUI gameOverScoreText);

        Image damageFlashImage = CreateDamageFlash(canvasObject.transform);
        DamageFlashUI damageFlashUI = canvasObject.AddComponent<DamageFlashUI>();
        SerializedObject serializedFlash = new(damageFlashUI);
        serializedFlash.FindProperty("flashImage").objectReferenceValue = damageFlashImage;
        serializedFlash.ApplyModifiedProperties();

        GameObject alertRoot = new("EnemyAlert");
        alertRoot.transform.SetParent(canvasObject.transform, false);
        RectTransform alertRect = alertRoot.AddComponent<RectTransform>();
        alertRect.anchorMin = new Vector2(1f, 1f);
        alertRect.anchorMax = new Vector2(1f, 1f);
        alertRect.pivot = new Vector2(1f, 1f);
        alertRect.anchoredPosition = new Vector2(-24f, -78f);
        alertRect.sizeDelta = new Vector2(320f, 52f);

        Image alertBackground = alertRoot.AddComponent<Image>();
        alertBackground.color = new Color(0.55f, 0f, 0f, 0.7f);

        TextMeshProUGUI alertText = CreateText(alertRoot.transform, "EnemyAlertText", "ENEMY ALERT", Vector2.zero, 28f);
        alertText.alignment = TextAlignmentOptions.Center;
        RectTransform alertTextRect = alertText.GetComponent<RectTransform>();
        alertTextRect.anchorMin = Vector2.zero;
        alertTextRect.anchorMax = Vector2.one;
        alertTextRect.pivot = new Vector2(0.5f, 0.5f);
        alertTextRect.anchoredPosition = Vector2.zero;
        alertTextRect.sizeDelta = Vector2.zero;

        EnemyAlertUI enemyAlertUI = canvasObject.AddComponent<EnemyAlertUI>();
        SerializedObject serializedAlert = new(enemyAlertUI);
        serializedAlert.FindProperty("alertRoot").objectReferenceValue = alertRoot;
        serializedAlert.FindProperty("alertText").objectReferenceValue = alertText;
        serializedAlert.ApplyModifiedProperties();
        alertRoot.SetActive(false);

        EnsureEnemyAlertMusic(canvasObject);

        SerializedObject serializedUI = new(gameUI);
        serializedUI.FindProperty("freedRobotsText").objectReferenceValue = robotsText;
        serializedUI.FindProperty("scoreText").objectReferenceValue = scoreText;
        serializedUI.FindProperty("timerText").objectReferenceValue = timerText;
        serializedUI.FindProperty("healthSlider").objectReferenceValue = healthSlider;
        serializedUI.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        serializedUI.FindProperty("gameOverTitleText").objectReferenceValue = gameOverTitleText;
        serializedUI.FindProperty("gameOverScoreText").objectReferenceValue = gameOverScoreText;
        serializedUI.ApplyModifiedProperties();

        gameOverPanel.SetActive(false);
    }

    private static void CreateMainMenuCanvas()
    {
        GameObject canvasObject = new("MainMenuCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObject.AddComponent<GraphicRaycaster>();

        Image background = canvasObject.AddComponent<Image>();
        background.color = new Color(0.04f, 0.05f, 0.07f, 1f);
        background.raycastTarget = false;

        MainMenuUI menuUI = canvasObject.AddComponent<MainMenuUI>();

        TextMeshProUGUI titleText = CreateCenteredText(canvasObject.transform, "TitleText", "WORK ESCAPE", new Vector2(0f, 260f), new Vector2(900f, 96f), 72f);
        titleText.color = new Color(0.86f, 0.95f, 1f, 1f);

        TextMeshProUGUI bestScoreText = CreateCenteredText(canvasObject.transform, "BestScoreText", "Best score: 0", new Vector2(0f, 150f), new Vector2(700f, 52f), 34f);

        Button startButton = CreateMenuButton(canvasObject.transform, "StartButton", "START", new Vector2(0f, 40f));
        Button clearButton = CreateMenuButton(canvasObject.transform, "ClearButton", "CLEAR BEST SCORE", new Vector2(0f, -50f));
        Button quitButton = CreateMenuButton(canvasObject.transform, "QuitButton", "QUIT", new Vector2(0f, -140f));

        UnityEventTools.AddPersistentListener(startButton.onClick, menuUI.StartGame);
        UnityEventTools.AddPersistentListener(clearButton.onClick, menuUI.ClearBestScore);
        UnityEventTools.AddPersistentListener(quitButton.onClick, menuUI.QuitGame);

        SerializedObject serializedMenu = new(menuUI);
        serializedMenu.FindProperty("bestScoreText").objectReferenceValue = bestScoreText;
        serializedMenu.ApplyModifiedProperties();
    }

    private static GameObject CreateGameOverPanel(Transform parent, out TextMeshProUGUI titleText, out TextMeshProUGUI scoreText)
    {
        GameObject panel = new("GameOverPanel");
        panel.transform.SetParent(parent, false);

        Image background = panel.AddComponent<Image>();
        background.color = new Color(0.75f, 0f, 0f, 0.82f);
        StretchToParent(panel.GetComponent<RectTransform>());

        titleText = CreateCenteredText(panel.transform, "GameOverTitleText", "GAME OVER", new Vector2(0f, 70f), new Vector2(900f, 90f), 72f);
        scoreText = CreateCenteredText(panel.transform, "GameOverScoreText", "Score 0\nBest 0", new Vector2(0f, -50f), new Vector2(900f, 120f), 36f);
        scoreText.lineSpacing = 18f;

        return panel;
    }

    private static Button CreateMenuButton(Transform parent, string name, string label, Vector2 anchoredPosition)
    {
        GameObject buttonObject = new(name);
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.12f, 0.2f, 0.24f, 1f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.18f, 0.32f, 0.38f, 1f);
        colors.pressedColor = new Color(0.08f, 0.14f, 0.18f, 1f);
        button.colors = colors;

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(420f, 64f);

        TextMeshProUGUI text = CreateCenteredText(buttonObject.transform, "Label", label, Vector2.zero, rect.sizeDelta, 28f);
        text.raycastTarget = false;

        return button;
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

    private static TextMeshProUGUI CreateCenteredText(Transform parent, string name, string text, Vector2 anchoredPosition, Vector2 size, float fontSize)
    {
        GameObject textObject = new(name);
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI textComponent = textObject.AddComponent<TextMeshProUGUI>();
        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.color = Color.white;
        textComponent.alignment = TextAlignmentOptions.Center;

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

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

    private static Image CreateDamageFlash(Transform parent)
    {
        GameObject flashObject = new("DamageFlash");
        flashObject.transform.SetParent(parent, false);
        Image image = flashObject.AddComponent<Image>();
        image.color = new Color(1f, 0f, 0f, 0f);
        image.raycastTarget = false;

        RectTransform rect = flashObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return image;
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

    private static void EnsureEnemyAlertMusic(GameObject target)
    {
        AudioSource alertAudioSource = target.GetComponent<AudioSource>();
        if (alertAudioSource == null)
        {
            alertAudioSource = target.AddComponent<AudioSource>();
        }

        alertAudioSource.playOnAwake = false;
        alertAudioSource.loop = true;
        alertAudioSource.spatialBlend = 0f;

        if (target.GetComponent<EnemyAlertMusic>() == null)
        {
            target.AddComponent<EnemyAlertMusic>();
        }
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

    private static void EnsureBuildScenes()
    {
        EditorBuildSettingsScene[] scenes =
        {
            new EditorBuildSettingsScene(MainMenuScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true)
        };

        EditorBuildSettings.scenes = scenes;
    }

    private static AnimationClip LoadAnimationClip(string assetPath, string clipName)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (Object asset in assets)
        {
            if (asset is AnimationClip clip && clip.name == clipName)
            {
                return clip;
            }
        }

        return null;
    }

    private static void AssignEnemyAnimatorController(RuntimeAnimatorController controller)
    {
        GameObject enemy = GameObject.Find("Enemy");
        if (enemy == null)
        {
            return;
        }

        Animator animator = enemy.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.runtimeAnimatorController = controller;
            EditorUtility.SetDirty(animator);
        }
    }

    private static Vector3 GetSceneViewPosition(Vector3 fallback)
    {
        if (SceneView.lastActiveSceneView != null)
        {
            Vector3 pivot = SceneView.lastActiveSceneView.pivot;
            return new Vector3(pivot.x, pivot.y, pivot.z);
        }

        return fallback;
    }
}
#endif
