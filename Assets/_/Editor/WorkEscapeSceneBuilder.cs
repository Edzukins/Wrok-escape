using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class WorkEscapeSceneBuilder
{
    private const string SourceScenePath = "Assets/LoafbrrAssets/Interiors_A/Scene/DemoScene.unity";
    private const string GameScenePath = "Assets/_/Scenes/Game.unity";
    private const string PlayerPrefabPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/PlayerArmature.prefab";
    private const string MainCameraPrefabPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/MainCamera.prefab";
    private const string FollowCameraPrefabPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/PlayerFollowCamera.prefab";

    [MenuItem("Work Escape/Build Game Scene")]
    public static void BuildGameScene()
    {
        EnsureProjectFolders();

        if (File.Exists(GameScenePath))
        {
            bool replace = EditorUtility.DisplayDialog(
                "Build Game Scene",
                "Assets/_/Scenes/Game.unity already exists. Replace it with a fresh copy of the Interiors demo scene?",
                "Replace",
                "Cancel");

            if (!replace)
            {
                return;
            }

            AssetDatabase.DeleteAsset(GameScenePath);
        }

        AssetDatabase.CopyAsset(SourceScenePath, GameScenePath);
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        CreateSceneObjects();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        EditorUtility.DisplayDialog(
            "Work Escape",
            "Game scene created at Assets/_/Scenes/Game.unity. Open it, bake the NavMesh, then press Play to test the first pass.",
            "OK");
    }

    [MenuItem("Work Escape/Add Scene Objects To Current Scene")]
    public static void AddObjectsToCurrentScene()
    {
        EnsureProjectFolders();
        CreateSceneObjects();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Work Escape/Setup Third Person Player Only")]
    public static void SetupThirdPersonPlayerOnly()
    {
        CleanupGeneratedSetup();
        AddEnvironmentColliders();
        GameObject setupRoot = new("WorkEscape_ThirdPersonOnly");
        Transform player = CreatePlayer(setupRoot.transform);
        player.position = FindPlayerStartPosition();
        DisableSceneCamerasExceptMain();
        ConnectFollowCamera();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Work Escape",
            "Third-person player objects were added. Press Play and test movement first.",
            "OK");
    }

    [MenuItem("Work Escape/Fix Third Person Basics In Current Scene")]
    public static void FixThirdPersonBasics()
    {
        AddEnvironmentColliders();
        ConnectFollowCamera();
        SnapPlayerToGround();
        DisableSceneCamerasExceptMain();
        DisableExtraAudioListeners();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Work Escape",
            "Added building colliders, snapped the player to ground, and reconnected the follow camera.",
            "OK");
    }

    [MenuItem("Work Escape/Cleanup Generated Setup")]
    public static void CleanupGeneratedSetup()
    {
        string[] generatedRoots =
        {
            "WorkEscape_Setup",
            "WorkEscape_ThirdPersonOnly",
            "Player",
            "PlayerFollowCamera"
        };

        foreach (string rootName in generatedRoots)
        {
            GameObject root = GameObject.Find(rootName);
            if (root != null)
            {
                Object.DestroyImmediate(root);
            }
        }

        RemoveDuplicateMainCameras();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private static void EnsureProjectFolders()
    {
        CreateFolder("Assets", "_");
        CreateFolder("Assets/_", "Scenes");
        CreateFolder("Assets/_", "Src");
        CreateFolder("Assets/_", "Editor");
        CreateFolder("Assets/_", "Prefabs");
    }

    private static void CreateFolder(string parent, string folder)
    {
        string path = $"{parent}/{folder}";
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, folder);
        }
    }

    private static void CreateSceneObjects()
    {
        GameObject existingSetup = GameObject.Find("WorkEscape_Setup");
        if (existingSetup != null)
        {
            Object.DestroyImmediate(existingSetup);
        }

        GameObject setupRoot = new("WorkEscape_Setup");

        Transform player = CreatePlayer(setupRoot.transform);
        Transform exitPoint = CreateExit(setupRoot.transform);
        ExitDoor exitDoor = CreateExitDoor(setupRoot.transform);
        CreateRobots(setupRoot.transform, exitPoint);
        CreateSecurityBot(setupRoot.transform, player);
        CreateGameManager(setupRoot.transform, exitDoor);
        CreateUI(setupRoot.transform);
        CreateNavMeshSurface(setupRoot.transform);
    }

    private static Transform CreatePlayer(Transform parent)
    {
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        GameObject player = playerPrefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab)
            : GameObject.CreatePrimitive(PrimitiveType.Capsule);

        player.name = "Player";
        player.tag = "Player";
        player.transform.SetParent(parent);
        player.transform.position = new Vector3(0f, 1f, 0f);

        if (player.GetComponent<PlayerInteraction>() == null)
        {
            // Added later when the upload mechanic is wired. Keep first milestone movement-only.
        }

        CreateCameraObjects(player.transform);
        return player.transform;
    }

    private static void CreateCameraObjects(Transform player)
    {
        GameObject mainCameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MainCameraPrefabPath);
        if (mainCameraPrefab != null)
        {
            GameObject camera = (GameObject)PrefabUtility.InstantiatePrefab(mainCameraPrefab);
            camera.name = "Main Camera";
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 3f, -5f);
        }

        GameObject followCameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FollowCameraPrefabPath);
        if (followCameraPrefab != null)
        {
            GameObject followCamera = (GameObject)PrefabUtility.InstantiatePrefab(followCameraPrefab);
            followCamera.name = "PlayerFollowCamera";
            Transform cameraRoot = FindDeepChild(player, "PlayerCameraRoot");
            AssignCinemachineTarget(followCamera, cameraRoot);
        }

        DisableExtraAudioListeners();
    }

    private static void AddEnvironmentColliders()
    {
        string[] environmentRoots = { "Demo_Grp", "Demo_CFW", "DemoRails" };

        foreach (string rootName in environmentRoots)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null)
            {
                continue;
            }

            foreach (MeshFilter meshFilter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (meshFilter.sharedMesh == null)
                {
                    continue;
                }

                if (meshFilter.GetComponent<Collider>() == null)
                {
                    MeshCollider collider = meshFilter.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = meshFilter.sharedMesh;
                }

                GameObjectUtility.SetStaticEditorFlags(
                    meshFilter.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(meshFilter.gameObject) | StaticEditorFlags.NavigationStatic);
            }
        }

        Physics.SyncTransforms();
    }

    private static Vector3 FindPlayerStartPosition()
    {
        Vector3[] candidates =
        {
            new(0f, 20f, 0f),
            new(0f, 20f, -8f),
            new(-6f, 20f, 0f),
            new(6f, 20f, 0f)
        };

        foreach (Vector3 candidate in candidates)
        {
            if (Physics.Raycast(candidate, Vector3.down, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.point + Vector3.up * 0.1f;
            }
        }

        return new Vector3(0f, 1f, 0f);
    }

    private static void SnapPlayerToGround()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            player = GameObject.Find("PlayerArmature");
        }

        if (player == null)
        {
            return;
        }

        Vector3 rayStart = player.transform.position + Vector3.up * 20f;
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore))
        {
            player.transform.position = hit.point + Vector3.up * 0.1f;
        }
    }

    private static void ConnectFollowCamera()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            player = GameObject.Find("PlayerArmature");
        }

        GameObject followCamera = GameObject.Find("PlayerFollowCamera");
        if (player == null || followCamera == null)
        {
            return;
        }

        Transform cameraRoot = FindDeepChild(player.transform, "PlayerCameraRoot");
        AssignCinemachineTarget(followCamera, cameraRoot);
    }

    private static Transform CreateExit(Transform parent)
    {
        GameObject exitRoot = new("Exit");
        exitRoot.transform.SetParent(parent);
        exitRoot.transform.position = new Vector3(10f, 0f, 0f);

        GameObject exitPoint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        exitPoint.name = "ExitPoint";
        exitPoint.transform.SetParent(exitRoot.transform);
        exitPoint.transform.localPosition = Vector3.zero;
        exitPoint.transform.localScale = Vector3.one * 0.5f;
        Object.DestroyImmediate(exitPoint.GetComponent<Collider>());

        GameObject winZone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        winZone.name = "WinZone";
        winZone.transform.SetParent(exitRoot.transform);
        winZone.transform.localPosition = new Vector3(0f, 1f, 0f);
        winZone.transform.localScale = new Vector3(3f, 2f, 3f);
        Collider winCollider = winZone.GetComponent<Collider>();
        winCollider.isTrigger = true;
        winZone.AddComponent<WinZone>();

        return exitPoint.transform;
    }

    private static ExitDoor CreateExitDoor(Transform parent)
    {
        GameObject doorRoot = new("ExitDoor_Setup");
        doorRoot.transform.SetParent(parent);
        doorRoot.transform.position = new Vector3(9f, 1f, 0f);

        GameObject closedLoc = new("ClosedLocation");
        closedLoc.transform.SetParent(doorRoot.transform);
        closedLoc.transform.localPosition = Vector3.zero;

        GameObject openLoc = new("OpenLocation");
        openLoc.transform.SetParent(doorRoot.transform);
        openLoc.transform.localPosition = new Vector3(0f, 3f, 0f);

        GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "ExitDoor";
        door.transform.SetParent(doorRoot.transform);
        door.transform.localPosition = Vector3.zero;
        door.transform.localScale = new Vector3(2f, 2f, 0.25f);

        ExitDoor exitDoor = door.AddComponent<ExitDoor>();
        SerializedObject serializedDoor = new(exitDoor);
        serializedDoor.FindProperty("closedLocation").objectReferenceValue = closedLoc.transform;
        serializedDoor.FindProperty("openLocation").objectReferenceValue = openLoc.transform;
        serializedDoor.ApplyModifiedProperties();

        return exitDoor;
    }

    private static void CreateRobots(Transform parent, Transform exitPoint)
    {
        GameObject robotsRoot = new("Robots");
        robotsRoot.transform.SetParent(parent);

        Vector3[] robotPositions =
        {
            new(-3f, 1f, 2f),
            new(3f, 1f, 3f),
            new(0f, 1f, 6f)
        };

        for (int i = 0; i < robotPositions.Length; i++)
        {
            GameObject robot = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            robot.name = $"Robot_{i + 1:00}";
            robot.transform.SetParent(robotsRoot.transform);
            robot.transform.position = robotPositions[i];

            NavMeshAgent agent = robot.AddComponent<NavMeshAgent>();
            agent.speed = 3.5f;
            agent.angularSpeed = 240f;
            agent.acceleration = 12f;

            FreeableRobot freeableRobot = robot.AddComponent<FreeableRobot>();
            SerializedObject serializedRobot = new(freeableRobot);
            serializedRobot.FindProperty("exitPoint").objectReferenceValue = exitPoint;
            SerializedProperty renderersProperty = serializedRobot.FindProperty("colorRenderers");
            renderersProperty.arraySize = 1;
            renderersProperty.GetArrayElementAtIndex(0).objectReferenceValue = robot.GetComponent<Renderer>();
            serializedRobot.ApplyModifiedProperties();
        }
    }

    private static void CreateSecurityBot(Transform parent, Transform player)
    {
        GameObject security = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        security.name = "SecurityBot";
        security.transform.SetParent(parent);
        security.transform.position = new Vector3(-6f, 1f, -4f);
        security.GetComponent<Renderer>().sharedMaterial.color = Color.red;

        NavMeshAgent agent = security.AddComponent<NavMeshAgent>();
        agent.speed = 4f;
        agent.angularSpeed = 360f;
        agent.acceleration = 16f;

        Transform[] patrolPoints = new Transform[3];
        Vector3[] patrolPositions =
        {
            new(-6f, 0f, -4f),
            new(6f, 0f, -4f),
            new(6f, 0f, 6f)
        };

        GameObject patrolRoot = new("SecurityPatrolPoints");
        patrolRoot.transform.SetParent(parent);

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            GameObject point = new($"PatrolPoint_{i + 1:00}");
            point.transform.SetParent(patrolRoot.transform);
            point.transform.position = patrolPositions[i];
            patrolPoints[i] = point.transform;
        }

        SecurityBotAI securityBot = security.AddComponent<SecurityBotAI>();
        SerializedObject serializedSecurity = new(securityBot);
        serializedSecurity.FindProperty("player").objectReferenceValue = player;
        SerializedProperty patrolProperty = serializedSecurity.FindProperty("patrolPoints");
        patrolProperty.arraySize = patrolPoints.Length;

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            patrolProperty.GetArrayElementAtIndex(i).objectReferenceValue = patrolPoints[i];
        }

        serializedSecurity.ApplyModifiedProperties();
    }

    private static void CreateGameManager(Transform parent, ExitDoor exitDoor)
    {
        GameObject gameManagerObject = new("GameManager");
        gameManagerObject.transform.SetParent(parent);
        GameManager gameManager = gameManagerObject.AddComponent<GameManager>();

        SerializedObject serializedManager = new(gameManager);
        serializedManager.FindProperty("exitDoor").objectReferenceValue = exitDoor;
        serializedManager.ApplyModifiedProperties();
    }

    private static void CreateUI(Transform parent)
    {
        GameObject eventSystemObject = new("EventSystem");
        eventSystemObject.transform.SetParent(parent);
        eventSystemObject.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
        eventSystemObject.AddComponent<StandaloneInputModule>();
#endif

        GameObject canvasObject = new("Canvas");
        canvasObject.transform.SetParent(parent);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        GameUI gameUI = canvasObject.AddComponent<GameUI>();
        TextMeshProUGUI counterText = CreateText(canvasObject.transform, "FreedRobotsText", "Robots freed 0/3", new Vector2(20f, -20f));
        TextMeshProUGUI messageText = CreateText(canvasObject.transform, "MessageText", "", new Vector2(20f, -60f));
        Slider uploadSlider = CreateSlider(canvasObject.transform);
        GameObject gameOverPanel = CreatePanel(canvasObject.transform, "GameOverPanel", "Caught by security.");
        GameObject winPanel = CreatePanel(canvasObject.transform, "WinPanel", "Escape successful.");

        SerializedObject serializedUI = new(gameUI);
        serializedUI.FindProperty("freedRobotsText").objectReferenceValue = counterText;
        serializedUI.FindProperty("messageText").objectReferenceValue = messageText;
        serializedUI.FindProperty("uploadProgressSlider").objectReferenceValue = uploadSlider;
        serializedUI.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        serializedUI.FindProperty("winPanel").objectReferenceValue = winPanel;
        serializedUI.ApplyModifiedProperties();
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, Vector2 anchoredPosition)
    {
        GameObject textObject = new(name);
        textObject.transform.SetParent(parent);
        TextMeshProUGUI textComponent = textObject.AddComponent<TextMeshProUGUI>();
        textComponent.text = text;
        textComponent.fontSize = 28f;
        textComponent.color = Color.white;

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(600f, 40f);

        return textComponent;
    }

    private static Slider CreateSlider(Transform parent)
    {
        GameObject sliderObject = new("UploadProgressSlider");
        sliderObject.transform.SetParent(parent);
        Slider slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;

        RectTransform rect = sliderObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 40f);
        rect.sizeDelta = new Vector2(320f, 24f);

        return slider;
    }

    private static GameObject CreatePanel(Transform parent, string name, string message)
    {
        GameObject panel = new(name);
        panel.transform.SetParent(parent);
        Image image = panel.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.75f);

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI label = CreateText(panel.transform, $"{name}Text", message, Vector2.zero);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0.5f, 0.5f);
        labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.sizeDelta = new Vector2(700f, 80f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 42f;

        panel.SetActive(false);
        return panel;
    }

    private static void CreateNavMeshSurface(Transform parent)
    {
        GameObject navMeshObject = new("NavMeshSurface");
        navMeshObject.transform.SetParent(parent);
        navMeshObject.AddComponent<NavMeshSurface>();
    }

    private static void RemoveDuplicateMainCameras()
    {
        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
        bool keptFirstMainCamera = false;

        foreach (Camera camera in cameras)
        {
            if (!camera.CompareTag("MainCamera"))
            {
                continue;
            }

            if (!keptFirstMainCamera)
            {
                keptFirstMainCamera = true;
                continue;
            }

            Object.DestroyImmediate(camera.gameObject);
        }
    }

    private static Transform FindDeepChild(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName)
            {
                return child;
            }

            Transform result = FindDeepChild(child, childName);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    private static void AssignCinemachineTarget(GameObject followCamera, Transform target)
    {
        if (target == null)
        {
            return;
        }

        MonoBehaviour[] behaviours = followCamera.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour == null)
            {
                continue;
            }

            SerializedObject serializedObject = new(behaviour);
            SerializedProperty followProperty = serializedObject.FindProperty("m_Follow");
            SerializedProperty lookAtProperty = serializedObject.FindProperty("m_LookAt");

            if (followProperty != null)
            {
                followProperty.objectReferenceValue = target;
            }

            if (lookAtProperty != null)
            {
                lookAtProperty.objectReferenceValue = target;
            }

            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(behaviour);
        }
    }

    private static void DisableSceneCamerasExceptMain()
    {
        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
        Camera mainCamera = null;

        foreach (Camera camera in cameras)
        {
            if (camera.name == "Main Camera")
            {
                mainCamera = camera;
                break;
            }
        }

        if (mainCamera == null && cameras.Length > 0)
        {
            mainCamera = cameras[0];
            mainCamera.name = "Main Camera";
        }

        foreach (Camera camera in cameras)
        {
            bool isMain = camera == mainCamera;
            camera.enabled = isMain;
            camera.tag = isMain ? "MainCamera" : "Untagged";
        }
    }

    private static void DisableExtraAudioListeners()
    {
        AudioListener[] listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        AudioListener mainListener = null;

        foreach (AudioListener listener in listeners)
        {
            if (listener.CompareTag("MainCamera"))
            {
                mainListener = listener;
                continue;
            }
        }

        foreach (AudioListener listener in listeners)
        {
            listener.enabled = listener == mainListener;
        }
    }
}
