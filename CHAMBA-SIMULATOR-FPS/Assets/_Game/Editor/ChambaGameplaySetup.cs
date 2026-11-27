using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class ChambaGameplaySetup
{
    [MenuItem("Chamba Simulator/Configure Work Cycle")]
    public static void ConfigureWorkCycle()
    {
        GameObject player = GameObject.Find("Player");
        GameObject canvasObject = GameObject.Find("GameCanvas");
        GameObject cvPanel = canvasObject != null ? canvasObject.transform.Find("CVPanel")?.gameObject : GameObject.Find("CVPanel");
        GameObject engineer = FindPath("Environment/EngineerOffice/Engineer");
        GameObject shovel = FindPath("Environment/ToolStation/Shovel");
        GameObject bucket = FindPath("Environment/ConcreteMixingArea/Bucket");
        GameObject dryMix = FindPath("Environment/ConcreteMixingArea/DryMixVisual");
        GameObject wetMix = FindPath("Environment/ConcreteMixingArea/WetMixVisual");
        Transform holdPoint = FindPath("Player/PlayerCamera/HoldPoint")?.transform;
        Transform shovelRest = GameObject.Find("ShovelRestPoint")?.transform;
        Transform bucketSpawn = GameObject.Find("BucketSpawnPoint")?.transform;
        TMP_Text objective = GameObject.Find("ObjectiveText")?.GetComponent<TMP_Text>();
        TMP_Text prompt = GameObject.Find("InteractionText")?.GetComponent<TMP_Text>();

        if (player == null || canvasObject == null || cvPanel == null || engineer == null || shovel == null || bucket == null || dryMix == null || wetMix == null || holdPoint == null)
        {
            Debug.LogError("No se encontraron todos los objetos requeridos en ConstructionSite_Pillars. No se modificó la escena.");
            return;
        }

        WorkManager manager = GetOrAdd<WorkManager>(player);
        EquipmentController equipment = GetOrAdd<EquipmentController>(player);
        GameUI ui = GetOrAdd<GameUI>(canvasObject);
        ui.ConfigureReferences(cvPanel, objective, prompt);
        EditorUtility.SetDirty(ui);

        Transform spawn = GameObject.Find("PlayerSpawnPoint")?.transform;
        if (spawn != null) player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);

        Camera camera = GameObject.Find("PlayerCamera")?.GetComponent<Camera>();
        PlayerInteraction playerInteraction = player.GetComponent<PlayerInteraction>();
        if (playerInteraction == null) playerInteraction = player.AddComponent<PlayerInteraction>();
        SetSerialized(playerInteraction, "playerCamera", camera);
        PlayerLook look = player.GetComponent<PlayerLook>();
        SetSerialized(look, "playerCamera", GameObject.Find("PlayerCamera")?.transform);

        EnsureCollider(shovel, new Vector3(0.7f, 1.2f, 0.7f), Vector3.zero);
        ShovelPickupInteraction shovelInteraction = GetOrAdd<ShovelPickupInteraction>(shovel);

        // The imported bucket mesh uses large local vertex coordinates under a small root scale.
        EnsureCollider(bucket, new Vector3(48f, 40f, 44f), new Vector3(0f, 22.5f, 0f));
        BucketPickupInteraction bucketInteraction = GetOrAdd<BucketPickupInteraction>(bucket);

        EnsureCollider(engineer, new Vector3(0.9f, 1f, 0.9f), new Vector3(0f, 0.5f, 0f));
        EngineerInteraction engineerInteraction = GetOrAdd<EngineerInteraction>(engineer);
        SetSerialized(engineerInteraction, "dryMixVisual", dryMix);
        SetSerialized(engineerInteraction, "wetMixVisual", wetMix);

        EnsureCollider(dryMix, new Vector3(1f, 1f, 1f), Vector3.zero);
        ConcreteMixerInteraction mixer = GetOrAdd<ConcreteMixerInteraction>(dryMix);
        SetSerialized(mixer, "mixDuration", 5f);
        SetSerialized(mixer, "shovelVisual", shovel.transform);
        SetSerialized(mixer, "dryMixVisual", dryMix);
        SetSerialized(mixer, "wetMixVisual", wetMix);

        EnsureCollider(wetMix, new Vector3(1f, 1f, 1f), Vector3.zero);
        GetOrAdd<ConcreteFillInteraction>(wetMix);

        GameObject concreteFill = CreateBucketFill(bucket.transform);
        SetSerialized(equipment, "holdPoint", holdPoint);
        SetSerialized(equipment, "shovelRestPoint", shovelRest);
        SetSerialized(equipment, "bucketSpawnPoint", bucketSpawn);
        SetSerialized(equipment, "shovelObject", shovel);
        SetSerialized(equipment, "bucketObject", bucket);
        SetSerialized(equipment, "filledConcreteVisual", concreteFill);

        cvPanel.SetActive(false);
        ConfigureCanvas(canvasObject);
        ConfigureEventSystem();
        AddActiveSceneToBuildSettings();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Selection.activeGameObject = player;
        Debug.Log("Chamba Simulator: CV, HUD, interacciones y ciclo de trabajo configurados.");
    }

    private static GameObject FindPath(string path)
    {
        GameObject root = GameObject.Find(path.Split('/')[0]);
        if (root == null) return null;
        Transform current = root.transform;
        string[] parts = path.Split('/');
        for (int i = 1; i < parts.Length; i++)
        {
            current = current.Find(parts[i]);
            if (current == null) return null;
        }
        return current.gameObject;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(target);
    }

    private static void SetSerialized(Object target, string propertyName, Object value)
    {
        if (target == null) return;
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(propertyName);
        if (property == null) return;
        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void SetSerialized(Object target, string propertyName, float value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(propertyName);
        if (property == null) return;
        property.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void EnsureCollider(GameObject target, Vector3 size, Vector3 center)
    {
        Collider collider = target.GetComponent<Collider>();
        if (collider == null) collider = Undo.AddComponent<BoxCollider>(target);
        if (collider is BoxCollider box)
        {
            box.size = size;
            box.center = center;
            box.isTrigger = false;
        }
    }

    private static GameObject CreateBucketFill(Transform bucket)
    {
        Transform current = bucket.Find("FilledConcreteVisual");
        GameObject fill;
        if (current != null)
        {
            fill = current.gameObject;
        }
        else
        {
            fill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Undo.RegisterCreatedObjectUndo(fill, "Create bucket concrete visual");
            fill.name = "FilledConcreteVisual";
            fill.transform.SetParent(bucket, false);
            Object.DestroyImmediate(fill.GetComponent<Collider>());
        }

        // The imported bucket mesh is about 45 units tall and is scaled down by its parent.
        // Keep the concrete surface just below the rim and inside the bowl walls.
        fill.transform.localPosition = new Vector3(0f, 38.5f, 0f);
        fill.transform.localRotation = Quaternion.identity;
        fill.transform.localScale = new Vector3(40f, 2f, 40f);
        Material wetMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/MAT_WetConcrete.mat");
        if (wetMaterial != null) fill.GetComponent<Renderer>().sharedMaterial = wetMaterial;
        fill.SetActive(false);
        return fill;
    }

    private static void ConfigureCanvas(GameObject canvasObject)
    {
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas != null) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(canvasObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        if (canvasObject.GetComponent<GraphicRaycaster>() == null) Undo.AddComponent<GraphicRaycaster>(canvasObject);
    }

    private static void ConfigureEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Create Input System EventSystem");
        }
        else if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
        {
            Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
        }
    }

    private static void AddActiveSceneToBuildSettings()
    {
        string path = SceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(path)) return;
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        foreach (EditorBuildSettingsScene scene in scenes)
            if (scene.path == path) return;
        var updated = new EditorBuildSettingsScene[scenes.Length + 1];
        scenes.CopyTo(updated, 0);
        updated[scenes.Length] = new EditorBuildSettingsScene(path, true);
        EditorBuildSettings.scenes = updated;
    }
}

[InitializeOnLoad]
public static class ChambaGameplayAutoSetup
{
    private static readonly string SetupKey = "ChambaGameplaySetup_" + Application.dataPath;

    static ChambaGameplayAutoSetup()
    {
        EditorApplication.delayCall += RunOnceForActiveScene;
    }

    private static void RunOnceForActiveScene()
    {
        if (EditorApplication.isPlaying || EditorPrefs.GetBool(SetupKey, false)) return;
        if (SceneManager.GetActiveScene().path != "Assets/ConstructionSite_Pillars.unity") return;
        ChambaGameplaySetup.ConfigureWorkCycle();
        EditorPrefs.SetBool(SetupKey, true);
    }
}
