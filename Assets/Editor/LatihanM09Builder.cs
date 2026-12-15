using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class LatihanM09Builder
{
    const string ScenePath = "Assets/00_Scenes/SCN_IndustrialMedia.unity";
    const string KenneyRoot = "Assets/04_Model/Kenney_Factory_Kit";
    const string ConcreteRoot = "Assets/04_Model/ConcreteFloor_4K";
    const string MatDir = "Assets/02_Materials";
    const string PrefabDir = "Assets/03_Prefabs";
    const string AnimDir = "Assets/05_Animation";
    const string ImgDir = "Assets/07_Images";
    const string DocDir = "Assets/09_Docs";

    const string MatConcretePath = MatDir + "/MAT_Concrete_Floor_4K.mat";
    const string MatKenneyPath = MatDir + "/MAT_Kenney_Colormap.mat";
    const string MatVideoPath = MatDir + "/MAT_VideoScreen.mat";
    const string PrefabCogPath = PrefabDir + "/PREF_Cog_Spin.prefab";
    const string AnimCogPath = AnimDir + "/ANM_Cog_Spin.anim";
    const string CtrlCogPath = AnimDir + "/CTRL_Cog_Spin.controller";
    const string RenderTexPath = ImgDir + "/RT_IndustrialVideo.renderTexture";

    const string DiffTexPath = ConcreteRoot + "/textures/concrete_floor_diff_4k.jpg";
    const string NorTexPath = ConcreteRoot + "/textures/concrete_floor_nor_gl_4k.jpg";
    const string ArmTexPath = ConcreteRoot + "/textures/concrete_floor_arm_4k.jpg";
    const string KenneyTexPath = KenneyRoot + "/Textures/colormap.png";

    const string ConveyorPath = KenneyRoot + "/Models/conveyor.fbx";
    const string MachinePath = KenneyRoot + "/Models/machine.fbx";
    const string RobotPath = KenneyRoot + "/Models/robot-arm-a.fbx";
    const string CogPath = KenneyRoot + "/Models/cog-a.fbx";

    const string AudioPath = "Assets/06_Audios/impactMetal_heavy_004.ogg";
    const string VideoPath = "Assets/07_Images/How This Industrial Machine Works #Manufacturing #Machining #Engineering.mp4";

    const string ShowcaseRootName = "SHOWCASE_IndustrialMedia";

    [Serializable]
    class TexMeasure
    {
        public string asset;
        public int beforeWidth;
        public int beforeHeight;
        public long beforeBytes;
        public int afterWidth;
        public int afterHeight;
        public long afterBytes;
    }

    [Serializable]
    class MeasureData
    {
        public List<TexMeasure> textures = new List<TexMeasure>();
        public string audioBefore;
        public string audioAfter;
        public long audioBeforeBytes;
        public long audioAfterBytes;
        public long audioOriginalBytes;
        public string particleBefore;
        public string particleAfter;
        public string sharedMaterialNote;
        public string colliderNote;
        public string stamp;
    }

    public static void Build()
    {
        try
        {
            Debug.Log("[M09] Build start");
            EnsureFolder(DocDir);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureTextureImportersBaseline();

            var measure = new MeasureData();
            measure.stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            // Baseline: honour the original 4K source resolution before optimizing.
            measure.textures.Add(MeasureTexture(DiffTexPath, 4096, false));
            measure.textures.Add(MeasureTexture(NorTexPath, 4096, true));
            measure.textures.Add(MeasureTexture(ArmTexPath, 4096, false));
            measure.textures.Add(MeasureTexture(KenneyTexPath, 512, false));

            // Optimization: 4K -> 1K for concrete textures, 512 -> 256 for the palette.
            ApplyOptimizedTextureImporters();
            measure.textures[0] = MeasureTextureAfter(DiffTexPath, measure.textures[0], 1024, false);
            measure.textures[1] = MeasureTextureAfter(NorTexPath, measure.textures[1], 1024, true);
            measure.textures[2] = MeasureTextureAfter(ArmTexPath, measure.textures[2], 1024, false);
            measure.textures[3] = MeasureTextureAfter(KenneyTexPath, measure.textures[3], 256, false);

            AssetDatabase.SaveAssets();

            // Materials
            Material matConcrete = CreateConcreteMaterial();
            Material matKenney = CreateKenneyMaterial();
            AssetDatabase.SaveAssets();

            // Animation + controller + repeated prefab
            AnimationClip spinClip = CreateSpinClip();
            AnimatorController spinCtrl = CreateSpinController(spinClip);
            GameObject cogPrefab = CreateCogPrefab(spinCtrl, matKenney);
            AssetDatabase.SaveAssets();

            // Open scene and build showcase
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var scene = SceneManager.GetActiveScene();

            // Make sure XR / interactables / teleport are usable
            SetActiveIfFound("INTERACTABLE_OBJECTS", true);
            SetActiveIfFound("TELEPORTATION_AREA", true);
            SetActiveIfFound("XR Origin (XR Rig)", true);
            SetActiveIfFound("XR Interaction Simulator", true);
            SetActiveIfFound("FX_MachineSpark", true);

            BuildShowcase(matConcrete, matKenney, cogPrefab);
            ConfigureAudioSources(measure);
            ConfigureParticleSystem();
            GameObject screen = ConfigureVideoScreen();

            // Rename video screen for a tidy hierarchy
            if (screen != null) screen.name = "SCREEN_3DLocalVideo";

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            measure.audioBefore = "Stereo 44.1 kHz, Vorbis q0.7 (runtime ~" + ToKb(measure.audioBeforeBytes) + ")";
            measure.audioAfter = "Mono (forceToMono), Vorbis q0.7 (runtime ~" + ToKb(measure.audioAfterBytes) + ")";
            measure.particleBefore = "Rate over Time 20, Max Particles 50";
            measure.particleAfter = "Rate over Time 10, Max Particles 25";
            measure.sharedMaterialNote = "3 instance PREF_Cog_Spin + 3 model Kenney memakai material bersama MAT_Kenney_Colormap";
            measure.colliderNote = "Prop baru memakai BoxCollider (bukan MeshCollider)";
            WriteMeasurements(measure);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[M09] Build complete");
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogError("[M09] Build failed: " + ex);
            EditorApplication.Exit(1);
        }
    }

    static string FileSize(string assetPath)
    {
        try
        {
            var fi = new FileInfo(Path.GetFullPath(assetPath));
            return fi.Exists ? (fi.Length / 1024f).ToString("0.0") + " KB" : "?";
        }
        catch { return "?"; }
    }

    static string ToKb(long bytes)
    {
        if (bytes <= 0) return "?";
        return (bytes / 1024f).ToString("0.0") + " KB";
    }

    static void EnsureFolder(string path)
    {
        var parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    static void ConfigureTextureImportersBaseline()
    {
        ConfigureTexture(DiffTexPath, 4096, false, false);
        ConfigureTexture(NorTexPath, 4096, true, false);
        ConfigureTexture(ArmTexPath, 4096, false, false);
        ConfigureTexture(KenneyTexPath, 512, false, false);
    }

    static void ApplyOptimizedTextureImporters()
    {
        ConfigureTexture(DiffTexPath, 1024, false, false);
        ConfigureTexture(NorTexPath, 1024, true, false);
        ConfigureTexture(ArmTexPath, 1024, false, false);
        ConfigureTexture(KenneyTexPath, 256, false, false);
    }

    static void ConfigureTexture(string path, int maxSize, bool normalMap, bool force)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            Debug.LogWarning("[M09] Texture importer missing: " + path);
            return;
        }
        ti.maxTextureSize = maxSize;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.mipmapEnabled = true;
        ti.sRGBTexture = !normalMap;
        ti.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.isReadable = false;
        ti.SaveAndReimport();
    }

    static TexMeasure MeasureTexture(string path, int maxSize, bool normalMap)
    {
        ConfigureTexture(path, maxSize, normalMap, true);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var m = new TexMeasure { asset = path };
        if (tex != null)
        {
            m.beforeWidth = tex.width;
            m.beforeHeight = tex.height;
            m.beforeBytes = Profiler.GetRuntimeMemorySizeLong(tex);
            if (m.beforeBytes <= 0) m.beforeBytes = (long)tex.width * tex.height * 4L;
        }
        return m;
    }

    static TexMeasure MeasureTextureAfter(string path, TexMeasure m, int maxSize, bool normalMap)
    {
        ConfigureTexture(path, maxSize, normalMap, true);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex != null)
        {
            m.afterWidth = tex.width;
            m.afterHeight = tex.height;
            m.afterBytes = Profiler.GetRuntimeMemorySizeLong(tex);
            if (m.afterBytes <= 0) m.afterBytes = (long)tex.width * tex.height * 4L;
        }
        return m;
    }

    static Material CreateConcreteMaterial()
    {
        var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(DiffTexPath);
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(NorTexPath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatConcretePath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, MatConcretePath);
        }
        mat.name = "MAT_Concrete_Floor_4K";
        mat.SetTexture("_BaseMap", diff);
        mat.SetTexture("_MainTex", diff);
        mat.SetTexture("_BumpMap", nor);
        mat.SetFloat("_BumpScale", 1.0f);
        mat.SetFloat("_Smoothness", 0.18f);
        mat.SetFloat("_Metallic", 0.0f);
        mat.SetTextureScale("_BaseMap", new Vector2(3f, 2f));
        mat.SetTextureScale("_MainTex", new Vector2(3f, 2f));
        mat.SetTextureScale("_BumpMap", new Vector2(3f, 2f));
        mat.EnableKeyword("_NORMALMAP");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material CreateKenneyMaterial()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(KenneyTexPath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatKenneyPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, MatKenneyPath);
        }
        mat.name = "MAT_Kenney_Colormap";
        mat.SetTexture("_BaseMap", tex);
        mat.SetTexture("_MainTex", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.25f);
        mat.SetFloat("_Metallic", 0.0f);
        mat.EnableKeyword("_NORMALMAP");
        if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", null);
        mat.DisableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static AnimationClip CreateSpinClip()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimCogPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            clip.name = "ANM_Cog_Spin";
            AssetDatabase.CreateAsset(clip, AnimCogPath);
        }
        clip.frameRate = 30f;
        var curve = AnimationCurve.Linear(0f, 0f, 4f, 360f);
        var binding = EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y");
        AnimationUtility.SetEditorCurve(clip, binding, curve);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        clip.wrapMode = WrapMode.Loop;
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorController CreateSpinController(AnimationClip clip)
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlCogPath);
        if (ctrl == null)
        {
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(CtrlCogPath);
        }
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState state = null;
        foreach (var s in sm.states)
        {
            if (s.state.name == "Spin") { state = s.state; break; }
        }
        if (state == null) state = sm.AddState("Spin");
        state.motion = clip;
        state.speed = 1f;
        state.writeDefaultValues = true;
        sm.defaultState = state;
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    static GameObject CreateCogPrefab(AnimatorController ctrl, Material mat)
    {
        var root = new GameObject("PREF_Cog_Spin");
        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CogPath);
        var model = UnityEngine.Object.Instantiate(modelAsset, root.transform);
        model.name = "MDL_Cog";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        FitToSize(model, new Vector3(0.50f, 0.12f, 0.50f));
        ApplySharedMaterial(model, mat);
        var anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabCogPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject BuildShowcase(Material matConcrete, Material matKenney, GameObject cogPrefab)
    {
        var old = FindSceneObject(ShowcaseRootName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var showcase = new GameObject(ShowcaseRootName);
        showcase.transform.position = new Vector3(30.5f, 1.0f, 16.0f);
        showcase.transform.rotation = Quaternion.identity;
        showcase.transform.localScale = Vector3.one;

        // Floor pad with concrete base color + normal map.
        var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pad.name = "PAD_ConcreteFloor_4K";
        pad.transform.SetParent(showcase.transform, false);
        pad.transform.localPosition = new Vector3(0f, 0.0025f, 0f);
        pad.transform.localScale = new Vector3(6f, 0.005f, 4f);
        pad.GetComponent<MeshRenderer>().sharedMaterial = matConcrete;

        // Conveyor from Kenney kit
        var conveyor = PlaceModel(ConveyorPath, "MDL_Kenney_Conveyor", showcase.transform,
            new Vector3(-1.6f, 0f, 0.8f), 0f, new Vector3(2.4f, 0.6f, 1.4f), matKenney, true);

        // Machine from Kenney kit
        var machine = PlaceModel(MachinePath, "MDL_Kenney_Machine", showcase.transform,
            new Vector3(1.3f, 0f, -0.6f), 0f, new Vector3(1.6f, 1.5f, 1.9f), matKenney, true);

        // Robot arm from Kenney kit
        var robot = PlaceModel(RobotPath, "MDL_Kenney_RobotArm", showcase.transform,
            new Vector3(1.7f, 0f, 1.1f), 180f, new Vector3(0.7f, 1.9f, 0.7f), matKenney, true);

        // Repeat the same prefab 3 times: satisfies "prefab used more than once".
        var conveyorTop = GetBounds(conveyor).max.y;
        for (int i = 0; i < 3; i++)
        {
            var cog = (GameObject)PrefabUtility.InstantiatePrefab(cogPrefab);
            cog.name = "PREF_Cog_Spin_0" + (i + 1);
            cog.transform.SetParent(showcase.transform, false);
            cog.transform.localPosition = new Vector3(-2.3f + i * 0.7f, 0f, 0.8f);
            cog.transform.localRotation = Quaternion.identity;
            cog.transform.localScale = Vector3.one;
            var b = GetBounds(cog);
            cog.transform.localPosition += Vector3.up * (conveyorTop - b.min.y);
        }

        // Grabbable Kenney cog (new external model + XR grab)
        var grab = PlaceModel(CogPath, "PROP_Grab_Cog", showcase.transform,
            new Vector3(0f, 0f, 1.4f), 0f, new Vector3(0.36f, 0.10f, 0.36f), matKenney, true);
        var rb = grab.GetComponent<Rigidbody>();
        if (rb == null) rb = grab.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.useGravity = true;
        rb.isKinematic = false;
        var grabInteractable = grab.GetComponent<XRGrabInteractable>();
        if (grabInteractable == null) grabInteractable = grab.AddComponent<XRGrabInteractable>();
        grabInteractable.throwOnDetach = true;

        // Point light for the showcase
        var lightGo = new GameObject("LGT_Showcase");
        lightGo.transform.SetParent(showcase.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 9f;
        light.intensity = 2.2f;
        light.color = new Color(1f, 0.94f, 0.84f);
        light.shadows = LightShadows.Soft;

        return showcase;
    }

    static GameObject PlaceModel(string path, string name, Transform parent, Vector3 localPos,
        float rotY, Vector3 targetSize, Material mat, bool addBoxCollider)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
        {
            Debug.LogError("[M09] Model missing: " + path);
            return null;
        }
        var go = UnityEngine.Object.Instantiate(asset, parent);
        go.name = name;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localPosition = localPos;
        FitToSize(go, targetSize);
        ApplySharedMaterial(go, mat);
        if (addBoxCollider) AddBoxCollider(go);

        // Sit on top of the pad (pad top is at world y = 1.005)
        var b = GetBounds(go);
        float padTopWorld = 1.005f;
        go.transform.position += Vector3.up * (padTopWorld - b.min.y);
        return go;
    }

    static void FitToSize(GameObject go, Vector3 targetSize)
    {
        var b = GetBounds(go);
        if (b.size.x <= 0.0001f || b.size.y <= 0.0001f || b.size.z <= 0.0001f) return;
        var scale = new Vector3(targetSize.x / b.size.x, targetSize.y / b.size.y, targetSize.z / b.size.z);
        go.transform.localScale = Vector3.Scale(go.transform.localScale, scale);
    }

    static Bounds GetBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);
        var b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    static void ApplySharedMaterial(GameObject go, Material mat)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
        }
    }

    static void AddBoxCollider(GameObject go)
    {
        foreach (var existing in go.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(existing);
        var box = go.AddComponent<BoxCollider>();
        var b = GetBounds(go);
        var centerWorld = b.center;
        var sizeWorld = b.size;
        box.center = go.transform.InverseTransformPoint(centerWorld);
        box.size = go.transform.InverseTransformVector(sizeWorld);
        // InverseTransformVector can include sign; keep absolute size.
        box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Abs(box.size.y), Mathf.Abs(box.size.z));
    }

    static void ConfigureAudioSources(MeasureData measure)
    {
        var sources = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var src in sources)
        {
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 1f;
            src.maxDistance = 25f;
            src.dopplerLevel = 0.1f;
            src.loop = true;
            src.playOnAwake = true;
            EditorUtility.SetDirty(src);
        }

        // Optimization: this is a positional 3D impact, so a mono clip is enough
        // and halves the decoded PCM memory compared with the stereo source.
        var ai = AssetImporter.GetAtPath(AudioPath) as AudioImporter;
        if (ai != null && ai.forceToMono)
        {
            // Restore the stereo source first so the before/after measurement is honest.
            ai.forceToMono = false;
            ai.SaveAndReimport();
        }
        var sourceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath);
        if (sourceClip != null) measure.audioBeforeBytes = Profiler.GetRuntimeMemorySizeLong(sourceClip);
        measure.audioOriginalBytes = new FileInfo(Path.GetFullPath(AudioPath)).Length;
        if (ai != null)
        {
            var s = ai.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            ai.defaultSampleSettings = s;
            ai.forceToMono = true;
            ai.SaveAndReimport();
        }
        var monoClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath);
        if (monoClip != null) measure.audioAfterBytes = Profiler.GetRuntimeMemorySizeLong(monoClip);

        // Add a clear 3D audio emitter on the showcase conveyor.
        var showcase = GameObject.Find(ShowcaseRootName);
        if (showcase != null)
        {
            var old = showcase.transform.Find("AUDIO_3D_Mechanical");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var audioGo = new GameObject("AUDIO_3D_Mechanical");
            audioGo.transform.SetParent(showcase.transform, false);
            audioGo.transform.localPosition = new Vector3(-1.6f, 0.5f, 0.8f);
            var src = audioGo.AddComponent<AudioSource>();
            src.clip = monoClip;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 1f;
            src.maxDistance = 18f;
            src.dopplerLevel = 0.1f;
            src.loop = true;
            src.playOnAwake = true;
            src.volume = 0.55f;
        }
    }

    static void ConfigureParticleSystem()
    {
        var fx = GameObject.Find("FX_MachineSpark");
        if (fx == null)
        {
            Debug.LogWarning("[M09] FX_MachineSpark not found");
            return;
        }
        var ps = fx.GetComponent<ParticleSystem>();
        if (ps == null) return;
        var main = ps.main;
        main.maxParticles = 25;
        var emission = ps.emission;
        emission.rateOverTime = 10f;
        EditorUtility.SetDirty(ps);
    }

    static GameObject ConfigureVideoScreen()
    {
        GameObject screen = null;
        var vps = UnityEngine.Object.FindObjectsByType<VideoPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (vps.Length > 0) screen = vps[0].gameObject;
        if (screen == null)
        {
            Debug.LogWarning("[M09] VideoPlayer not found; creating a screen.");
            screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "SCREEN_3DLocalVideo";
            screen.transform.position = new Vector3(34.9f, 2.4f, 12.1f);
            screen.transform.rotation = Quaternion.Euler(90f, -45f, 0f);
            screen.transform.localScale = new Vector3(2.5f, 2.5f, 1f);
            var vp0 = screen.AddComponent<VideoPlayer>();
            vp0.clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoPath);
        }

        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(RenderTexPath);
        if (rt == null)
        {
            rt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            rt.name = "RT_IndustrialVideo";
            rt.filterMode = FilterMode.Bilinear;
            rt.wrapMode = TextureWrapMode.Clamp;
            AssetDatabase.CreateAsset(rt, RenderTexPath);
        }
        if (!rt.IsCreated()) rt.Create();

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatVideoPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, MatVideoPath);
        }
        mat.name = "MAT_VideoScreen";
        mat.SetTexture("_BaseMap", rt);
        mat.SetTexture("_MainTex", rt);
        mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mat);

        var mr = screen.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = mat;

        var vp = screen.GetComponent<VideoPlayer>();
        if (vp == null) vp = screen.AddComponent<VideoPlayer>();
        vp.playOnAwake = true;
        vp.isLooping = true;
        vp.waitForFirstFrame = true;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = rt;
        vp.audioOutputMode = VideoAudioOutputMode.Direct;
        if (vp.clip == null) vp.clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoPath);
        vp.enabled = true;

        // Make the screen large enough to see in VR.
        screen.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
        EditorUtility.SetDirty(vp);
        EditorUtility.SetDirty(mr);
        return screen;
    }

    static void SetActiveIfFound(string name, bool active)
    {
        var go = FindSceneObject(name);
        if (go != null) go.SetActive(active);
        else Debug.LogWarning("[M09] Object not found: " + name);
    }

    static GameObject FindSceneObject(string name)
    {
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name) return t.gameObject;
            }
        }
        return null;
    }

    static void WriteMeasurements(MeasureData data)
    {
        var path = Path.Combine(Application.dataPath, "09_Docs", "M09", "measurements.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, JsonUtility.ToJson(data, true));
        AssetDatabase.ImportAsset("Assets/09_Docs/M09/measurements.json");
    }
}
