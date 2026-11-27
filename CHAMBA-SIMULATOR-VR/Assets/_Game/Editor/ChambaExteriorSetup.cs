using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds a reversible exterior dressing pass without rebuilding the worksite.</summary>
public static class ChambaExteriorSetup
{
    private const string RootName = "ExteriorEnvironment";
    private const string MaterialFolder = "Assets/_Game/Materials";

    [MenuItem("Chamba Simulator/Build Exterior Around Site")]
    private static void BuildExterior()
    {
        Scene scene = SceneManager.GetActiveScene();
        Terrain terrain = Object.FindAnyObjectByType<Terrain>();
        if (!scene.IsValid() || terrain == null || terrain.terrainData == null || GameObject.Find("Perimeter") == null)
        {
            Debug.LogError("Exterior setup stopped: open the construction scene with its Terrain and Perimeter first.");
            return;
        }

        GameObject oldRoot = GameObject.Find(RootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build exterior around site");
        Material asphalt = FindMaterial("MAT_DarkSteel", new Color(0.15f, 0.18f, 0.19f));
        Material earth = FindMaterial("MAT_DryAggregate", new Color(0.62f, 0.49f, 0.31f));
        Material cloud = FindMaterial("MAT_SignWhite", new Color(0.92f, 0.91f, 0.86f));
        Material yellow = FindMaterial("MAT_SafetyYellow", new Color(0.91f, 0.70f, 0.12f));
        Material steel = FindMaterial("MAT_DarkSteel", new Color(0.15f, 0.18f, 0.19f));
        Material orange = FindMaterial("MAT_SafetyOrange", new Color(0.83f, 0.30f, 0.10f));

        BuildSafetyGround(root.transform, terrain);
        BuildEntranceRoad(root.transform, terrain, asphalt, yellow);
        BuildPlayableBoundary(root.transform, steel, yellow, orange);
        BuildBackdrop(root.transform, earth);
        BuildClouds(root.transform, cloud);

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ExteriorEnvironment built and saved: broad safety ground, entrance road, distant earth mounds, and stylized clouds.");
    }

    private static void BuildSafetyGround(Transform parent, Terrain terrain)
    {
        Vector3 size = Vector3.Scale(terrain.terrainData.size, terrain.transform.lossyScale);
        Vector3 center = terrain.transform.position + size * 0.5f;
        const float thickness = 0.5f;
        float top = terrain.transform.position.y - 0.12f;
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "ExteriorSafetyGround";
        ground.transform.SetParent(parent, true);
        ground.transform.position = new Vector3(center.x, top - thickness * 0.5f, center.z);
        ground.transform.localScale = new Vector3(size.x + 120f, thickness, size.z + 120f);
        // Keep only the BoxCollider. The surface stays below the existing terrain.
        Object.DestroyImmediate(ground.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(ground.GetComponent<MeshFilter>());
    }

    private static void BuildEntranceRoad(Transform parent, Terrain terrain, Material asphalt, Material yellow)
    {
        float groundY = terrain.SampleHeight(new Vector3(0f, 0f, -24f)) + terrain.transform.position.y;
        // Keep the approach road inside the new south boundary instead of leading out of the playable map.
        CreateBox("AccessRoad", parent, new Vector3(0f, groundY + 0.025f, -24.5f), new Vector3(8f, 0.10f, 13f), asphalt);
        CreateBox("RoadEdge_Left", parent, new Vector3(-3.78f, groundY + 0.082f, -24.5f), new Vector3(0.12f, 0.012f, 12f), yellow);
        CreateBox("RoadEdge_Right", parent, new Vector3(3.78f, groundY + 0.082f, -24.5f), new Vector3(0.12f, 0.012f, 12f), yellow);
        CreateBox("RoadMarking_1", parent, new Vector3(0f, groundY + 0.083f, -22.5f), new Vector3(0.18f, 0.012f, 2.2f), yellow);
        CreateBox("RoadMarking_2", parent, new Vector3(0f, groundY + 0.083f, -27f), new Vector3(0.18f, 0.012f, 2.2f), yellow);
    }

    private static void BuildPlayableBoundary(Transform parent, Material steel, Material yellow, Material orange)
    {
        // The outer fence surrounds the existing worksite and spawn, while the south gate remains untouched.
        const float halfExtent = 32f;
        const float southZ = -31f;
        const float northZ = 32f;
        const float fenceHeight = 2.8f;
        const float thickness = 0.28f;
        const float fenceGround = -0.12f;

        BuildFenceSide("Boundary_West", new Vector3(-halfExtent, fenceGround, (southZ + northZ) * 0.5f), northZ - southZ, true, fenceHeight, thickness, parent, steel, yellow, orange);
        BuildFenceSide("Boundary_East", new Vector3(halfExtent, fenceGround, (southZ + northZ) * 0.5f), northZ - southZ, true, fenceHeight, thickness, parent, steel, yellow, orange);
        BuildFenceSide("Boundary_South", new Vector3(0f, fenceGround, southZ), halfExtent * 2f, false, fenceHeight, thickness, parent, steel, yellow, orange);
        BuildFenceSide("Boundary_North", new Vector3(0f, fenceGround, northZ), halfExtent * 2f, false, fenceHeight, thickness, parent, steel, yellow, orange);
    }

    private static void BuildFenceSide(string name, Vector3 baseCenter, float length, bool alongZ, float height, float thickness, Transform parent, Material steel, Material yellow, Material orange)
    {
        Vector3 axis = alongZ ? Vector3.forward : Vector3.right;
        float yCenter = baseCenter.y + height * 0.5f;
        Vector3 center = new Vector3(baseCenter.x, yCenter, baseCenter.z);
        Quaternion rotation = alongZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;

        GameObject colliderObject = new GameObject(name + "_Blocker");
        colliderObject.transform.SetParent(parent, true);
        colliderObject.transform.position = center;
        colliderObject.transform.rotation = rotation;
        BoxCollider blocker = colliderObject.AddComponent<BoxCollider>();
        blocker.size = new Vector3(length, height, thickness);

        float spacing = 3f;
        int postCount = Mathf.CeilToInt(length / spacing);
        for (int i = 0; i <= postCount; i++)
        {
            float distance = Mathf.Min(-length * 0.5f + i * spacing, length * 0.5f);
            Vector3 offset = axis * distance;
            CreateBox(name + "_Post_" + i, parent, baseCenter + offset + Vector3.up * (height * 0.5f), new Vector3(0.16f, height, 0.16f), steel);
        }

        Vector3 railSize = alongZ ? new Vector3(0.14f, 0.14f, length) : new Vector3(length, 0.14f, 0.14f);
        CreateBox(name + "_TopRail", parent, baseCenter + Vector3.up * (height - 0.12f), railSize, yellow);
        CreateBox(name + "_MidRail", parent, baseCenter + Vector3.up * 1.55f, railSize, steel);
        CreateBox(name + "_BottomRail", parent, baseCenter + Vector3.up * 0.12f, railSize, steel);

        for (int i = 0; i < postCount; i++)
        {
            float panelLength = Mathf.Min(spacing, length - i * spacing) - 0.24f;
            if (panelLength <= 0f) continue;
            float distance = -length * 0.5f + i * spacing + panelLength * 0.5f + 0.12f;
            Vector3 offset = axis * distance;
            Vector3 panelSize = alongZ ? new Vector3(0.08f, 0.9f, panelLength) : new Vector3(panelLength, 0.9f, 0.08f);
            CreateBox(name + "_SafetyPanel_" + i, parent, baseCenter + offset + Vector3.up * 0.82f, panelSize, orange);
        }
    }

    private static void BuildBackdrop(Transform parent, Material earth)
    {
        // Low rounded mounds frame the horizon while leaving a clear route outside the gate.
        CreateMound("BackdropMound_West", parent, new Vector3(-58f, 2.2f, -42f), new Vector3(24f, 5.5f, 19f), earth);
        CreateMound("BackdropMound_WestFar", parent, new Vector3(-82f, 2f, 3f), new Vector3(25f, 5f, 22f), earth);
        CreateMound("BackdropMound_East", parent, new Vector3(60f, 2.4f, -42f), new Vector3(26f, 6f, 21f), earth);
        CreateMound("BackdropMound_EastFar", parent, new Vector3(84f, 2.1f, 13f), new Vector3(28f, 5.2f, 24f), earth);
        CreateMound("BackdropMound_NorthWest", parent, new Vector3(-52f, 2f, 57f), new Vector3(26f, 5f, 22f), earth);
        CreateMound("BackdropMound_NorthEast", parent, new Vector3(55f, 2.1f, 61f), new Vector3(29f, 5.4f, 24f), earth);
    }

    private static void BuildClouds(Transform parent, Material cloud)
    {
        CreateCloud("Cloud_SouthWest", parent, new Vector3(-28f, 27f, -46f), 1.0f, cloud);
        CreateCloud("Cloud_SouthEast", parent, new Vector3(33f, 31f, -51f), 1.15f, cloud);
        CreateCloud("Cloud_West", parent, new Vector3(-48f, 35f, -3f), 1.2f, cloud);
        CreateCloud("Cloud_East", parent, new Vector3(51f, 30f, 7f), 0.95f, cloud);
        CreateCloud("Cloud_NorthWest", parent, new Vector3(-33f, 39f, 47f), 1.1f, cloud);
        CreateCloud("Cloud_NorthEast", parent, new Vector3(38f, 35f, 54f), 1.25f, cloud);
    }

    private static void CreateMound(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mound.name = name;
        mound.transform.SetParent(parent, true);
        mound.transform.position = position;
        mound.transform.localScale = scale;
        mound.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(mound.GetComponent<Collider>());
    }

    private static void CreateCloud(string name, Transform parent, Vector3 position, float size, Material material)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent, true);
        group.transform.position = position;
        Vector3[] offsets =
        {
            new Vector3(-3.3f, 0f, 0f), new Vector3(-1.25f, 0.8f, 0f),
            new Vector3(1.0f, 0.9f, 0f), new Vector3(3.1f, 0.1f, 0f),
            new Vector3(-0.25f, -0.45f, 0f)
        };
        Vector3[] scales =
        {
            new Vector3(4.0f, 2.0f, 2.3f), new Vector3(4.1f, 2.8f, 2.7f),
            new Vector3(4.8f, 3.2f, 2.9f), new Vector3(4.4f, 2.2f, 2.6f),
            new Vector3(5.7f, 2.1f, 2.9f)
        };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            puff.name = "Puff_" + (i + 1);
            puff.transform.SetParent(group.transform, false);
            puff.transform.localPosition = offsets[i] * size;
            puff.transform.localScale = scales[i] * size;
            Renderer renderer = puff.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Object.DestroyImmediate(puff.GetComponent<Collider>());
        }
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, true);
        box.transform.position = position;
        box.transform.localScale = scale;
        box.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(box.GetComponent<Collider>());
        return box;
    }

    private static Material FindMaterial(string name, Color fallback)
    {
        string[] guids = AssetDatabase.FindAssets(name + " t:Material", new[] { MaterialFolder });
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = name, color = fallback };
        AssetDatabase.CreateAsset(material, MaterialFolder + "/" + name + ".mat");
        return material;
    }
}
