using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChambaSceneBuilder
{
    private const string Root = "Assets/_Game";
    private const string MaterialsPath = Root + "/Materials";
    private const string PrefabsPath = Root + "/Prefabs";
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static Terrain terrain;
    private static Material warmConstructionPalette;

    [MenuItem("Chamba Simulator/Build Construction Site")]
    private static void BuildConstructionSite()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || GameObject.Find("Perimeter") == null || GameObject.Find("ConstructionTerrain") == null)
        {
            Debug.LogError("Chamba builder stopped: open the construction scene containing Perimeter and ConstructionTerrain first.");
            return;
        }
        GameObject previousEnvironment = GameObject.Find("Environment");
        if (previousEnvironment != null)
        {
            Transform previousBuilding = previousEnvironment.transform.Find("ConstructionArea/Building_UnderConstruction");
            if (previousBuilding != null)
            {
                previousBuilding.SetParent(null, true);
                previousBuilding.name = "Building";
            }
            Object.DestroyImmediate(previousEnvironment);
        }
        GameObject previousGameplay = GameObject.Find("Gameplay");
        if (previousGameplay != null) Object.DestroyImmediate(previousGameplay);

        EnsureFolder("Assets", "_Game");
        EnsureFolder(Root, "Materials");
        EnsureFolder(Root, "Prefabs");
        AssetDatabase.Refresh();
        terrain = Object.FindAnyObjectByType<Terrain>();

        Material concrete = LoadMaterial("MAT_Concrete", new Color(0.60f, 0.61f, 0.59f));
        Material wood = NewMaterial("MAT_WorksiteWood", "#8C6948");
        Material safetyOrange = NewMaterial("MAT_SafetyOrange", "#E87527");
        Material safetyYellow = NewMaterial("MAT_SafetyYellow", "#EABF35");
        Material steel = NewMaterial("MAT_DarkSteel", "#3A454B");
        Material signWhite = NewMaterial("MAT_SignWhite", "#F3EBD9");
        Material signInk = NewMaterial("MAT_SignInk", "#26333A");
        Material sand = NewMaterial("MAT_DryAggregate", "#AA8759");
        Material cement = NewMaterial("MAT_CementSack", "#BDB8AA");
        Material wetMix = NewMaterial("MAT_WetConcrete", "#777F80");
        Material brick = NewMaterial("MAT_StackedBrick", "#A9573D");
        warmConstructionPalette = EnsureWarmConstructionPalette();

        GameObject environment = Empty("Environment", null);
        Transform entrance = Empty("Entrance", environment.transform).transform;
        Transform office = Empty("EngineerOffice", environment.transform).transform;
        Transform tools = Empty("ToolStation", environment.transform).transform;
        Transform mixing = Empty("ConcreteMixingArea", environment.transform).transform;
        Transform construction = Empty("ConstructionArea", environment.transform).transform;
        Transform vehicles = Empty("VehicleArea", environment.transform).transform;
        Transform storage = Empty("MaterialStorage", environment.transform).transform;
        Transform decorations = Empty("Decorations", environment.transform).transform;

        BuildEntrance(entrance, signWhite, signInk, safetyYellow, safetyOrange, concrete);
        BuildOffice(office, concrete, wood, steel, signWhite, signInk);
        BuildToolStation(tools, wood, steel, safetyYellow, signWhite, signInk);
        BuildMixingArea(mixing, sand, cement, wetMix, safetyOrange, safetyYellow, steel);
        BuildConstructionArea(construction, steel, concrete);
        BuildVehicleArea(vehicles);
        BuildStorage(storage, wood, brick, steel);
        BuildDecorations(decorations, safetyOrange, safetyYellow, steel);
        BuildGameplay(concrete);
        ConfigureDaylight();

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Chamba Simulator scene build complete. Environment zones, imported models, gameplay markers, prefabs, materials, colliders, and daylight were saved in " + scene.path);
    }

    private static void BuildEntrance(Transform parent, Material white, Material ink, Material yellow, Material orange, Material concrete)
    {
        float y = GroundY(0, -18);
        Box("EntranceSignBoard", parent, new Vector3(0, y + 3.25f, -18), new Vector3(6.2f, 0.92f, 0.24f), steelOr(concrete), 0);
        Text("EntranceSignText_CHAMBA_SIMULATOR", parent, "CHAMBA SIMULATOR", new Vector3(0, y + 3.25f, -18.14f), 180, 0.16f, white);
        Sign("SafetySign_Entrance", parent, "USE EPP", new Vector3(-4.0f, y + 1.9f, -18), 1.5f, 1.0f, orange, yellow, white, ink, 180);
        Sign("SafetySign_Obligatorio", parent, "OBRA\nEN PROCESO", new Vector3(4.0f, y + 1.9f, -18), 1.5f, 1.0f, yellow, ink, ink, white, 180);
    }

    private static Material steelOr(Material fallback) => Materials.ContainsKey("MAT_DarkSteel") ? Materials["MAT_DarkSteel"] : fallback;

    private static void BuildOffice(Transform parent, Material concrete, Material wood, Material steel, Material sign, Material ink)
    {
        Model("OfficeContainer", "Assets/ThirdParty/ConstructionPack/fbx files/Containers-Office.fbx", parent, new Vector3(-11, 0, -16.3f), new Vector3(7.2f, 3.1f, 3.3f), 0);
        float y = GroundY(-11, -12.9f);
        Box("OfficeAwning", parent, new Vector3(-11, y + 2.75f, -12.9f), new Vector3(6.0f, 0.18f, 3.5f), steel, 0);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box("AwningPost", parent, new Vector3(-11 + x * 2.65f, y + 1.35f, -12.9f + z * 1.45f), new Vector3(0.12f, 2.7f, 0.12f), steel, 0);

        Box("DeskTop", parent, new Vector3(-11, y + 1.02f, -12.6f), new Vector3(2.25f, 0.14f, 0.9f), wood, 0);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box("DeskLeg", parent, new Vector3(-11 + x * 0.92f, y + 0.49f, -12.6f + z * 0.31f), new Vector3(0.12f, 0.98f, 0.12f), steel, 0);
        Box("CV_Document", parent, new Vector3(-10.72f, y + 1.12f, -12.6f), new Vector3(0.42f, 0.025f, 0.58f), sign, -12);
        Text("CV_DocumentLabel", parent, "CV", new Vector3(-10.72f, y + 1.15f, -12.6f), 0, 0.06f, ink);
        Box("EngineerChairSeat", parent, new Vector3(-11, y + 0.55f, -14.5f), new Vector3(0.75f, 0.14f, 0.72f), wood, 0);
        Box("EngineerChairBack", parent, new Vector3(-11, y + 1.03f, -14.84f), new Vector3(0.75f, 0.9f, 0.12f), wood, 0);
        Model("Engineer", "Assets/ThirdParty/Models/Worker.fbx", parent, new Vector3(-11, y, -13.95f), new Vector3(0.8f, 1.78f, 0.8f), 180);
        Sign("OfficeSign", parent, "SUPERVISION", new Vector3(-11, y + 2.3f, -13.2f), 2.2f, 0.55f, steel, sign, sign, ink, 180);
    }

    private static void BuildToolStation(Transform parent, Material wood, Material steel, Material yellow, Material sign, Material ink)
    {
        float y = GroundY(11, -14);
        Box("WorkbenchTop", parent, new Vector3(11, y + 0.95f, -14), new Vector3(2.5f, 0.16f, 1.0f), wood, 0);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box("WorkbenchLeg", parent, new Vector3(11 + x * 1.05f, y + 0.46f, -14 + z * 0.38f), new Vector3(0.12f, 0.92f, 0.12f), steel, 0);
        Model("Shovel", "Assets/ThirdParty/Models/toolShovel.obj", parent, new Vector3(11.35f, y + 1.05f, -14), new Vector3(0.22f, 1.2f, 0.22f), 72);
        Box("Toolbox", parent, new Vector3(10.35f, y + 1.23f, -14), new Vector3(0.55f, 0.42f, 0.42f), yellow, 0);
        Sign("ToolStationSign", parent, "HERRAMIENTAS", new Vector3(11, y + 2.05f, -14.7f), 2.5f, 0.55f, steel, yellow, ink, ink, 180);
    }

    private static void BuildMixingArea(Transform parent, Material sand, Material cement, Material wetMix, Material orange, Material yellow, Material steel)
    {
        float y = GroundY(11, 0);
        GameObject dry = Sphere("DryMixVisual", parent, new Vector3(11, y + 0.28f, 0), new Vector3(2.5f, 0.62f, 1.75f), sand);
        dry.name = "DryMixVisual";
        Sphere("DryAggregateMound", parent, new Vector3(9.85f, y + 0.18f, 0.45f), new Vector3(1.25f, 0.42f, 0.9f), cement);
        GameObject wet = Sphere("WetMixVisual", parent, new Vector3(13.15f, y + 0.17f, 0.55f), new Vector3(0.95f, 0.28f, 0.8f), wetMix);
        wet.SetActive(false);
        Model("Bucket", "Assets/ThirdParty/Models/528 Bucket.obj", parent, new Vector3(13.4f, GroundY(13.4f, 0.3f), 0.3f), new Vector3(0.48f, 0.55f, 0.48f), 0);
        Box("CementSack_01", parent, new Vector3(9.1f, y + 0.3f, 1.35f), new Vector3(0.72f, 0.55f, 0.42f), cement, -9);
        Box("CementSack_02", parent, new Vector3(9.75f, y + 0.3f, 1.5f), new Vector3(0.72f, 0.55f, 0.42f), cement, 7);
        Sign("MixingSign", parent, "MEZCLA\nDE CONCRETO", new Vector3(11, y + 1.8f, 2.0f), 2.1f, 0.95f, steel, yellow, yellow, steel, 180);
        GameObject cone = EnsureConePrefab(orange, yellow, steel);
        PlacePrefab(cone, "MixingCone_West", parent, new Vector3(8.45f, GroundY(8.45f, 0.1f), 0.1f));
        PlacePrefab(cone, "MixingCone_South", parent, new Vector3(10.2f, GroundY(10.2f, -2.35f), -2.35f));
        PlacePrefab(cone, "MixingCone_East", parent, new Vector3(13.9f, GroundY(13.9f, 0.2f), 0.2f));
        GameObject barrier = EnsureBarrierPrefab(orange, yellow, steel);
        PlacePrefab(barrier, "MixingBarrier_South", parent, new Vector3(12.0f, GroundY(12, -2.4f), -2.4f));
    }

    private static void BuildConstructionArea(Transform parent, Material steel, Material concrete)
    {
        GameObject existingBuilding = GameObject.Find("Building");
        if (existingBuilding != null)
        {
            existingBuilding.name = "Building_UnderConstruction";
            existingBuilding.transform.SetParent(parent, true);
            ApplyWarmConstructionPalette(existingBuilding, true);
            AddBoundsCollider(existingBuilding, RendererBounds(existingBuilding));
        }
        else
        {
            Model("Building_UnderConstruction", "Assets/ThirdParty/ConstructionPack/fbx files/Building.fbx", parent, new Vector3(-9, 0, 10.5f), new Vector3(10, 10, 9), 0);
        }
        Model("GroundCrane", "Assets/ThirdParty/ConstructionPack/fbx files/Crane-On-Ground.fbx", parent, new Vector3(-15.5f, 0, 3), new Vector3(5.5f, 8.0f, 4.0f), 0);
        Box("ConstructionPallet", parent, new Vector3(-3.2f, GroundY(-3.2f, 13.4f) + 0.1f, 13.4f), new Vector3(2.2f, 0.2f, 1.5f), woodOr(steel), 0);
    }

    private static Material woodOr(Material fallback) => Materials.ContainsKey("MAT_WorksiteWood") ? Materials["MAT_WorksiteWood"] : fallback;

    private static void BuildVehicleArea(Transform parent)
    {
        Model("ConstructionTrucks", "Assets/ThirdParty/ConstructionPack/fbx files/Trucks.fbx", parent, new Vector3(-12.3f, 0, -4.2f), new Vector3(8.0f, 3.3f, 4.3f), 90);
    }

    private static void BuildStorage(Transform parent, Material wood, Material brick, Material steel)
    {
        Model("ConstructionMaterials_Imported", "Assets/ThirdParty/ConstructionPack/fbx files/Construction-Materials.fbx", parent, new Vector3(13.1f, 0, 13.2f), new Vector3(6.4f, 2.8f, 5.0f), 0);
        Model("CargoContainer", "Assets/ThirdParty/ConstructionPack/fbx files/Containers-Cargo.fbx", parent, new Vector3(14.8f, 0, 17.0f), new Vector3(7.0f, 3.0f, 2.6f), 0);
        for (int i = 0; i < 3; i++)
            Box("BrickStack_" + (i + 1), parent, new Vector3(9.0f + i * 0.9f, GroundY(9.0f + i * 0.9f, 17.0f) + 0.28f, 17.0f), new Vector3(0.82f, 0.52f, 0.55f), brick, i * 2 - 2);
        for (int i = 0; i < 2; i++)
            Box("TimberStack_" + (i + 1), parent, new Vector3(9.3f, GroundY(9.3f, 14.4f) + 0.18f + i * 0.36f, 14.4f), new Vector3(2.6f, 0.32f, 0.38f), wood, 0);
        Sign("StorageSign", parent, "MATERIALES", new Vector3(12.3f, GroundY(12.3f, 12.6f) + 2.15f, 12.6f), 2.5f, 0.55f, steel, brick, signInk(), signWhite(), 180);
    }

    private static Material signInk() => Materials.ContainsKey("MAT_SignInk") ? Materials["MAT_SignInk"] : Materials["MAT_ConstructionPalette"];
    private static Material signWhite() => Materials.ContainsKey("MAT_SignWhite") ? Materials["MAT_SignWhite"] : Materials["MAT_ConstructionPalette"];

    private static void BuildDecorations(Transform parent, Material orange, Material yellow, Material steel)
    {
        GameObject cone = EnsureConePrefab(orange, yellow, steel);
        PlacePrefab(cone, "SiteCone_01", parent, new Vector3(-2.0f, GroundY(-2, -17.2f), -17.2f));
        PlacePrefab(cone, "SiteCone_02", parent, new Vector3(2.0f, GroundY(2, -17.2f), -17.2f));
        PlacePrefab(cone, "SiteCone_03", parent, new Vector3(-17.0f, GroundY(-17, -5), -5));
        PlacePrefab(cone, "SiteCone_04", parent, new Vector3(-7.0f, GroundY(-7, 5), 5));
        GameObject barrier = EnsureBarrierPrefab(orange, yellow, steel);
        PlacePrefab(barrier, "VehicleAreaBarrier", parent, new Vector3(-12.3f, GroundY(-12.3f, -1.2f), -1.2f));
        Box("PalletStack_01", parent, new Vector3(15.9f, GroundY(15.9f, 13.5f) + 0.16f, 13.5f), new Vector3(1.6f, 0.32f, 1.1f), steel, 0);
    }

    private static void BuildGameplay(Material markerMaterial)
    {
        GameObject gameplay = Empty("Gameplay", null);
        Transform points = Empty("InteractionPoints", gameplay.transform).transform;
        Marker("PlayerSpawnPoint", gameplay.transform, new Vector3(0, GroundY(0, -19.1f), -19.1f), 0);
        Marker("EngineerPoint", points, new Vector3(-11, GroundY(-11, -11.2f), -11.2f), 180);
        Marker("CVInteractionPoint", points, new Vector3(-11, GroundY(-11, -11.4f), -11.4f), 180);
        Marker("ShovelSpawnPoint", points, new Vector3(11.35f, GroundY(11.35f, -14) + 1.05f, -14), 0);
        Marker("MixingPoint", points, new Vector3(10.2f, GroundY(10.2f, -0.7f), -0.7f), 0);
        Marker("BucketSpawnPoint", points, new Vector3(13.4f, GroundY(13.4f, 0.3f), 0.3f), 0);
        Marker("ShovelRestPoint", points, new Vector3(9.8f, GroundY(9.8f, 0.55f), 0.55f), 0);
    }

    private static void ConfigureDaylight()
    {
        Light sun = null;
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (light.type == LightType.Directional) { sun = light; break; }
        if (sun != null)
        {
            sun.color = new Color(1.0f, 0.93f, 0.82f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42, -28, 0);
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.82f, 0.94f);
        RenderSettings.ambientEquatorColor = new Color(0.60f, 0.60f, 0.57f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.29f, 0.24f);
        RenderSettings.ambientIntensity = 0.9f;
    }

    private static GameObject Model(string name, string path, Transform parent, Vector3 targetCenter, Vector3 maxSize, float yaw)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null)
        {
            Debug.LogWarning("Chamba builder: model not found at " + path + "; its zone remains open.");
            return null;
        }
        GameObject instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
        if (instance == null) instance = Object.Instantiate(source);
        instance.name = name;
        if (PrefabUtility.IsPartOfPrefabInstance(instance))
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        ApplyWarmConstructionPalette(instance, path.Contains("/ConstructionPack/"));
        instance.transform.SetParent(parent, false);
        instance.transform.localPosition = targetCenter;
        instance.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        instance.transform.localScale = Vector3.one;
        Bounds bounds = RendererBounds(instance);
        if (bounds.size.sqrMagnitude < 0.0001f)
        {
            Debug.LogWarning("Chamba builder: model has no visible renderers: " + path);
            return instance;
        }
        float fit = Mathf.Min(maxSize.x / Mathf.Max(bounds.size.x, 0.01f), maxSize.y / Mathf.Max(bounds.size.y, 0.01f), maxSize.z / Mathf.Max(bounds.size.z, 0.01f));
        instance.transform.localScale = Vector3.one * fit;
        bounds = RendererBounds(instance);
        Vector3 target = targetCenter;
        target.y = GroundY(targetCenter.x, targetCenter.z);
        instance.transform.position += new Vector3(target.x - bounds.center.x, target.y - bounds.min.y, target.z - bounds.center.z);
        AddBoundsCollider(instance, RendererBounds(instance));
        return instance;
    }

    private static Material EnsureWarmConstructionPalette()
    {
        const string sourceTexturePath = "Assets/ThirdParty/ConstructionPack/ImphenziaPalette01-256-Gradient.png";
        const string outputTexturePath = MaterialsPath + "/TX_ConstructionPalette_Warm.png";
        const string outputMaterialPath = MaterialsPath + "/MAT_ConstructionPalette_Warm.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(outputMaterialPath);
        if (existing != null) return existing;

        byte[] sourceBytes = File.ReadAllBytes(sourceTexturePath);
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(texture, sourceBytes);
        Color[] pixels = texture.GetPixels();
        int remapped = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            if (c.r > 0.68f && c.b > 0.52f && c.g < 0.46f && c.r - c.g > 0.28f && c.b - c.g > 0.2f)
            {
                float brightness = Mathf.Max(c.r, c.b);
                pixels[i] = new Color(brightness, Mathf.Clamp01(c.g + 0.34f), Mathf.Min(c.b, 0.16f), c.a);
                remapped++;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(outputTexturePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(outputTexturePath, ImportAssetOptions.ForceSynchronousImport);

        Texture2D warmTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(outputTexturePath);
        Material sourceMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/ConstructionPack/Materials/MAT_ConstructionPalette.mat");
        if (warmTexture == null || sourceMaterial == null)
        {
            Debug.LogWarning("Chamba builder: custom warm palette could not be prepared; retaining the original package material.");
            return sourceMaterial;
        }
        Material variant = new Material(sourceMaterial) { name = "MAT_ConstructionPalette_Warm" };
        if (variant.HasProperty("_BaseMap")) variant.SetTexture("_BaseMap", warmTexture);
        if (variant.HasProperty("_MainTex")) variant.SetTexture("_MainTex", warmTexture);
        AssetDatabase.CreateAsset(variant, outputMaterialPath);
        Debug.Log("Chamba builder: remapped " + remapped + " magenta palette pixels to warm safety orange in a project-owned copy.");
        return AssetDatabase.LoadAssetAtPath<Material>(outputMaterialPath);
    }

    private static void ApplyWarmConstructionPalette(GameObject root, bool forcePackagePalette = false)
    {
        if (root == null || warmConstructionPalette == null) return;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && (forcePackagePalette || IsConstructionPaletteMaterial(materials[i])))
                {
                    materials[i] = warmConstructionPalette;
                    changed = true;
                }
            }
            if (changed) renderer.sharedMaterials = materials;
        }
    }

    private static bool IsConstructionPaletteMaterial(Material material)
    {
        if (material.name.IndexOf("ConstructionPalette", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        Texture texture = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : material.mainTexture;
        return texture != null && AssetDatabase.GetAssetPath(texture).EndsWith("ImphenziaPalette01-256-Gradient.png", System.StringComparison.OrdinalIgnoreCase);
    }

    private static Bounds RendererBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(go.transform.position, Vector3.zero);
        bool found = false;
        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return bounds;
    }

    private static void AddBoundsCollider(GameObject root, Bounds worldBounds)
    {
        if (root.GetComponentsInChildren<Collider>(true).Length > 0) return;
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = root.transform.InverseTransformPoint(worldBounds.center);
        Vector3 scale = root.transform.lossyScale;
        box.size = new Vector3(worldBounds.size.x / Mathf.Max(Mathf.Abs(scale.x), 0.001f), worldBounds.size.y / Mathf.Max(Mathf.Abs(scale.y), 0.001f), worldBounds.size.z / Mathf.Max(Mathf.Abs(scale.z), 0.001f));
    }

    private static GameObject EnsureConePrefab(Material orange, Material yellow, Material steel)
    {
        const string path = PrefabsPath + "/PF_SafetyCone.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab;
        GameObject root = new GameObject("PF_SafetyCone");
        Box("ConeBase", root.transform, new Vector3(0, 0.08f, 0), new Vector3(0.6f, 0.16f, 0.6f), steel, 0);
        GameObject cone = new GameObject("LowPolyCone");
        cone.transform.SetParent(root.transform, false);
        cone.transform.localPosition = new Vector3(0, 0.16f, 0);
        cone.transform.localScale = new Vector3(0.4f, 0.72f, 0.4f);
        MeshFilter filter = cone.AddComponent<MeshFilter>();
        const string meshPath = Root + "/Models/SM_LowPolySafetyCone.asset";
        Mesh coneMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (coneMesh == null)
        {
            coneMesh = CreateConeMesh();
            AssetDatabase.CreateAsset(coneMesh, meshPath);
        }
        filter.sharedMesh = coneMesh;
        MeshRenderer renderer = cone.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = orange;
        Box("ReflectiveBand", root.transform, new Vector3(0, 0.46f, 0), new Vector3(0.32f, 0.09f, 0.32f), yellow, 0);
        root.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.9f, 0.6f);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static GameObject EnsureBarrierPrefab(Material orange, Material yellow, Material steel)
    {
        const string path = PrefabsPath + "/PF_SafetyBarrier.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab;
        GameObject root = new GameObject("PF_SafetyBarrier");
        Box("BarrierFoot_Left", root.transform, new Vector3(-1.15f, 0.12f, 0), new Vector3(0.32f, 0.24f, 0.44f), steel, 0);
        Box("BarrierFoot_Right", root.transform, new Vector3(1.15f, 0.12f, 0), new Vector3(0.32f, 0.24f, 0.44f), steel, 0);
        Box("BarrierBeam_Orange", root.transform, new Vector3(0, 0.72f, 0), new Vector3(2.5f, 0.48f, 0.22f), orange, 0);
        for (int i = -2; i <= 2; i++)
            Box("BarrierStripe", root.transform, new Vector3(i * 0.48f, 0.72f, -0.12f), new Vector3(0.18f, 0.48f, 0.025f), yellow, 0);
        root.AddComponent<BoxCollider>().size = new Vector3(2.5f, 0.96f, 0.42f);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static Mesh CreateConeMesh()
    {
        const int sides = 8;
        Vector3[] vertices = new Vector3[sides + 2];
        int[] triangles = new int[sides * 6];
        vertices[0] = Vector3.zero;
        vertices[1] = new Vector3(0, 1, 0);
        for (int i = 0; i < sides; i++)
        {
            float a = Mathf.PI * 2 * i / sides;
            vertices[i + 2] = new Vector3(Mathf.Cos(a) * 0.5f, 0, Mathf.Sin(a) * 0.5f);
        }
        int t = 0;
        for (int i = 0; i < sides; i++)
        {
            int current = i + 2;
            int next = ((i + 1) % sides) + 2;
            triangles[t++] = current; triangles[t++] = 1; triangles[t++] = next;
            triangles[t++] = 0; triangles[t++] = next; triangles[t++] = current;
        }
        Mesh mesh = new Mesh { name = "LowPolySafetyConeMesh" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }

    private static void PlacePrefab(GameObject prefab, string name, Transform parent, Vector3 position)
    {
        if (prefab == null) return;
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (instance == null) instance = Object.Instantiate(prefab);
        instance.name = name;
        instance.transform.SetParent(parent, false);
        instance.transform.position = position;
    }

    private static void Sign(string name, Transform parent, string label, Vector3 center, float width, float height, Material frame, Material face, Material textMat, Material unused, float yaw)
    {
        Box(name + "_Board", parent, center, new Vector3(width, height, 0.16f), frame, 0);
        Box(name + "_Face", parent, center + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, -0.09f), new Vector3(width - 0.14f, height - 0.14f, 0.025f), face, 0);
        Text(name + "_Text", parent, label, center + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, -0.11f), yaw, Mathf.Min(0.12f, height * 0.16f), textMat);
    }

    private static void Text(string name, Transform parent, string value, Vector3 position, float yaw, float size, Material material)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        if (Mathf.Abs(Mathf.DeltaAngle(yaw, 180f)) < 1f)
            go.transform.localScale = new Vector3(-1f, 1f, 1f);
        TextMesh text = go.AddComponent<TextMesh>();
        text.text = value;
        text.characterSize = size;
        text.fontSize = 64;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAlignment.Center;
        text.anchor = TextAnchor.MiddleCenter;
        text.color = material != null ? material.color : Color.black;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null) text.font = font;
        go.GetComponent<MeshRenderer>().sharedMaterial = text.font != null ? text.font.material : material;
    }

    private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material, float yaw)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        go.transform.localScale = scale;
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        return go;
    }

    private static GameObject Sphere(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        return go;
    }

    private static void Marker(string name, Transform parent, Vector3 position, float yaw)
    {
        GameObject marker = Empty(name, parent);
        marker.transform.position = position;
        marker.transform.rotation = Quaternion.Euler(0, yaw, 0);
    }

    private static GameObject Empty(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    private static float GroundY(float x, float z)
    {
        if (terrain == null || terrain.terrainData == null) return 0;
        Vector3 p = new Vector3(x, 0, z);
        return terrain.SampleHeight(p) + terrain.transform.position.y;
    }

    private static Material LoadMaterial(string name, Color fallback)
    {
        string path = MaterialsPath + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) material = NewMaterial(name, ColorUtility.ToHtmlStringRGB(fallback));
        Materials[name] = material;
        return material;
    }

    private static Material NewMaterial(string name, string html)
    {
        if (Materials.TryGetValue(name, out Material cached)) return cached;
        string path = MaterialsPath + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        if (ColorUtility.TryParseHtmlString(html, out Color color)) material.color = color;
        Materials[name] = material;
        return material;
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }
}
