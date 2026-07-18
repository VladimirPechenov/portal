#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class PortalEnvironmentUpgrade
{
    private const string EnvironmentArtRoot = "Assets/Art/Environment";
    private const string MeshFolder = EnvironmentArtRoot + "/Meshes";
    private const string MaterialFolder = EnvironmentArtRoot + "/Materials";
    private const string ProfileFolder = EnvironmentArtRoot + "/Profiles";
    private const string SketchfabPortalPath = "Assets/ThirdParty/Sketchfab/MagicPortal/Sketchfab_MagicPortal/scene.gltf";
    private const string SketchfabCrystalPath = "Assets/ThirdParty/Sketchfab/CrystalCluster/Sketchfab_CrystalCluster/scene.gltf";
    private const string SketchfabMushroomPath = "Assets/ThirdParty/Sketchfab/GlowMushroom/Sketchfab_GlowMushroom/scene.gltf";

    private sealed class ArtAssets
    {
        public Material meadowGrass;
        public Material meadowPath;
        public Material bark;
        public Material leavesLight;
        public Material leavesDark;
        public Material flowerYellow;
        public Material flowerPink;
        public Material meadowStone;
        public Material cavernFloor;
        public Material cavernStone;
        public Material cavernStoneDark;
        public Material crystalBlue;
        public Material crystalViolet;
        public Material crystalAmber;
        public Material portalStone;
        public Material runeCyan;
        public Material runeOrange;
        public Material portalBackdropCyan;
        public Material portalBackdropOrange;

        public Mesh terrainMeadow;
        public Mesh terrainCavern;
        public Mesh pathMeadow;
        public Mesh pathCavern;
        public Mesh trunk;
        public Mesh grassTuft;
        public Mesh crystal;
        public Mesh portalDisc;
        public Mesh[] rocks;
    }

    [MenuItem("Tools/Portal Practice/Build Visual Upgrade")]
    public static void BuildVisualUpgrade()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Visual upgrade can only be built in Edit Mode.");
            return;
        }

        GameObject meadowLocation = GameObject.Find("Location_A_GreenMeadow");
        GameObject cavernLocation = GameObject.Find("Location_B_StoneCavern");
        GameObject portalA = GameObject.Find("Portal_A");
        GameObject portalB = GameObject.Find("Portal_B");

        if (meadowLocation == null || cavernLocation == null || portalA == null || portalB == null)
        {
            Debug.LogError("Portal visual upgrade: required scene roots were not found.");
            return;
        }

        EnsureFolders();
        ArtAssets art = CreateArtAssets();

        DisableLegacyMeadow(meadowLocation);
        DisableLegacyCavern(cavernLocation, art);

        Transform meadowRoot = meadowLocation.transform.Find("VisualUpgrade_Meadow");
        if (meadowRoot == null)
        {
            meadowRoot = CreateFreshRoot(meadowLocation.transform, "VisualUpgrade_Meadow", Vector3.zero);
            BuildMeadow(meadowRoot, art);
        }

        Transform cavernRoot = cavernLocation.transform.Find("VisualUpgrade_Cavern");
        if (cavernRoot == null)
        {
            cavernRoot = CreateFreshRoot(cavernLocation.transform, "VisualUpgrade_Cavern", new Vector3(130f, 0f, 0f));
            BuildCavern(cavernRoot, art);
        }

        if (portalA.transform.Find("Portal_Art_Upgrade") == null) UpgradePortal(portalA.transform, art, true);
        if (portalB.transform.Find("Portal_Art_Upgrade") == null) UpgradePortal(portalB.transform, art, false);
        CleanupPortalVisuals(portalA.transform, art);
        CleanupPortalVisuals(portalB.transform, art);
        ConfigureSceneLighting(meadowRoot, cavernRoot);
        ConfigurePostProcessing(meadowRoot, cavernRoot);
        TunePortalEffects(portalA, portalB);
        ConfigureAreaManager(meadowLocation, cavernLocation);

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.allowHDR = true;
            mainCamera.farClipPlane = 220f;
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("Portal visual upgrade complete: meadow, cavern, portals, lighting and grading rebuilt.");
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets", "Art");
        EnsureFolder("Assets/Art", "Environment");
        EnsureFolder(EnvironmentArtRoot, "Meshes");
        EnsureFolder(EnvironmentArtRoot, "Materials");
        EnsureFolder(EnvironmentArtRoot, "Profiles");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    private static ArtAssets CreateArtAssets()
    {
        ArtAssets art = new ArtAssets();
        Shader shader = Shader.Find("Custom/PortalStylizedEnvironment");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }

        art.meadowGrass = CreateMaterial("Meadow_Lush_Grass", shader, new Color(0.18f, 0.48f, 0.12f), 0.18f, 0f, Color.black);
        art.meadowPath = CreateMaterial("Meadow_Warm_Earth", shader, new Color(0.38f, 0.20f, 0.085f), 0.12f, 0f, new Color(0.008f, 0.003f, 0.001f));
        art.bark = CreateMaterial("Meadow_Tree_Bark", shader, new Color(0.22f, 0.09f, 0.035f), 0.2f, 0f, Color.black);
        art.leavesLight = CreateMaterial("Meadow_Leaves_GoldenGreen", shader, new Color(0.24f, 0.62f, 0.13f), 0.22f, 0f, new Color(0.01f, 0.035f, 0.005f));
        art.leavesDark = CreateMaterial("Meadow_Leaves_DeepGreen", shader, new Color(0.055f, 0.30f, 0.09f), 0.18f, 0f, Color.black);
        art.flowerYellow = CreateMaterial("Meadow_Flower_Gold", shader, new Color(1f, 0.52f, 0.05f), 0.32f, 0f, new Color(0.35f, 0.11f, 0.01f));
        art.flowerPink = CreateMaterial("Meadow_Flower_Pink", shader, new Color(0.95f, 0.16f, 0.42f), 0.3f, 0f, new Color(0.25f, 0.02f, 0.08f));
        art.meadowStone = CreateMaterial("Meadow_Mossy_Stone", shader, new Color(0.25f, 0.31f, 0.21f), 0.3f, 0.04f, Color.black);

        art.cavernFloor = CreateMaterial("Cavern_Floor", shader, new Color(0.10f, 0.125f, 0.17f), 0.24f, 0.05f, new Color(0.006f, 0.01f, 0.02f));
        art.cavernStone = CreateMaterial("Cavern_Blue_Stone", shader, new Color(0.15f, 0.20f, 0.29f), 0.32f, 0.08f, new Color(0.008f, 0.018f, 0.04f));
        art.cavernStoneDark = CreateMaterial("Cavern_Deep_Stone", shader, new Color(0.055f, 0.072f, 0.105f), 0.18f, 0.02f, new Color(0.004f, 0.007f, 0.016f));
        art.crystalBlue = CreateMaterial("Crystal_ArcBlue", shader, new Color(0.08f, 0.52f, 0.95f), 0.72f, 0.1f, new Color(0.08f, 1.3f, 2.8f));
        art.crystalViolet = CreateMaterial("Crystal_Violet", shader, new Color(0.48f, 0.12f, 0.92f), 0.68f, 0.08f, new Color(0.7f, 0.12f, 2.4f));
        art.crystalAmber = CreateMaterial("Crystal_Amber", shader, new Color(1f, 0.27f, 0.035f), 0.65f, 0.06f, new Color(2.2f, 0.28f, 0.015f));
        art.portalStone = CreateMaterial("Portal_Ancient_Stone", shader, new Color(0.13f, 0.145f, 0.18f), 0.48f, 0.3f, new Color(0.016f, 0.021f, 0.035f));
        art.runeCyan = CreateMaterial("Portal_Rune_Cyan", shader, new Color(0.02f, 0.55f, 0.8f), 0.7f, 0.1f, new Color(0.02f, 2.2f, 4.2f));
        art.runeOrange = CreateMaterial("Portal_Rune_Orange", shader, new Color(0.95f, 0.22f, 0.02f), 0.65f, 0.1f, new Color(3.8f, 0.38f, 0.02f));
        art.portalBackdropCyan = CreateMaterial("Portal_Backdrop_Cyan", shader, new Color(0.008f, 0.025f, 0.055f), 0.25f, 0f, new Color(0.0f, 0.10f, 0.22f));
        art.portalBackdropOrange = CreateMaterial("Portal_Backdrop_Orange", shader, new Color(0.055f, 0.015f, 0.006f), 0.25f, 0f, new Color(0.20f, 0.025f, 0.0f));

        art.terrainMeadow = SaveMesh("Meadow_Terrain", CreateTerrainMesh(44f, 44f, 30, true));
        art.terrainCavern = SaveMesh("Cavern_Terrain", CreateTerrainMesh(38f, 38f, 28, false));
        art.pathMeadow = SaveMesh("Meadow_Path", CreatePathMesh(24f, 24, 2.3f, true));
        art.pathCavern = SaveMesh("Cavern_Path", CreatePathMesh(24f, 18, 1.65f, false));
        art.trunk = SaveMesh("Stylized_Trunk", CreateTaperedCylinderMesh(9));
        art.grassTuft = SaveMesh("Grass_Tuft", CreateGrassTuftMesh());
        art.crystal = SaveMesh("Crystal_Shard", CreateCrystalMesh(7));
        art.portalDisc = SaveMesh("Portal_Backdrop_Disc", CreatePortalDiscMesh(48));
        art.rocks = new Mesh[6];
        for (int i = 0; i < art.rocks.Length; i++)
        {
            art.rocks[i] = SaveMesh("Faceted_Rock_" + i, CreateRockMesh(100 + i * 37, 9 + i % 3, 5));
        }

        return art;
    }

    private static Material CreateMaterial(string name, Shader shader, Color baseColor, float smoothness, float metallic, Color emission)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = shader;
        }

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", baseColor);
        if (material.HasProperty("_Color")) material.SetColor("_Color", baseColor);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", emission);
        if (material.HasProperty("_ReconstructionInfluence")) material.SetFloat("_ReconstructionInfluence", 1f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh SaveMesh(string name, Mesh source)
    {
        source.name = name;
        string path = MeshFolder + "/" + name + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(source, path);
            return source;
        }

        EditorUtility.CopySerialized(source, existing);
        UnityEngine.Object.DestroyImmediate(source);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static Transform CreateFreshRoot(Transform parent, string name, Vector3 worldPosition)
    {
        Transform previous = parent.Find(name);
        if (previous != null)
        {
            UnityEngine.Object.DestroyImmediate(previous.gameObject);
        }

        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = worldPosition;
        return root.transform;
    }

    private static void BuildMeadow(Transform root, ArtAssets art)
    {
        CreateMeshObject("Meadow_Rolling_Terrain", root, art.terrainMeadow, art.meadowGrass, Vector3.zero, Quaternion.identity, Vector3.one, true);
        CreateMeshObject("Meadow_Natural_Path", root, art.pathMeadow, art.meadowPath, new Vector3(0f, 0.035f, -3f), Quaternion.identity, Vector3.one, false);

        System.Random random = new System.Random(3817);
        List<Vector3> treePositions = ScatterPositions(random, 15, 17.5f, 5.2f, -15f, 15f);
        for (int i = 0; i < treePositions.Count; i++)
        {
            Vector3 position = treePositions[i];
            position.y = MeadowHeight(position.x, position.z);
            float scale = Range(random, 0.82f, 1.28f);
            CreateTree("Meadow_Tree_Upgraded_" + (i + 1).ToString("00"), root, position, scale, Range(random, 0f, 360f), art, i);
        }

        for (int i = 0; i < 34; i++)
        {
            float x = Range(random, -18f, 18f);
            float z = Range(random, -16f, 17f);
            if (Mathf.Abs(x) < 3.4f && z > -16f && z < 8f) x += Mathf.Sign(x == 0f ? 1f : x) * 4.5f;
            Vector3 position = new Vector3(x, MeadowHeight(x, z), z);
            CreateMeshObject("Grass_Tuft_" + i.ToString("00"), root, art.grassTuft, i % 3 == 0 ? art.leavesLight : art.leavesDark,
                position, Quaternion.Euler(0f, Range(random, 0f, 360f), 0f), Vector3.one * Range(random, 0.55f, 1.25f), false,
                ShadowCastingMode.Off);
        }

        for (int i = 0; i < 20; i++)
        {
            float x = Range(random, -14f, 14f);
            float z = Range(random, -13f, 14f);
            if (Mathf.Abs(x) < 2.8f) x += Mathf.Sign(x == 0f ? 1f : x) * 3.6f;
            Vector3 position = new Vector3(x, MeadowHeight(x, z), z);
            CreateFlower(root, position, Range(random, 0.65f, 1.15f), i % 2 == 0 ? art.flowerYellow : art.flowerPink, art);
        }

        for (int i = 0; i < 18; i++)
        {
            float angle = i / 18f * Mathf.PI * 2f + Range(random, -0.12f, 0.12f);
            float radius = Range(random, 16f, 21f);
            Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            position.y = MeadowHeight(position.x, position.z) - 0.15f;
            Vector3 scale = new Vector3(Range(random, 1.2f, 3.2f), Range(random, 0.7f, 2.1f), Range(random, 1.2f, 3.0f));
            CreateMeshObject("Meadow_Boulder_" + i.ToString("00"), root, art.rocks[i % art.rocks.Length], art.meadowStone,
                position, Quaternion.Euler(Range(random, -12f, 12f), Range(random, 0f, 360f), Range(random, -8f, 8f)), scale, i % 3 == 0);
        }

        for (int i = 0; i < 14; i++)
        {
            float z = -14f + i * 1.55f;
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * Range(random, 2.2f, 2.85f);
            Vector3 position = new Vector3(x, MeadowHeight(x, z) + 0.03f, z);
            CreateMeshObject("Path_Edge_Stone_" + i.ToString("00"), root, art.rocks[(i + 2) % art.rocks.Length], art.meadowStone,
                position, Quaternion.Euler(0f, Range(random, 0f, 360f), 0f), new Vector3(0.48f, 0.22f, 0.62f) * Range(random, 0.75f, 1.25f), false);
        }

    }

    private static void BuildCavern(Transform root, ArtAssets art)
    {
        CreateMeshObject("Cavern_Rugged_Terrain", root, art.terrainCavern, art.cavernFloor, Vector3.zero, Quaternion.identity, Vector3.one, true);
        CreateMeshObject("Cavern_Stone_Path", root, art.pathCavern, art.cavernStone, new Vector3(0f, 0.045f, -3f), Quaternion.identity, Vector3.one, false);

        System.Random random = new System.Random(7921);
        int wallIndex = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 10; i++)
            {
                float z = -17f + i * 3.7f + Range(random, -0.65f, 0.65f);
                Vector3 position = new Vector3(side * Range(random, 16.2f, 18.4f), Range(random, 1.7f, 3.4f), z);
                Vector3 scale = new Vector3(Range(random, 3.6f, 5.8f), Range(random, 3.7f, 6.7f), Range(random, 3.3f, 5.6f));
                CreateMeshObject("Cavern_Wall_Rock_" + (wallIndex++).ToString("00"), root, art.rocks[(i + side + 7) % art.rocks.Length],
                    i % 2 == 0 ? art.cavernStone : art.cavernStoneDark, position,
                    Quaternion.Euler(Range(random, -18f, 18f), Range(random, 0f, 360f), Range(random, -14f, 14f)), scale, false);
            }
        }

        for (int i = 0; i < 9; i++)
        {
            float x = -15.5f + i * 3.9f;
            Vector3 position = new Vector3(x, Range(random, 2.4f, 4.2f), 16.5f + Range(random, -0.7f, 0.7f));
            CreateMeshObject("Cavern_Back_Rock_" + i.ToString("00"), root, art.rocks[(i + 3) % art.rocks.Length], art.cavernStoneDark,
                position, Quaternion.Euler(Range(random, -10f, 10f), Range(random, 0f, 360f), 0f),
                new Vector3(Range(random, 3.6f, 5.6f), Range(random, 4.5f, 7.5f), Range(random, 2.8f, 4.4f)), false);
        }

        for (int i = 0; i < 22; i++)
        {
            float x = Range(random, -14.5f, 14.5f);
            float z = Range(random, -15.5f, 14f);
            if (Mathf.Abs(x) < 4.2f && z > -14f && z < 8f) x += Mathf.Sign(x == 0f ? 1f : x) * 5.2f;
            float y = CavernHeight(x, z) - 0.12f;
            Vector3 scale = new Vector3(Range(random, 0.6f, 1.8f), Range(random, 0.4f, 1.3f), Range(random, 0.7f, 2.0f));
            CreateMeshObject("Cavern_Floor_Rock_" + i.ToString("00"), root, art.rocks[i % art.rocks.Length], art.cavernStone,
                new Vector3(x, y, z), Quaternion.Euler(Range(random, -20f, 20f), Range(random, 0f, 360f), Range(random, -15f, 15f)), scale, i % 7 == 0);
        }

        Material[] crystalMaterials = { art.crystalBlue, art.crystalViolet, art.crystalAmber };
        Vector3[] crystalCenters =
        {
            new Vector3(-10f, 0f, -9f), new Vector3(9f, 0f, -12f), new Vector3(-12f, 0f, 2f),
            new Vector3(11f, 0f, 7f), new Vector3(-8f, 0f, 12f), new Vector3(7f, 0f, 14f),
            new Vector3(-6.5f, 0f, -2f), new Vector3(6.5f, 0f, -1f)
        };

        for (int i = 0; i < crystalCenters.Length; i++)
        {
            Vector3 center = crystalCenters[i];
            center.y = CavernHeight(center.x, center.z);
            CreateCrystalCluster(root, center, Range(random, 0.9f, 1.45f), crystalMaterials[i % crystalMaterials.Length], art, i);
            Color lightColor = i % 3 == 0 ? new Color(0.15f, 0.65f, 1f) : i % 3 == 1 ? new Color(0.65f, 0.18f, 1f) : new Color(1f, 0.24f, 0.05f);
            AddPointLight("Crystal_Light_" + i, root, center + Vector3.up * 1.8f, lightColor, 26f, 8.5f);
        }

        for (int i = 0; i < 18; i++)
        {
            float x = Range(random, -14f, 14f);
            float z = Range(random, -15f, 14f);
            if (Mathf.Abs(x) < 3.8f) x += Mathf.Sign(x == 0f ? 1f : x) * 4.5f;
            bool hanging = i % 2 == 0;
            Vector3 position = new Vector3(x, hanging ? Range(random, 7.2f, 9f) : CavernHeight(x, z), z);
            Quaternion rotation = hanging ? Quaternion.Euler(180f, Range(random, 0f, 360f), 0f) : Quaternion.Euler(0f, Range(random, 0f, 360f), 0f);
            Vector3 scale = new Vector3(Range(random, 0.55f, 1.25f), Range(random, 1.8f, 4.4f), Range(random, 0.55f, 1.25f));
            CreateMeshObject((hanging ? "Stalactite_" : "Stalagmite_") + i.ToString("00"), root, art.crystal, art.cavernStoneDark,
                position, rotation, scale, false);
        }

        for (int i = 0; i < 13; i++)
        {
            float z = -14f + i * 1.65f;
            CreateMeshObject("Cavern_Path_Slab_" + i.ToString("00"), root, art.rocks[(i + 1) % art.rocks.Length], art.cavernStone,
                new Vector3(Mathf.Sin(i * 1.7f) * 0.32f, 0.06f, z), Quaternion.Euler(0f, Range(random, -18f, 18f), 0f),
                new Vector3(1.55f, 0.16f, 0.78f), false);
        }

        BuildCavernEnclosure(root, art, random);
        AddSketchfabCavernDetails(root);
    }

    private static void CreateTree(string name, Transform parent, Vector3 position, float scale, float yRotation, ArtAssets art, int variant)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = position;
        root.transform.localRotation = Quaternion.Euler(0f, yRotation, 0f);
        root.isStatic = true;

        CreateMeshObject("Trunk", root.transform, art.trunk, art.bark, Vector3.zero, Quaternion.identity,
            new Vector3(0.72f, 4.1f, 0.72f) * scale, false);

        for (int i = 0; i < 4; i++)
        {
            float angle = i * 137.5f + variant * 23f;
            float height = (3.35f + (i % 2) * 0.72f) * scale;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0.55f * scale, 0f, 0f);
            Vector3 canopyScale = new Vector3(2.25f + (i % 2) * 0.55f, 1.45f + (i % 3) * 0.18f, 2.05f + ((i + 1) % 2) * 0.48f) * scale;
            CreateMeshObject("Canopy_" + i, root.transform, art.rocks[(variant + i) % art.rocks.Length],
                i % 3 == 0 ? art.leavesLight : art.leavesDark, offset + Vector3.up * height,
                Quaternion.Euler(i * 9f, angle, i * 6f), canopyScale, false);
        }

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 1.85f * scale, 0f);
        collider.height = 3.7f * scale;
        collider.radius = 0.45f * scale;
    }

    private static void CreateFlower(Transform parent, Vector3 position, float scale, Material flowerMaterial, ArtAssets art)
    {
        GameObject root = new GameObject("Meadow_Flower");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = position;
        CreateMeshObject("Stem", root.transform, art.trunk, art.leavesDark, Vector3.zero, Quaternion.identity,
            new Vector3(0.055f, 0.62f, 0.055f) * scale, false, ShadowCastingMode.Off);
        CreateMeshObject("Bloom", root.transform, art.rocks[1], flowerMaterial, new Vector3(0f, 0.67f * scale, 0f), Quaternion.identity,
            new Vector3(0.2f, 0.11f, 0.2f) * scale, false, ShadowCastingMode.Off);
    }

    private static void CreateCrystalCluster(Transform parent, Vector3 position, float scale, Material material, ArtAssets art, int variant)
    {
        GameObject root = new GameObject("Crystal_Cluster_" + variant.ToString("00"));
        root.transform.SetParent(parent, false);
        root.transform.localPosition = position;
        for (int i = 0; i < 5; i++)
        {
            float angle = i * 72f + variant * 17f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0.34f * scale, 0f, 0f);
            float height = (i == 0 ? 2.4f : 1.25f + (i % 3) * 0.35f) * scale;
            CreateMeshObject("Shard_" + i, root.transform, art.crystal, material, offset,
                Quaternion.Euler(i % 2 == 0 ? -8f : 10f, angle, i % 2 == 0 ? 7f : -9f),
                new Vector3(0.62f, height, 0.62f) * scale, false);
        }
    }

    private static void UpgradePortal(Transform portal, ArtAssets art, bool cyan)
    {
        Transform old = portal.Find("Portal_Art_Upgrade");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        GameObject rootObject = new GameObject("Portal_Art_Upgrade");
        rootObject.transform.SetParent(portal, false);
        Transform root = rootObject.transform;

        CreateMeshObject("Portal_Depth_Backdrop", root, art.portalDisc,
            cyan ? art.portalBackdropCyan : art.portalBackdropOrange,
            new Vector3(0f, 1.55f, 0f), Quaternion.identity, Vector3.one, false,
            ShadowCastingMode.Off, false);

        bool hasSketchfabFrame = CreateSketchfabDecoration(
            SketchfabPortalPath, "Sketchfab_Magic_Portal_Frame", root,
            Vector3.zero, Quaternion.identity, 3.62f, true, "PortalSurface");
        SetLegacyPortalFrameVisible(portal, !hasSketchfabFrame);

        if (!hasSketchfabFrame)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    CreateMeshObject("Pillar_Stone", root, art.rocks[(i + side + 7) % art.rocks.Length], art.portalStone,
                        new Vector3(side * 1.43f, 0.42f + i * 0.72f, 0.08f), Quaternion.Euler(0f, i * 21f, side * (4f + i * 2f)),
                        new Vector3(0.58f, 0.54f, 0.5f), false);
                }
            }

            for (int i = 0; i < 9; i++)
            {
                float angle = Mathf.Lerp(18f, 162f, i / 8f) * Mathf.Deg2Rad;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 1.5f, 2.95f + Mathf.Sin(angle) * 1.25f, 0.08f);
                CreateMeshObject("Arch_Stone", root, art.rocks[(i + 2) % art.rocks.Length], art.portalStone,
                    position, Quaternion.Euler(0f, i * 17f, 90f - angle * Mathf.Rad2Deg), new Vector3(0.57f, 0.5f, 0.5f), false);
            }
        }

        AddPointLight(cyan ? "Portal_Cyan_Light" : "Portal_Orange_Light", root, new Vector3(0f, 2.1f, -0.2f),
            cyan ? new Color(0.05f, 0.75f, 1f) : new Color(1f, 0.22f, 0.035f), 4.5f, 9f);
    }

    private static void CleanupPortalVisuals(Transform portal, ArtAssets art)
    {
        SetLegacyPortalFrameVisible(portal, false);

        Transform particles = portal.Find(portal.name + "_EnergyParticles");
        if (particles != null) particles.gameObject.SetActive(false);

        Transform artRoot = portal.Find("Portal_Art_Upgrade");
        if (artRoot != null)
        {
            List<GameObject> obsoleteRunes = new List<GameObject>();
            foreach (Transform child in artRoot.GetComponentsInChildren<Transform>(true))
                if (child.name == "Glowing_Rune") obsoleteRunes.Add(child.gameObject);
            foreach (GameObject rune in obsoleteRunes) UnityEngine.Object.DestroyImmediate(rune);
        }

        Transform glowSurface = portal.Find(portal.name + "_Glow_Surface");
        if (glowSurface != null)
        {
            MeshFilter filter = glowSurface.GetComponent<MeshFilter>();
            if (filter != null) filter.sharedMesh = art.portalDisc;
            glowSurface.localScale = Vector3.one;
        }
    }

    private static void SetLegacyPortalFrameVisible(Transform portal, bool visible)
    {
        foreach (Transform child in portal)
        {
            if (!child.name.EndsWith("_Frame", StringComparison.Ordinal)) continue;
            child.gameObject.SetActive(visible);
        }
    }

    private static void BuildCavernEnclosure(Transform root, ArtAssets art, System.Random random)
    {
        GameObject backingWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backingWall.name = "Cavern_Front_Wall_Solid";
        backingWall.transform.SetParent(root, false);
        backingWall.transform.localPosition = new Vector3(0f, 4f, -17.15f);
        backingWall.transform.localScale = new Vector3(34f, 8.4f, 1.1f);
        backingWall.isStatic = true;
        MeshRenderer backingRenderer = backingWall.GetComponent<MeshRenderer>();
        backingRenderer.sharedMaterial = art.cavernStoneDark;
        backingRenderer.shadowCastingMode = ShadowCastingMode.On;
        backingRenderer.receiveShadows = true;

        const int columns = 11;
        for (int row = 0; row < 2; row++)
        {
            for (int i = 0; i < columns; i++)
            {
                float x = -16f + i * 3.2f;
                float y = row == 0 ? 3.0f : 7.0f;
                Vector3 scale = row == 0
                    ? new Vector3(2.35f, 4.8f, 2.2f)
                    : new Vector3(2.45f, 3.6f, 2.15f);
                CreateMeshObject("Cavern_Front_Wall_" + row + "_" + i.ToString("00"), root,
                    art.rocks[(i + row * 3) % art.rocks.Length],
                    row == 0 && i % 2 == 0 ? art.cavernStone : art.cavernStoneDark,
                    new Vector3(x, y, -16.65f + Range(random, -0.28f, 0.28f)),
                    Quaternion.Euler(Range(random, -7f, 7f), Range(random, -18f, 18f), Range(random, -6f, 6f)),
                    scale * Range(random, 0.92f, 1.08f), true);
            }
        }
    }

    private static void AddSketchfabCavernDetails(Transform root)
    {
        Vector3[] positions =
        {
            new Vector3(-10.8f, 0f, -5.5f), new Vector3(10.2f, 0f, -8.6f),
            new Vector3(-11.7f, 0f, 7.8f), new Vector3(10.9f, 0f, 10.5f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 position = positions[i];
            position.y = CavernHeight(position.x, position.z);
            if (CreateSketchfabDecoration(SketchfabCrystalPath, "Sketchfab_Crystal_Cluster_" + i.ToString("00"), root,
                position, Quaternion.Euler(0f, 23f + i * 83f, 0f), 2.5f + (i % 2) * 0.45f, true))
            {
                Color glow = i % 2 == 0 ? new Color(0.18f, 0.62f, 1f) : new Color(0.62f, 0.22f, 1f);
                AddPointLight("Sketchfab_Crystal_Glow_" + i.ToString("00"), root,
                    position + Vector3.up * 1.45f, glow, 14f, 7f);
            }
        }
    }

    private static bool CreateSketchfabDecoration(string assetPath, string name, Transform parent, Vector3 localPosition,
        Quaternion localRotation, float targetHeight, bool receiveShadows, string disabledRendererNamePart = null)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (source == null) return false;

        GameObject holder = new GameObject(name);
        holder.transform.SetParent(parent, false);
        holder.transform.localPosition = localPosition;
        holder.transform.localRotation = localRotation;
        holder.isStatic = true;

        GameObject instance = UnityEngine.Object.Instantiate(source, holder.transform);
        instance.name = "Model";
        instance.transform.localPosition = Vector3.zero;
        // glTFast applies the glTF Y-up conversion after the scene instance is restored.
        // Store the corrective rotation explicitly so imported props remain upright in Play Mode.
        instance.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        instance.transform.localScale = Vector3.one;

        foreach (Camera importedCamera in instance.GetComponentsInChildren<Camera>(true))
            UnityEngine.Object.DestroyImmediate(importedCamera.gameObject);
        foreach (Light importedLight in instance.GetComponentsInChildren<Light>(true))
            UnityEngine.Object.DestroyImmediate(importedLight.gameObject);
        foreach (Collider importedCollider in instance.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(importedCollider);

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            UnityEngine.Object.DestroyImmediate(holder);
            return false;
        }

        foreach (Renderer renderer in renderers)
        {
            if (!string.IsNullOrEmpty(disabledRendererNamePart) &&
                renderer.name.IndexOf(disabledRendererNamePart, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                renderer.enabled = false;
                continue;
            }

            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = receiveShadows;
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes;

            Material[] sourceMaterials = renderer.sharedMaterials;
            Material[] waveMaterials = new Material[sourceMaterials.Length];
            for (int i = 0; i < sourceMaterials.Length; i++)
                waveMaterials[i] = CreateWaveCompatibleMaterial(sourceMaterials[i]);
            renderer.sharedMaterials = waveMaterials;
        }

        float sourceHeight;
        Vector3 sourceCenter;
        float sourceMinY;
        GetSketchfabSourceBounds(assetPath, out sourceHeight, out sourceCenter, out sourceMinY);
        float scale = targetHeight / sourceHeight;
        instance.transform.localScale = Vector3.one * scale;
        float floorSink = assetPath == SketchfabCrystalPath ? 0.22f : 0f;
        instance.transform.localPosition = new Vector3(-sourceCenter.x * scale, -sourceMinY * scale - floorSink, sourceCenter.z * scale);
        return true;
    }

    private static void ConfigureAreaManager(GameObject meadowLocation, GameObject cavernLocation)
    {
        PortalAreaManager manager = UnityEngine.Object.FindFirstObjectByType<PortalAreaManager>();
        if (manager == null)
        {
            GameObject managerObject = new GameObject("Portal_Area_Manager");
            manager = managerObject.AddComponent<PortalAreaManager>();
        }

        SerializedObject serialized = new SerializedObject(manager);
        SerializedProperty areas = serialized.FindProperty("areas");
        areas.arraySize = 2;
        areas.GetArrayElementAtIndex(0).objectReferenceValue = meadowLocation;
        areas.GetArrayElementAtIndex(1).objectReferenceValue = cavernLocation;
        serialized.FindProperty("initialArea").objectReferenceValue = meadowLocation;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        foreach (PortalTeleporter teleporter in UnityEngine.Object.FindObjectsByType<PortalTeleporter>(
            FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject teleporterSettings = new SerializedObject(teleporter);
            teleporterSettings.FindProperty("areaManager").objectReferenceValue = manager;
            teleporterSettings.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static Material CreateWaveCompatibleMaterial(Material source)
    {
        if (source == null) return null;
        if (source.shader != null && source.shader.name == "Custom/PortalStylizedEnvironment") return source;

        Shader shader = Shader.Find("Custom/PortalStylizedEnvironment");
        if (shader == null) return source;

        string safeName = SanitizeAssetName(source.name);
        string path = MaterialFolder + "/Sketchfab_" + safeName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else material.shader = shader;

        Color baseColor = source.HasProperty("baseColorFactor") ? source.GetColor("baseColorFactor") : Color.white;
        Texture baseMap = source.HasProperty("baseColorTexture") ? source.GetTexture("baseColorTexture") : null;
        Color emission = source.HasProperty("emissiveFactor") ? source.GetColor("emissiveFactor") : Color.black;
        Texture emissionMap = source.HasProperty("emissiveTexture") ? source.GetTexture("emissiveTexture") : null;
        float metallic = source.HasProperty("metallicFactor") ? source.GetFloat("metallicFactor") : 0f;
        float roughness = source.HasProperty("roughnessFactor") ? source.GetFloat("roughnessFactor") : 0.75f;

        material.SetColor("_BaseColor", baseColor);
        material.SetTexture("_BaseMap", baseMap);
        material.SetColor("_EmissionColor", emission);
        material.SetTexture("_EmissionMap", emissionMap);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", 1f - Mathf.Clamp01(roughness));
        material.SetFloat("_ReconstructionInfluence", 1f);
        if (baseMap != null)
        {
            material.SetTextureScale("_BaseMap", source.GetTextureScale("baseColorTexture"));
            material.SetTextureOffset("_BaseMap", source.GetTextureOffset("baseColorTexture"));
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static string SanitizeAssetName(string value)
    {
        foreach (char invalid in System.IO.Path.GetInvalidFileNameChars())
            value = value.Replace(invalid, '_');
        return value.Replace(' ', '_');
    }

    private static void GetSketchfabSourceBounds(string assetPath, out float height, out Vector3 center, out float minY)
    {
        if (assetPath == SketchfabPortalPath)
        {
            height = 2.680f;
            center = new Vector3(-0.002f, 1.354f, -0.160f);
            minY = 0.014f;
            return;
        }
        if (assetPath == SketchfabCrystalPath)
        {
            height = 7.936f;
            center = new Vector3(-4.338f, 0.999f, 0.071f);
            minY = -2.969f;
            return;
        }

        height = 0.442f;
        center = new Vector3(0.003f, 0.236f, -0.018f);
        minY = 0.015f;
    }

    private static void ConfigureSceneLighting(Transform meadowRoot, Transform cavernRoot)
    {
        Light sun = FindLight("Warm_Sun_Light_For_Meadow");
        if (sun != null)
        {
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.82f, 0.62f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.58f;
            sun.shadowBias = 0.08f;
            sun.shadowNormalBias = 0.45f;
            sun.transform.rotation = Quaternion.Euler(60f, -32f, 0f);
        }

        Light oldCavernLight = FindLight("Cold_Cavern_Point_Light");
        if (oldCavernLight != null)
        {
            oldCavernLight.color = new Color(0.12f, 0.4f, 1f);
            oldCavernLight.intensity = 7.5f;
            oldCavernLight.range = 25f;
            oldCavernLight.shadows = LightShadows.None;
        }

        AddPointLight("Meadow_Sun_Fill", meadowRoot, new Vector3(-7f, 6f, -5f), new Color(1f, 0.58f, 0.28f), 1.8f, 18f);
        AddPointLight("Meadow_Portal_Fill", meadowRoot, new Vector3(0f, 3f, 4f), new Color(0.1f, 0.75f, 1f), 2.8f, 10f);
        AddPointLight("Cavern_Center_Fill", cavernRoot, new Vector3(0f, 4.5f, -3f), new Color(0.16f, 0.34f, 0.72f), 8f, 22f);
        AddPointLight("Cavern_Portal_Fill", cavernRoot, new Vector3(0f, 3.2f, 4f), new Color(1f, 0.2f, 0.04f), 14f, 12f);

        UniversalRenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline != null)
        {
            SerializedObject pipelineSettings = new SerializedObject(pipeline);
            SetSerializedInt(pipelineSettings, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerPixel);
            SetSerializedInt(pipelineSettings, "m_AdditionalLightsPerObjectLimit", 8);
            SetSerializedInt(pipelineSettings, "m_GPUResidentDrawerMode", 0);
            SetSerializedFloat(pipelineSettings, "m_ShadowDepthBias", 0.65f);
            SetSerializedFloat(pipelineSettings, "m_ShadowNormalBias", 0.8f);
            SetSerializedFloat(pipelineSettings, "m_ShadowDistance", 125f);
            SetSerializedFloat(pipelineSettings, "m_CascadeBorder", 0.2f);
            pipelineSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.27f, 0.4f, 0.58f);
        RenderSettings.ambientEquatorColor = new Color(0.15f, 0.2f, 0.25f);
        RenderSettings.ambientGroundColor = new Color(0.045f, 0.055f, 0.065f);
        RenderSettings.ambientIntensity = 0.86f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.16f, 0.22f, 0.29f);
        RenderSettings.fogStartDistance = 32f;
        RenderSettings.fogEndDistance = 125f;

        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            string path = MaterialFolder + "/Portal_Procedural_Sky.mat";
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(skyShader);
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.SetFloat("_SunSize", 0.045f);
            sky.SetFloat("_SunSizeConvergence", 5f);
            sky.SetFloat("_AtmosphereThickness", 0.82f);
            sky.SetColor("_SkyTint", new Color(0.36f, 0.57f, 0.86f));
            sky.SetColor("_GroundColor", new Color(0.16f, 0.19f, 0.22f));
            sky.SetFloat("_Exposure", 1.08f);
            RenderSettings.skybox = sky;
            EditorUtility.SetDirty(sky);
        }
    }

    private static void ConfigurePostProcessing(Transform meadowRoot, Transform cavernRoot)
    {
        Volume globalVolume = GameObject.Find("Portal_Global_Bloom") != null ? GameObject.Find("Portal_Global_Bloom").GetComponent<Volume>() : null;
        if (globalVolume != null) globalVolume.weight = 0.3f;

        VolumeProfile meadowProfile = CreateVolumeProfile("Meadow_Grade", new Color(1f, 0.95f, 0.84f), 8f, 10f, 0.24f, 0.15f, 0f);
        VolumeProfile cavernProfile = CreateVolumeProfile("Cavern_Grade", new Color(0.82f, 0.91f, 1f), 12f, 8f, 0.52f, 0.16f, 0.18f);
        CreateLocalVolume("Meadow_Local_Grade", meadowRoot, new Vector3(0f, 4f, 0f), new Vector3(45f, 12f, 45f), meadowProfile);
        CreateLocalVolume("Cavern_Local_Grade", cavernRoot, new Vector3(0f, 4f, 0f), new Vector3(40f, 12f, 40f), cavernProfile);
    }

    private static VolumeProfile CreateVolumeProfile(string name, Color filter, float contrast, float saturation, float bloomIntensity,
        float vignetteIntensity, float postExposure)
    {
        string path = ProfileFolder + "/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = name;
        AssetDatabase.CreateAsset(profile, path);

        Tonemapping tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.ACES);
        ColorAdjustments colorAdjustments = profile.Add<ColorAdjustments>(true);
        colorAdjustments.colorFilter.Override(filter);
        colorAdjustments.contrast.Override(contrast);
        colorAdjustments.saturation.Override(saturation);
        colorAdjustments.postExposure.Override(postExposure);
        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(bloomIntensity);
        bloom.scatter.Override(0.58f);
        Vignette vignette = profile.Add<Vignette>(true);
        vignette.color.Override(new Color(0.015f, 0.02f, 0.035f));
        vignette.intensity.Override(vignetteIntensity);
        vignette.smoothness.Override(0.72f);
        return profile;
    }

    private static void CreateLocalVolume(string name, Transform parent, Vector3 position, Vector3 size, VolumeProfile profile)
    {
        GameObject volumeObject = new GameObject(name);
        volumeObject.transform.SetParent(parent, false);
        volumeObject.transform.localPosition = position;
        BoxCollider collider = volumeObject.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        collider.size = size;
        Volume volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = false;
        volume.priority = 10f;
        volume.blendDistance = 5f;
        volume.sharedProfile = profile;
    }

    private static void TunePortalEffects(GameObject portalA, GameObject portalB)
    {
        TunePortalEffect(portalA.GetComponent<PortalVisualEffect>());
        TunePortalEffect(portalB.GetComponent<PortalVisualEffect>());
    }

    private static void TunePortalEffect(PortalVisualEffect effect)
    {
        if (effect == null) return;
        SerializedObject serialized = new SerializedObject(effect);
        SetFloat(serialized, "idleEmissionIntensity", 2.45f);
        SetFloat(serialized, "activeEmissionMultiplier", 2.05f);
        SetFloat(serialized, "opacity", 0.82f);
        SetFloat(serialized, "idleParticleRate", 18f);
        SetFloat(serialized, "activeParticleRate", 72f);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(SerializedObject serialized, string name, float value)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property != null) property.floatValue = value;
    }

    private static void SetSerializedInt(SerializedObject serialized, string name, int value)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property != null) property.intValue = value;
    }

    private static void SetSerializedFloat(SerializedObject serialized, string name, float value)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property != null) property.floatValue = value;
    }

    private static Light FindLight(string name)
    {
        GameObject obj = GameObject.Find(name);
        return obj != null ? obj.GetComponent<Light>() : null;
    }

    private static Light AddPointLight(string name, Transform parent, Vector3 localPosition, Color color, float intensity, float range)
    {
        GameObject lightObject = new GameObject(name);
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.localPosition = localPosition;
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    private static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition,
        Quaternion localRotation, Vector3 localScale, bool addMeshCollider,
        ShadowCastingMode shadowCastingMode = ShadowCastingMode.On, bool receiveShadows = true)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPosition;
        obj.transform.localRotation = localRotation;
        obj.transform.localScale = localScale;
        obj.isStatic = true;

        MeshFilter filter = obj.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadowCastingMode;
        renderer.receiveShadows = receiveShadows;

        if (addMeshCollider)
        {
            MeshCollider collider = obj.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
        }
        return obj;
    }

    private static void DisableLegacyMeadow(GameObject location)
    {
        SetInactiveByPrefix(location.transform, "Grass_Clump_", "TeleportPoint_A_VisualMarker");
        foreach (Transform child in location.GetComponentsInChildren<Transform>(true))
        {
            if (child.name.StartsWith("Meadow_Tree_", StringComparison.Ordinal) &&
                !child.name.StartsWith("Meadow_Tree_Upgraded_", StringComparison.Ordinal))
            {
                child.gameObject.SetActive(false);
            }
        }
        DisableRendererAndCollider(location.transform, "Meadow_Ground", true);
        DisableRendererAndCollider(location.transform, "Meadow_Dirt_Path_To_Portal", true);
    }

    private static void DisableLegacyCavern(GameObject location, ArtAssets art)
    {
        SetInactiveByPrefix(location.transform, "Cavern_Rock_", "Blue_Crystal_", "TeleportPoint_B_VisualMarker");
        DisableRendererAndCollider(location.transform, "Cavern_Ground", true);
        StyleCavernShell(location.transform, art.cavernStoneDark, "Cavern_Left_Wall", "Cavern_Right_Wall", "Cavern_Back_Wall", "Cavern_Ceiling");
    }

    private static void StyleCavernShell(Transform root, Material material, params string[] objectNames)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            for (int i = 0; i < objectNames.Length; i++)
            {
                if (child.name != objectNames[i]) continue;
                MeshRenderer renderer = child.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.enabled = true;
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                }
                break;
            }
        }
    }

    private static void SetInactiveByPrefix(Transform root, params string[] prefixes)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            foreach (string prefix in prefixes)
            {
                if (child.name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    child.gameObject.SetActive(false);
                    break;
                }
            }
        }
    }

    private static void DisableRendererAndCollider(Transform root, string objectName, bool disableCollider)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name != objectName) continue;
            Renderer renderer = child.GetComponent<Renderer>();
            if (renderer != null) renderer.enabled = false;
            if (disableCollider)
            {
                Collider collider = child.GetComponent<Collider>();
                if (collider != null) collider.enabled = false;
            }
        }
    }

    private static List<Vector3> ScatterPositions(System.Random random, int count, float radius, float pathClearance, float minZ, float maxZ)
    {
        List<Vector3> positions = new List<Vector3>();
        int guard = 0;
        while (positions.Count < count && guard++ < 500)
        {
            float x = Range(random, -radius, radius);
            float z = Range(random, minZ, maxZ);
            if (Mathf.Abs(x) < pathClearance && z < 9f) continue;
            bool overlaps = false;
            for (int i = 0; i < positions.Count; i++)
            {
                if (Vector2.Distance(new Vector2(x, z), new Vector2(positions[i].x, positions[i].z)) < 4.5f)
                {
                    overlaps = true;
                    break;
                }
            }
            if (!overlaps) positions.Add(new Vector3(x, 0f, z));
        }
        return positions;
    }

    private static float Range(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }

    private static float MeadowHeight(float x, float z)
    {
        if (Mathf.Abs(x) < 3.3f && z > -17f && z < 9f) return 0f;
        float waves = Mathf.Sin(x * 0.31f) * Mathf.Cos(z * 0.23f) * 0.22f + Mathf.Sin((x + z) * 0.17f) * 0.13f;
        float edge = Mathf.Clamp01((new Vector2(x, z).magnitude - 15f) / 7f);
        return waves + edge * edge * 1.45f;
    }

    private static float CavernHeight(float x, float z)
    {
        if (Mathf.Abs(x) < 3.2f && z > -16f && z < 9f) return 0f;
        float roughness = Mathf.Sin(x * 0.63f + z * 0.11f) * 0.16f + Mathf.Cos(z * 0.48f - x * 0.19f) * 0.12f;
        float edge = Mathf.Clamp01((Mathf.Abs(x) - 12.5f) / 5f);
        return roughness + edge * edge * 0.85f;
    }

    private static Mesh CreateTerrainMesh(float width, float depth, int resolution, bool meadow)
    {
        int vertexCount = (resolution + 1) * (resolution + 1);
        Vector3[] vertices = new Vector3[vertexCount];
        Vector2[] uvs = new Vector2[vertexCount];
        int[] triangles = new int[resolution * resolution * 6];
        int vertexIndex = 0;
        for (int z = 0; z <= resolution; z++)
        {
            for (int x = 0; x <= resolution; x++)
            {
                float px = (x / (float)resolution - 0.5f) * width;
                float pz = (z / (float)resolution - 0.5f) * depth;
                float py = meadow ? MeadowHeight(px, pz) : CavernHeight(px, pz);
                vertices[vertexIndex] = new Vector3(px, py, pz);
                uvs[vertexIndex] = new Vector2(x / (float)resolution, z / (float)resolution);
                vertexIndex++;
            }
        }

        int triangleIndex = 0;
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int a = z * (resolution + 1) + x;
                int b = a + 1;
                int c = a + resolution + 1;
                int d = c + 1;
                triangles[triangleIndex++] = a; triangles[triangleIndex++] = c; triangles[triangleIndex++] = b;
                triangles[triangleIndex++] = b; triangles[triangleIndex++] = c; triangles[triangleIndex++] = d;
            }
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreatePathMesh(float length, int segments, float halfWidth, bool curved)
    {
        Vector3[] vertices = new Vector3[(segments + 1) * 2];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float z = (t - 0.5f) * length;
            float centerX = curved ? Mathf.Sin(z * 0.19f) * 0.34f : Mathf.Sin(z * 0.33f) * 0.16f;
            float width = halfWidth * (0.92f + Mathf.Sin(i * 1.81f) * 0.08f);
            vertices[i * 2] = new Vector3(centerX - width, 0f, z);
            vertices[i * 2 + 1] = new Vector3(centerX + width, 0f, z);
            uvs[i * 2] = new Vector2(0f, t * 4f);
            uvs[i * 2 + 1] = new Vector2(1f, t * 4f);
            if (i == segments) continue;
            int tri = i * 6;
            int v = i * 2;
            triangles[tri] = v; triangles[tri + 1] = v + 2; triangles[tri + 2] = v + 1;
            triangles[tri + 3] = v + 1; triangles[tri + 4] = v + 2; triangles[tri + 5] = v + 3;
        }
        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateTaperedCylinderMesh(int segments)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        for (int ring = 0; ring < 3; ring++)
        {
            float y = ring * 0.5f;
            float radius = ring == 0 ? 0.52f : ring == 1 ? 0.43f : 0.31f;
            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius));
            }
        }
        for (int ring = 0; ring < 2; ring++)
        {
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int a = ring * segments + i;
                int b = ring * segments + next;
                int c = (ring + 1) * segments + i;
                int d = (ring + 1) * segments + next;
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(b); triangles.Add(c); triangles.Add(d);
            }
        }
        Mesh mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateRockMesh(int seed, int segments, int rings)
    {
        System.Random random = new System.Random(seed);
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        for (int ring = 0; ring < rings; ring++)
        {
            float t = ring / (float)(rings - 1);
            float y = Mathf.Lerp(-0.48f, 0.58f, t);
            float profile = Mathf.Sin(t * Mathf.PI);
            float baseRadius = Mathf.Lerp(0.42f, 1f, profile);
            if (ring == rings - 1) baseRadius = 0.28f;
            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float jitter = 0.78f + (float)random.NextDouble() * 0.34f;
                vertices.Add(new Vector3(Mathf.Cos(angle) * baseRadius * jitter, y + Range(random, -0.08f, 0.08f), Mathf.Sin(angle) * baseRadius * jitter));
            }
        }
        for (int ring = 0; ring < rings - 1; ring++)
        {
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int a = ring * segments + i;
                int b = ring * segments + next;
                int c = (ring + 1) * segments + i;
                int d = (ring + 1) * segments + next;
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(b); triangles.Add(c); triangles.Add(d);
            }
        }
        Mesh mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return MakeFlatShaded(mesh);
    }

    private static Mesh CreateCrystalMesh(int sides)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float angle = i / (float)sides * Mathf.PI * 2f;
            vertices.Add(new Vector3(Mathf.Cos(angle) * 0.42f, 0f, Mathf.Sin(angle) * 0.42f));
            vertices.Add(new Vector3(Mathf.Cos(angle) * 0.34f, 0.68f, Mathf.Sin(angle) * 0.34f));
        }
        int tip = vertices.Count;
        vertices.Add(new Vector3(0f, 1f, 0f));
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            int lower = i * 2;
            int upper = lower + 1;
            int nextLower = next * 2;
            int nextUpper = nextLower + 1;
            triangles.Add(lower); triangles.Add(upper); triangles.Add(nextLower);
            triangles.Add(nextLower); triangles.Add(upper); triangles.Add(nextUpper);
            triangles.Add(upper); triangles.Add(tip); triangles.Add(nextUpper);
        }
        Mesh mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return MakeFlatShaded(mesh);
    }

    private static Mesh CreateGrassTuftMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        for (int blade = 0; blade < 5; blade++)
        {
            float angle = blade / 5f * Mathf.PI * 2f;
            Vector3 right = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.2f;
            Vector3 center = new Vector3(Mathf.Sin(angle) * 0.13f, 0f, Mathf.Cos(angle) * 0.13f);
            Vector3 leftBase = center - right;
            Vector3 rightBase = center + right;
            Vector3 tip = center + new Vector3(Mathf.Sin(angle) * 0.22f, 0.95f + (blade % 2) * 0.16f, Mathf.Cos(angle) * 0.22f);
            int start = vertices.Count;
            vertices.Add(leftBase);
            vertices.Add(rightBase);
            vertices.Add(tip);
            vertices.Add(leftBase);
            vertices.Add(rightBase);
            vertices.Add(tip);
            triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
            triangles.Add(start + 3); triangles.Add(start + 4); triangles.Add(start + 5);
        }
        Mesh mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreatePortalDiscMesh(int segments)
    {
        Vector3[] vertices = new Vector3[segments + 1];
        Vector2[] uv = new Vector2[segments + 1];
        int[] triangles = new int[segments * 3];
        vertices[0] = Vector3.zero;
        uv[0] = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < segments; i++)
        {
            float angle = i / (float)segments * Mathf.PI * 2f;
            float x = Mathf.Cos(angle) * 1.02f;
            float y = Mathf.Sin(angle) * 1.42f;
            vertices[i + 1] = new Vector3(x, y, 0f);
            uv[i + 1] = new Vector2(x / 2.04f + 0.5f, y / 2.84f + 0.5f);
            int next = (i + 1) % segments;
            int triangle = i * 3;
            triangles[triangle] = 0;
            triangles[triangle + 1] = i + 1;
            triangles[triangle + 2] = next + 1;
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh MakeFlatShaded(Mesh source)
    {
        int[] sourceTriangles = source.triangles;
        Vector3[] sourceVertices = source.vertices;
        Vector3[] vertices = new Vector3[sourceTriangles.Length];
        int[] triangles = new int[sourceTriangles.Length];
        for (int i = 0; i < sourceTriangles.Length; i++)
        {
            vertices[i] = sourceVertices[sourceTriangles[i]];
            triangles[i] = i;
        }
        Mesh flat = new Mesh();
        flat.vertices = vertices;
        flat.triangles = triangles;
        flat.RecalculateNormals();
        flat.RecalculateBounds();
        UnityEngine.Object.DestroyImmediate(source);
        return flat;
    }
}
#endif
