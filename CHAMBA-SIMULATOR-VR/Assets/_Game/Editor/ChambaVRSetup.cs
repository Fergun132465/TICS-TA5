using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class ChambaVRSetup
{
    private const string ScenePath = "Assets/ConstructionSite_Pillars.unity";
    private const string OriginPrefabPath = "Assets/XRI/StarterAssets/Prefabs/XR Origin (XR Rig).prefab";
    private const string InputActionsPath = "Assets/XRI/StarterAssets/XRI Default Input Actions.inputactions";

    [MenuItem("Chamba Simulator/Configure VR Rig")]
    public static void ConfigureVRRig()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogError($"Open {ScenePath} before running the VR setup.");
            return;
        }

        GameObject player = GameObject.Find("Player");
        Transform spawn = GameObject.Find("PlayerSpawnPoint")?.transform;
        GameObject canvasObject = GameObject.Find("GameCanvas");
        if (player == null || spawn == null || canvasObject == null)
        {
            Debug.LogError("VR setup stopped: Player, PlayerSpawnPoint, or GameCanvas is missing.");
            return;
        }

        GameObject rig = GameObject.Find("XR Origin (XR Rig)");
        if (rig == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OriginPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"XR Origin prefab not found at {OriginPrefabPath}.");
                return;
            }
            rig = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            Undo.RegisterCreatedObjectUndo(rig, "Create XR Origin");
        }

        rig.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
        XROrigin origin = rig.GetComponent<XROrigin>();
        if (origin == null || origin.Camera == null)
        {
            Debug.LogError("VR setup stopped: the Starter Assets XR Origin has no tracked camera.");
            return;
        }

        Camera xrCamera = origin.Camera;
        xrCamera.gameObject.name = "Main Camera (XR)";
        xrCamera.gameObject.tag = "MainCamera";
        xrCamera.enabled = true;
        AudioListener xrListener = xrCamera.GetComponent<AudioListener>();
        if (xrListener == null) Undo.AddComponent<AudioListener>(xrCamera.gameObject);
        else xrListener.enabled = true;

        if (origin.CameraFloorOffsetObject != null)
            origin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0f, 1.65f, 0f);

        CharacterController characterController = rig.GetComponent<CharacterController>();
        if (characterController != null)
        {
            characterController.height = 1.8f;
            characterController.radius = 0.28f;
            characterController.center = new Vector3(0f, 0.9f, 0f);
            characterController.stepOffset = 0.3f;
        }

        foreach (PlayerMovement component in player.GetComponents<PlayerMovement>()) component.enabled = false;
        foreach (PlayerLook component in player.GetComponents<PlayerLook>()) component.enabled = false;
        foreach (PlayerInteraction component in player.GetComponents<PlayerInteraction>()) component.enabled = false;
        CharacterController oldController = player.GetComponent<CharacterController>();
        if (oldController != null) oldController.enabled = false;
        GameObject oldCamera = GameObject.Find("PlayerCamera");
        if (oldCamera != null) oldCamera.SetActive(false);

        XRInteractionManager interactionManager = Object.FindAnyObjectByType<XRInteractionManager>();
        if (interactionManager == null)
        {
            GameObject managerObject = new GameObject("XR Interaction Manager");
            Undo.RegisterCreatedObjectUndo(managerObject, "Create XR Interaction Manager");
            interactionManager = Undo.AddComponent<XRInteractionManager>(managerObject);
        }

        ConfigureLocomotion(rig);
        Transform rightController = rig.transform.Find("Right Controller");
        if (rightController == null)
            rightController = rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>(true).FirstOrDefault()?.transform;
        if (rightController == null)
        {
            Debug.LogError("VR setup stopped: no right controller or XR ray interactor was found in the Starter Assets rig.");
            return;
        }

        Transform holdPoint = rightController.Find("HoldPoint");
        if (holdPoint == null)
        {
            GameObject holdPointObject = new GameObject("HoldPoint");
            Undo.RegisterCreatedObjectUndo(holdPointObject, "Create right-hand hold point");
            holdPoint = holdPointObject.transform;
            holdPoint.SetParent(rightController, false);
            holdPoint.localPosition = new Vector3(0.1f, -0.12f, 0.16f);
            holdPoint.localRotation = Quaternion.identity;
        }

        EquipmentController equipment = player.GetComponent<EquipmentController>();
        if (equipment != null)
        {
            SetObjectReference(equipment, "holdPoint", holdPoint);
            SetVector3(equipment, "shovelLocalPosition", new Vector3(0f, -0.1f, 0.12f));
            SetVector3(equipment, "shovelLocalRotation", new Vector3(0f, 0f, -8f));
            SetVector3(equipment, "bucketLocalPosition", new Vector3(0f, -0.1f, 0.12f));
            SetVector3(equipment, "bucketLocalRotation", Vector3.zero);
        }

        GameObject[] targets =
        {
            FindPath("Environment/EngineerOffice/Engineer"),
            FindPath("Environment/ToolStation/Shovel"),
            FindPath("Environment/ConcreteMixingArea/Bucket"),
            FindPath("Environment/ConcreteMixingArea/DryMixVisual"),
            FindPath("Environment/ConcreteMixingArea/WetMixVisual")
        };
        if (targets.Any(target => target == null))
        {
            Debug.LogError("VR setup stopped: an existing engineer, shovel, bucket, or concrete interaction target could not be found.");
            return;
        }
        foreach (GameObject target in targets) ConfigureInteractable(target, interactionManager);

        VRPlayerGate gate = rig.GetComponent<VRPlayerGate>();
        if (gate == null) gate = Undo.AddComponent<VRPlayerGate>(rig);

        ConfigureEventSystem();
        ConfigureWorldSpaceCanvas(canvasObject, xrCamera);
        GameObject crosshair = GameObject.Find("Crosshair");
        if (crosshair != null) crosshair.SetActive(false);

        EditorUtility.SetDirty(rig);
        EditorUtility.SetDirty(player);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = rig;
        Debug.Log("Chamba Simulator VR rig configured: Starter Assets XR Origin, tracked controllers, continuous locomotion, XR rays, and world-space UI.");
    }

    private static void ConfigureLocomotion(GameObject rig)
    {
        foreach (LocomotionProvider provider in rig.GetComponentsInChildren<LocomotionProvider>(true))
        {
            string typeName = provider.GetType().Name;
            if (typeName.Contains("SnapTurn") || typeName.Contains("Teleport") || typeName.Contains("GrabMove"))
                provider.enabled = false;
        }
    }

    private static void ConfigureInteractable(GameObject target, XRInteractionManager manager)
    {
        Collider collider = target.GetComponent<Collider>();
        if (collider == null) collider = target.GetComponentInChildren<Collider>(true);
        if (collider == null)
        {
            BoxCollider box = Undo.AddComponent<BoxCollider>(target);
            box.size = Vector3.one;
            collider = box;
        }

        UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable xrInteractable = target.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
        if (xrInteractable == null) xrInteractable = Undo.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>(target);
        xrInteractable.interactionManager = manager;
        xrInteractable.colliders.Clear();
        xrInteractable.colliders.Add(collider);
        if (target.GetComponent<VRInteractionBridge>() == null)
            Undo.AddComponent<VRInteractionBridge>(target);
        EditorUtility.SetDirty(target);
    }

    private static void ConfigureEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(eventSystemObject, "Create XR EventSystem");
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        InputSystemUIInputModule oldModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        XRUIInputModule xrModule = eventSystem.GetComponent<XRUIInputModule>();
        if (xrModule == null) xrModule = Undo.AddComponent<XRUIInputModule>(eventSystem.gameObject);

        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (actions != null)
        {
            xrModule.pointAction = FindActionReference(actions, "XRI UI/Point");
            xrModule.leftClickAction = FindActionReference(actions, "XRI UI/Click");
            xrModule.middleClickAction = FindActionReference(actions, "XRI UI/MiddleClick");
            xrModule.rightClickAction = FindActionReference(actions, "XRI UI/RightClick");
            xrModule.scrollWheelAction = FindActionReference(actions, "XRI UI/ScrollWheel");
            xrModule.navigateAction = FindActionReference(actions, "XRI UI/Navigate");
            xrModule.submitAction = FindActionReference(actions, "XRI UI/Submit");
            xrModule.cancelAction = FindActionReference(actions, "XRI UI/Cancel");
        }
        if (oldModule != null) Object.DestroyImmediate(oldModule);
        StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null) Object.DestroyImmediate(legacyModule);
        EditorUtility.SetDirty(eventSystem);
    }

    private static InputActionReference FindActionReference(InputActionAsset asset, string path)
    {
        InputAction action = asset.FindAction(path, false);
        if (action == null) return null;

        InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
            .OfType<InputActionReference>()
            .FirstOrDefault(candidate => candidate.action == action);
        if (reference != null) return reference;

        reference = InputActionReference.Create(action);
        reference.name = action.name + " Reference";
        AssetDatabase.AddObjectToAsset(reference, asset);
        EditorUtility.SetDirty(asset);
        return reference;
    }

    private static void ConfigureWorldSpaceCanvas(GameObject canvasObject, Camera camera)
    {
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null) return;
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.sortingOrder = 10;

        canvasObject.transform.SetParent(camera.transform, false);
        canvasObject.transform.localPosition = new Vector3(0f, 0f, 1.35f);
        // The canvas must face the direction of XR UI rays; rotating it 180 degrees
        // mirrors the content and causes TrackedDeviceGraphicRaycaster to reject hits.
        canvasObject.transform.localRotation = Quaternion.identity;
        canvasObject.transform.localScale = Vector3.one * 0.00055f;

        GraphicRaycaster oldRaycaster = canvasObject.GetComponent<GraphicRaycaster>();
        TrackedDeviceGraphicRaycaster trackedRaycaster = canvasObject.GetComponent<TrackedDeviceGraphicRaycaster>();
        if (trackedRaycaster == null) trackedRaycaster = Undo.AddComponent<TrackedDeviceGraphicRaycaster>(canvasObject);
        if (oldRaycaster != null) Object.DestroyImmediate(oldRaycaster);

        Transform cvPanel = canvasObject.transform.Find("CVPanel");
        if (cvPanel != null)
        {
            cvPanel.localScale = Vector3.one * 2f;
            cvPanel.gameObject.SetActive(false);
        }
        EditorUtility.SetDirty(canvasObject);
    }

    private static GameObject FindPath(string path)
    {
        string[] parts = path.Split('/');
        GameObject root = GameObject.Find(parts[0]);
        if (root == null) return null;
        Transform current = root.transform;
        for (int i = 1; i < parts.Length; i++)
        {
            current = current.Find(parts[i]);
            if (current == null) return null;
        }
        return current.gameObject;
    }

    private static void SetObjectReference(Object target, string propertyName, Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null) return;
        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void SetVector3(Object target, string propertyName, Vector3 value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null) return;
        property.vector3Value = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }
}
