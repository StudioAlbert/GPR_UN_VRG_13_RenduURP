using System.Collections.Generic;
using System.IO;
using Chapter1Lighting;
using Chapter2UrpAsset;
using Chapter3Volumes;
using Chapter4Baked;
using Chapter5Realtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the whole companion from source: the URP Asset and its renderer (with
/// its SSAO feature), the materials, the Volume profiles and the five demo scenes. It runs by itself on
/// the first opening of the project (when the URP Asset does not exist yet), and
/// can be run again from the menu, or in batch mode with
/// -executeMethod CompanionSetup.BuildAll.
/// </summary>
[InitializeOnLoad]
public static class CompanionSetup
{
    private const string ScenesFolder = "Assets/01 - Scenes";
    private const string MaterialsFolder = "Assets/06 - Rendering/Materials";
    private const string ProfilesFolder = "Assets/06 - Rendering/Volumes";
    private const string SettingsFolder = "Assets/08 - Settings";

    private const string PipelinePath = SettingsFolder + "/URP-Asset.asset";
    private const string RendererPath = SettingsFolder + "/URP-Asset_Renderer.asset";
    private const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
    private const string LitShader = "Universal Render Pipeline/Lit";

    private static readonly Color Ambient = new Color(0.32f, 0.36f, 0.45f);

    // Shared by the scenes of one rebuild: created once, so no scene points at a deleted profile.
    private static VolumeProfile s_globalProfile;

    static CompanionSetup()
    {
        // First opening of a fresh clone: nothing exists yet, build everything once.
        EditorApplication.delayCall += () =>
        {
            if (Application.isBatchMode || File.Exists(PipelinePath)) return;
            BuildAll();
        };
    }

    [MenuItem("Companion/Rebuild the demo scenes")]
    public static void BuildAll()
    {
        EnsureFolder("Assets", "01 - Scenes");
        EnsureFolder("Assets", "06 - Rendering");
        EnsureFolder("Assets/06 - Rendering", "Materials");
        EnsureFolder("Assets/06 - Rendering", "Volumes");
        EnsureFolder("Assets", "08 - Settings");

        ScreenSpaceAmbientOcclusion ambientOcclusion = EnsurePipeline();
        var materials = new Materials();
        s_globalProfile = GlobalProfile();

        var scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(BuildLightingScene(materials, ambientOcclusion), true),
            new EditorBuildSettingsScene(BuildUrpAssetScene(materials), true),
            new EditorBuildSettingsScene(BuildVolumesScene(materials), true),
            new EditorBuildSettingsScene(BuildBakedScene(materials), true),
            new EditorBuildSettingsScene(BuildRealtimeScene(materials), true)
        };
        EditorBuildSettings.scenes = scenes.ToArray();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(scenes[0].path);
        Debug.Log("CompanionSetup: URP Asset, materials and " + scenes.Count + " scenes written.");
    }

    // ------------------------------------------------------------------ pipeline

    private static ScreenSpaceAmbientOcclusion EnsurePipeline()
    {
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
            rendererData.renderingMode = UnityEngine.Rendering.Universal.RenderingMode.ForwardPlus;   // required by the GPU Resident Drawer
            AssetDatabase.CreateAsset(rendererData, RendererPath);

            pipeline = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }

        pipeline.supportsHDR = true;
        pipeline.shadowDistance = 40f;
        pipeline.shadowCascadeCount = 2;
        pipeline.useSRPBatcher = true;
        pipeline.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing;

        // The setter is internal: go through the serialized field, as the Inspector does.
        var serialized = new SerializedObject(pipeline);
        serialized.FindProperty("m_LightProbeSystem").intValue = (int)LightProbeSystem.ProbeVolumes;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipeline);

        // Quality levels carry no asset of their own here: they all fall back on this one.
        GraphicsSettings.defaultRenderPipeline = pipeline;

        PlayerSettings.colorSpace = ColorSpace.Linear;
        return EnsureAmbientOcclusion(pipeline);
    }

    // SSAO is a Renderer Feature: a sub-asset of the Renderer, listed in its features.
    private static ScreenSpaceAmbientOcclusion EnsureAmbientOcclusion(UniversalRenderPipelineAsset pipeline)
    {
        var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (rendererData == null) return null;

        foreach (ScriptableRendererFeature existing in rendererData.rendererFeatures)
        {
            if (existing is ScreenSpaceAmbientOcclusion found) return found;
        }

        var feature = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
        feature.name = "Screen Space Ambient Occlusion";
        AssetDatabase.AddObjectToAsset(feature, rendererData);
        rendererData.rendererFeatures.Add(feature);
        EditorUtility.SetDirty(rendererData);
        AssetDatabase.SaveAssets();

        // The Renderer keeps a map of its features' file ids; fill it as the Inspector would.
        var serialized = new SerializedObject(rendererData);
        SerializedProperty map = serialized.FindProperty("m_RendererFeatureMap");
        if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId))
        {
            map.arraySize = rendererData.rendererFeatures.Count;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        return feature;
    }

    // ------------------------------------------------------------- 01 - Eclairage

    private static string BuildLightingScene(Materials materials, ScreenSpaceAmbientOcclusion ambientOcclusion)
    {
        Scene scene = FreshScene();
        Camera camera = AddCamera(new Vector3(0f, 2.6f, -6.5f), new Vector3(0f, 1.3f, 0f));
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;

        // A corner and a subject: corners and contacts are where ambient occlusion shows.
        Block("Floor", new Vector3(0f, -0.1f, 0f), new Vector3(14f, 0.2f, 14f), materials.Floor);
        Block("Back wall", new Vector3(0f, 3f, 3f), new Vector3(14f, 6f, 0.3f), materials.White);
        Block("Side wall", new Vector3(-3.5f, 3f, 0f), new Vector3(0.3f, 6f, 14f), materials.White);
        Block("Pedestal", new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 1.2f), materials.White);
        GameObject bust = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bust.name = "Subject";
        bust.transform.position = new Vector3(0f, 1.7f, 0f);
        bust.transform.localScale = new Vector3(0.8f, 0.5f, 0.8f);
        bust.GetComponent<MeshRenderer>().sharedMaterial = materials.Crate;
        Ball("Head", new Vector3(0f, 2.45f, 0f), 0.55f, materials.Crate);
        Block("Crate", new Vector3(-2.6f, 0.45f, 2.2f), new Vector3(0.9f, 0.9f, 0.9f), materials.Crate);
        Block("Crate small", new Vector3(-2.1f, 0.25f, 2.4f), new Vector3(0.5f, 0.5f, 0.5f), materials.Crate);

        // Three-point lighting: the key decides, the fill opens, the rim outlines.
        Light key = AddLight("Key light (Directional)", LightType.Directional, new Vector3(0f, 6f, 0f), new Color(1f, 0.95f, 0.88f), 1.6f);
        key.transform.rotation = Quaternion.Euler(35f, 45f, 0f);
        key.shadows = LightShadows.Soft;

        Light fill = AddLight("Fill light (Point, no shadow)", LightType.Point, new Vector3(2.5f, 1.8f, -2.5f),
            new Color(0.75f, 0.85f, 1f), 0.8f, 8f);

        Light rim = AddLight("Rim light (Spot)", LightType.Spot, new Vector3(0.8f, 3.2f, 2.4f), Color.white, 6f, 8f);
        rim.transform.LookAt(new Vector3(0f, 1.9f, 0f));
        rim.spotAngle = 40f;

        LightingPanel panel = new GameObject("Panel").AddComponent<LightingPanel>();
        SetString(panel, "_title", "01 · Key, fill, rim, AO");
        SetString(panel, "_hint", "Éteignez chaque lumière : ce qui disparaît, c'est ce qu'elle apportait.");
        SetObject(panel, "_keyLight", key);
        SetObject(panel, "_fillLight", fill);
        SetObject(panel, "_rimLight", rim);
        SetObject(panel, "_ambientOcclusion", ambientOcclusion);

        return Save(scene, "01 - Eclairage", "01 - Trois lumieres", bakedGI: false);
    }

    // ------------------------------------------------------------- 02 - URP Asset

    private static string BuildUrpAssetScene(Materials materials)
    {
        Scene scene = FreshScene();
        Camera camera = AddCamera(new Vector3(-3f, 2.2f, -6f), new Vector3(0f, 1.2f, 12f));
        camera.farClipPlane = 250f;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        Block("Ground", new Vector3(0f, -0.1f, 60f), new Vector3(24f, 0.2f, 150f), materials.Floor);

        // Pillars running to 130 m: watch their shadows stop at Max Distance.
        for (int i = 0; i < 14; i++)
        {
            float z = i * 10f;
            Block("Pillar L " + i, new Vector3(-4f, 2f, z), new Vector3(0.6f, 4f, 0.6f), materials.White);
            Block("Pillar R " + i, new Vector3(4f, 2f, z + 5f), new Vector3(0.6f, 4f, 0.6f), materials.White);
        }

        // A thin fence: the jagged edges that Anti Aliasing smooths.
        for (int i = 0; i < 12; i++)
        {
            GameObject bar = Block("Fence bar " + i, new Vector3(-1.5f + i * 0.3f, 1f, 3f), new Vector3(0.03f, 2f, 0.03f), materials.Rock);
            bar.transform.rotation = Quaternion.Euler(0f, 0f, 12f);
        }

        // Emissive spheres above 1: HDR keeps their colour, LDR clips them to white.
        Ball("Glow 1", new Vector3(1.5f, 0.6f, 6f), 0.9f, materials.Glow);
        Ball("Glow 2", new Vector3(2.5f, 0.6f, 9f), 0.9f, materials.Glow);

        Light sun = AddLight("Sun (Directional)", LightType.Directional, new Vector3(0f, 10f, 0f), Color.white, 1.3f);
        sun.transform.rotation = Quaternion.Euler(30f, -60f, 0f);
        sun.shadows = LightShadows.Soft;

        Volume global = new GameObject("Global Volume").AddComponent<Volume>();
        global.isGlobal = true;
        global.sharedProfile = s_globalProfile;

        UrpAssetPanel panel = new GameObject("Panel").AddComponent<UrpAssetPanel>();
        SetString(panel, "_title", "02 · L'URP Asset, réglage par réglage");
        SetString(panel, "_hint", "Chaque contrôle écrit la propriété que montre l'Inspector de URP-Asset. Tout est remis en place à l'arrêt.");

        return Save(scene, "02 - URP Asset", "02 - Reglages", bakedGI: false);
    }

    // ---------------------------------------------------------------- 03 - Volumes

    private static string BuildVolumesScene(Materials materials)
    {
        Scene scene = FreshScene();

        Block("Path", new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 56f), materials.Floor);
        Block("Cave wall L", new Vector3(-3.2f, 2f, 0f), new Vector3(0.6f, 4f, 10f), materials.Rock);
        Block("Cave wall R", new Vector3(3.2f, 2f, 0f), new Vector3(0.6f, 4f, 10f), materials.Rock);
        Block("Cave roof", new Vector3(0f, 4.2f, 0f), new Vector3(7f, 0.6f, 10f), materials.Rock);

        foreach (float z in new[] { -16f, -8f, 0f, 8f, 16f })
        {
            Ball("Glow", new Vector3(-2f, 0.6f, z), 0.8f, materials.Glow);
            Ball("Glow", new Vector3(2f, 0.6f, z + 2f), 0.8f, materials.Glow);
        }

        Light sun = AddLight("Sun (Directional)", LightType.Directional, new Vector3(0f, 10f, 0f), Color.white, 1.3f);
        sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        sun.shadows = LightShadows.Soft;

        GameObject walkerObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        walkerObject.name = "Walker";
        Object.DestroyImmediate(walkerObject.GetComponent<Collider>());
        walkerObject.GetComponent<MeshRenderer>().sharedMaterial = materials.Red;
        Walker walker = walkerObject.AddComponent<Walker>();

        Camera camera = AddCamera(Vector3.zero, Vector3.forward);
        camera.transform.SetParent(walkerObject.transform, false);
        camera.transform.localPosition = new Vector3(0f, 1.6f, -4.5f);
        camera.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        Volume global = new GameObject("Global Volume").AddComponent<Volume>();
        global.isGlobal = true;
        global.sharedProfile = s_globalProfile;

        var caveObject = new GameObject("Cave Volume (local)");
        caveObject.transform.position = new Vector3(0f, 2f, 0f);
        BoxCollider box = caveObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(7f, 5f, 10f);
        Volume cave = caveObject.AddComponent<Volume>();
        cave.isGlobal = false;
        cave.blendDistance = 4f;
        cave.priority = 1f;
        cave.sharedProfile = CaveProfile();

        VolumesPanel panel = new GameObject("Panel").AddComponent<VolumesPanel>();
        SetString(panel, "_title", "03 · Finir l'image : les Volumes");
        SetString(panel, "_hint", "La capsule traverse la grotte : son Volume local fond sur 4 m, priorité 1.");
        SetObject(panel, "_walker", walker);
        SetObject(panel, "_camera", camera);
        SetObject(panel, "_globalVolume", global);
        SetObject(panel, "_caveVolume", cave);

        return Save(scene, "03 - Volumes", "03 - Grotte", bakedGI: false);
    }

    private static VolumeProfile GlobalProfile()
    {
        VolumeProfile profile = FreshProfile("Global.asset");

        Tonemapping tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.value = TonemappingMode.Neutral;

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 1f;
        bloom.intensity.value = 1f;

        ColorAdjustments color = profile.Add<ColorAdjustments>(false);
        color.postExposure.Override(0f);

        Vignette vignette = profile.Add<Vignette>(false);
        vignette.intensity.Override(0.2f);

        SaveProfile(profile);
        return profile;
    }

    private static VolumeProfile CaveProfile()
    {
        VolumeProfile profile = FreshProfile("Cave.asset");

        ColorAdjustments color = profile.Add<ColorAdjustments>(false);
        color.postExposure.Override(-0.8f);
        color.colorFilter.Override(new Color(0.55f, 0.7f, 1f));
        color.saturation.Override(-20f);

        Vignette vignette = profile.Add<Vignette>(false);
        vignette.intensity.Override(0.45f);

        SaveProfile(profile);
        return profile;
    }

    // ------------------------------------------------------- 04 - Bake et sondes

    private static string BuildBakedScene(Materials materials)
    {
        Scene scene = FreshScene();
        Room room = BuildRoom(materials, baked: true);

        // The dynamic object: no lightmap, it reads the probes.
        Orbiter orbiter = Ball("Dynamic sphere", new Vector3(3.5f, 1f, 0f), 1.2f, materials.White).AddComponent<Orbiter>();

        var probes = new GameObject("Adaptive Probe Volume");
        ProbeVolume probeVolume = probes.AddComponent<ProbeVolume>();
        probeVolume.mode = ProbeVolume.Mode.Global;

        // A Reflection Probe baked with the lighting: what the metal sphere reflects.
        Ball("Metal sphere", new Vector3(-1f, 0.7f, -1.5f), 1.4f, materials.Metal);
        var reflection = new GameObject("Reflection Probe");
        reflection.transform.position = new Vector3(0f, 2.5f, 0f);
        ReflectionProbe probe = reflection.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Baked;
        probe.size = new Vector3(12f, 5f, 12f);
        probe.boxProjection = true;
        probe.resolution = 256;

        BakedPanel panel = new GameObject("Panel").AddComponent<BakedPanel>();
        SetString(panel, "_title", "04 · Cuire, et les sondes");
        SetString(panel, "_hint", "Generate Lighting, puis essayez de changer ce qui a été cuit.");
        SetObject(panel, "_sun", room.Sun);
        SetObjects(panel, "_bakedLamps", room.Lamps);
        SetObject(panel, "_orbiter", orbiter);
        SetObject(panel, "_reflectionProbe", probe);

        return Save(scene, "04 - Bake et sondes", "04 - Salle cuite", bakedGI: true);
    }

    // ------------------------------------------------------------ 05 - Temps reel

    private static string BuildRealtimeScene(Materials materials)
    {
        Scene scene = FreshScene();
        Room room = BuildRoom(materials, baked: false);
        Ball("Dynamic sphere", new Vector3(3.5f, 1f, 0f), 1.2f, materials.White).AddComponent<Orbiter>();
        foreach (Light lamp in room.Lamps) lamp.gameObject.AddComponent<TorchFlicker>();

        RealtimePanel panel = new GameObject("Panel").AddComponent<RealtimePanel>();
        SetString(panel, "_title", "05 · La même salle, en temps réel");
        SetString(panel, "_hint", "Comparez avec 04 : tout bouge, rien n'est cuit, pas de rebond rouge.");
        SetObject(panel, "_sun", room.Sun);
        SetObjects(panel, "_lamps", room.Lamps);

        return Save(scene, "05 - Temps reel", "05 - Salle temps reel", bakedGI: false);
    }

    private sealed class Room
    {
        public Light Sun;
        public Light[] Lamps;
    }

    // The room of chapters 4 and 5: the same geometry, baked or not.
    private static Room BuildRoom(Materials materials, bool baked)
    {
        AddCamera(new Vector3(0f, 6f, -11f), new Vector3(0f, 1f, 0.5f));

        GameObject[] statics =
        {
            Block("Floor", new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 12f), materials.Floor),
            Block("Back wall", new Vector3(0f, 2.5f, 6f), new Vector3(12f, 5f, 0.3f), materials.White),
            Block("Left wall", new Vector3(-6f, 2.5f, 0f), new Vector3(0.3f, 5f, 12f), materials.White),
            Block("Red wall", new Vector3(6f, 2.5f, 0f), new Vector3(0.3f, 5f, 12f), materials.Red),
            Block("Half ceiling", new Vector3(0f, 5.1f, 3f), new Vector3(12f, 0.2f, 6f), materials.White),
            Block("Crate 1", new Vector3(-3f, 0.6f, 3f), new Vector3(1.2f, 1.2f, 1.2f), materials.Crate),
            Block("Crate 2", new Vector3(-2f, 0.4f, 4f), new Vector3(0.8f, 0.8f, 0.8f), materials.Crate),
            Block("Pillar", new Vector3(2.5f, 2.5f, 3.5f), new Vector3(0.7f, 5f, 0.7f), materials.White)
        };
        if (baked)
        {
            foreach (GameObject go in statics) Static(go);
        }

        Light sun = AddLight(baked ? "Sun (Directional, Mixed)" : "Sun (Directional, Realtime)", LightType.Directional,
            new Vector3(0f, 10f, 0f), Color.white, 1.4f);
        sun.transform.rotation = Quaternion.Euler(40f, 60f, 0f);
        sun.shadows = LightShadows.Soft;
        sun.lightmapBakeType = baked ? LightmapBakeType.Mixed : LightmapBakeType.Realtime;

        var lampColor = new Color(1f, 0.7f, 0.4f);
        string mode = baked ? "Baked" : "Realtime";
        var lamps = new[]
        {
            AddLight("Lamp 1 (Point, " + mode + ")", LightType.Point, new Vector3(-4.5f, 3.5f, 4.5f), lampColor, 2.5f, 7f),
            AddLight("Lamp 2 (Point, " + mode + ")", LightType.Point, new Vector3(-4.5f, 3.5f, -3f), lampColor, 2f, 7f)
        };
        foreach (Light lamp in lamps)
        {
            lamp.lightmapBakeType = baked ? LightmapBakeType.Baked : LightmapBakeType.Realtime;
            lamp.shadows = baked ? LightShadows.Soft : LightShadows.None;
        }

        return new Room { Sun = sun, Lamps = lamps };
    }

    // ------------------------------------------------------------------ materials

    /// <summary>Every material of the companion, created once and reused by all scenes.</summary>
    private sealed class Materials
    {
        public readonly Material Floor = Lit("Floor", new Color(0.62f, 0.6f, 0.57f));
        public readonly Material White = Lit("White", new Color(0.85f, 0.85f, 0.85f));
        public readonly Material Red = Lit("Red", new Color(0.8f, 0.08f, 0.07f));
        public readonly Material Crate = Lit("Crate", new Color(0.55f, 0.42f, 0.3f));
        public readonly Material Rock = Lit("Rock", new Color(0.22f, 0.22f, 0.25f));
        public readonly Material Glow = Emissive("Glow", new Color(1f, 0.45f, 0.1f), 4f);

        public readonly Material Metal = Shiny("Metal", new Color(0.9f, 0.9f, 0.92f));
    }

    private static Material Lit(string name, Color color)
    {
        string path = MaterialsFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find(LitShader));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Shiny(string name, Color color)
    {
        Material material = Lit(name, color);
        material.SetFloat("_Metallic", 1f);
        material.SetFloat("_Smoothness", 0.95f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Emissive(string name, Color color, float intensity)
    {
        Material material = Lit(name, color);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * intensity);   // above 1: the bloom catches it
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static VolumeProfile FreshProfile(string fileName)
    {
        string path = ProfilesFolder + "/" + fileName;
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        return profile;
    }

    // Volume components are sub-assets of their profile.
    private static void SaveProfile(VolumeProfile profile)
    {
        foreach (VolumeComponent component in profile.components)
        {
            component.name = component.GetType().Name;
            AssetDatabase.AddObjectToAsset(component, profile);
        }
        EditorUtility.SetDirty(profile);
    }

    // --------------------------------------------------------------------- scenes

    private static Scene FreshScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Ambient;
        return scene;
    }

    private static string Save(Scene scene, string folder, string name, bool bakedGI)
    {
        EnsureFolder(ScenesFolder, folder);
        string scenePath = ScenesFolder + "/" + folder + "/" + name + ".unity";

        string settingsPath = ScenesFolder + "/" + folder + "/" + name + " - Lighting.lighting";
        AssetDatabase.DeleteAsset(settingsPath);
        var lighting = new LightingSettings
        {
            name = name + " - Lighting",
            bakedGI = bakedGI,
            realtimeGI = false,
            mixedBakeMode = MixedLightingMode.IndirectOnly,
            lightmapResolution = 20f,
            autoGenerate = false
        };
        AssetDatabase.CreateAsset(lighting, settingsPath);
        Lightmapping.lightingSettings = lighting;

        EditorSceneManager.SaveScene(scene, scenePath);
        return scenePath;
    }

    private static Camera AddCamera(Vector3 position, Vector3 target)
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        go.transform.position = position;
        go.transform.LookAt(target);

        Camera camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.55f, 0.62f, 0.72f);
        go.AddComponent<UniversalAdditionalCameraData>();
        go.AddComponent<AudioListener>();
        return camera;
    }

    private static Light AddLight(string name, LightType type, Vector3 position, Color color, float intensity, float range = 10f)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        Light light = go.AddComponent<Light>();
        light.type = type;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        light.lightmapBakeType = LightmapBakeType.Realtime;
        return light;
    }

    private static GameObject Block(string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    private static GameObject Ball(string name, Vector3 position, float diameter, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = Vector3.one * diameter;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    private static void Static(GameObject go)
    {
        GameObjectUtility.SetStaticEditorFlags(go,
            StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
    }


    // -------------------------------------------------------------- serialization

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    private static void SetObject(Object target, string field, Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) throw new System.InvalidOperationException($"CompanionSetup: no field {field} on {target}.");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjects(Object target, string field, Object[] values)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) throw new System.InvalidOperationException($"CompanionSetup: no field {field} on {target}.");
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(Object target, string field, string value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) throw new System.InvalidOperationException($"CompanionSetup: no field {field} on {target}.");
        property.stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
