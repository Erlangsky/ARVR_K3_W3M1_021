using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>
/// Membuat AREA_DEMONSTRASI baru:
///   ENVIRONMENT
///   └── Produksi
///       ├── AREA_DEMONSTRASI
///       │   ├── SHOWCASE_IndustrialMedia (model + texture display)
///       │   ├── SIGN_AreaDemonstrasi (gapura + tulisan)
///       │   └── TELEPORT_DemoAnchor
///       └── START_POINT
///           ├── PAD_StartPoint
///           ├── SIGN_StartPoint
///           └── TELEPORT_StartAnchor
///
/// Menu: Tools > M09 > Build Demo Area
/// </summary>
[InitializeOnLoad]
public static class M09DemoArea
{
    const string ScenePath = "Assets/00_Scenes/SCN_IndustrialMedia.unity";
    const string MarkerPath = "Temp/M09DemoArea.request";
    const string AnchorPrefabPath =
        "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/DemoAssets/Prefabs/Teleport/Teleport Anchor.prefab";

    const string DiffTex = "Assets/04_Model/ConcreteFloor_4K/textures/concrete_floor_diff_4k.jpg";
    const string NorTex = "Assets/04_Model/ConcreteFloor_4K/textures/concrete_floor_nor_gl_4k.jpg";
    const string KenneyTex = "Assets/04_Model/Kenney_Factory_Kit/Textures/colormap.png";

    const string MatBase = "Assets/02_Materials/MAT_Demo_Board_ConcreteBase.mat";
    const string MatNormal = "Assets/02_Materials/MAT_Demo_Board_ConcreteNormal.mat";
    const string MatKenney = "Assets/02_Materials/MAT_Demo_Board_KenneyColormap.mat";
    const string MatBackdrop = "Assets/02_Materials/MAT_Demo_Backdrop.mat";
    const string MatMetal = "Assets/02_Materials/MAT_Demo_Metal.mat";
    const string MatStart = "Assets/02_Materials/MAT_Demo_StartPad.mat";

    static M09DemoArea()
    {
        EditorApplication.delayCall += AutoRun;
    }

    static void AutoRun()
    {
        if (!File.Exists(MarkerPath)) return;
        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            File.Delete(MarkerPath);
            return;
        }
        try
        {
            Build();
            Debug.Log("[M09] Auto-build AREA_DEMONSTRASI selesai.");
        }
        finally
        {
            if (File.Exists(MarkerPath)) File.Delete(MarkerPath);
            AssetDatabase.Refresh();
        }
    }

    [MenuItem("Tools/M09/Build Demo Area")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        GameObject Find(string name)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t.gameObject;
            return null;
        }

        var showcase = Find("SHOWCASE_IndustrialMedia");
        var produksi = Find("Produksi");
        if (showcase == null || produksi == null)
        {
            Debug.LogError("[M09] SHOWCASE_IndustrialMedia / Produksi tidak ditemukan.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(showcase, "Build Demo Area");
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Build M09 Demo Area");

        // --- AREA_DEMONSTRASI ---
        var area = Find("AREA_DEMONSTRASI");
        if (area == null)
        {
            area = new GameObject("AREA_DEMONSTRASI");
            area.transform.SetParent(produksi.transform, false);
            area.transform.position = showcase.transform.position;
            area.transform.rotation = Quaternion.identity;
            area.transform.localScale = Vector3.one;
            Undo.RegisterCreatedObjectUndo(area, "Create AREA_DEMONSTRASI");
        }
        if (showcase.transform.parent != area.transform)
            showcase.transform.SetParent(area.transform, true);

        var texGroup = EnsureGroup(showcase, "GROUP_TextureDisplay");
        BuildTextureDisplay(texGroup);

        // Lampu pameran dipindah ke depan panel texture supaya cahayanya tidak
        // terhalang dinding panel (sebelumnya berada tepat di dalam panel).
        var showcaseLight = Find("LGT_Showcase");
        if (showcaseLight != null)
        {
            showcaseLight.transform.localPosition = new Vector3(1.3f, 2.7f, 0f);
            EditorUtility.SetDirty(showcaseLight);
        }

        BuildAreaSign(area);
        var start = BuildStartPoint(produksi, area);
        AddTeleportArea(Find("PAD_ConcreteFloor_4K"));
        BuildTeleportAnchors(area, start);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[M09] AREA_DEMONSTRASI + START_POINT selesai dibuat.");
    }

    // ------------------------------------------------------------------

    static GameObject EnsureGroup(GameObject parent, string name)
    {
        var existing = parent.transform.Find(name);
        if (existing != null) return existing.gameObject;

        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        return go;
    }

    static GameObject CreateCube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static TextMesh CreateLabel(string name, Transform parent, Vector3 pos, Quaternion rot,
        string text, float charSize, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;

        var tm = go.AddComponent<TextMesh>();
        var mr = go.GetComponent<MeshRenderer>();
        if (mr == null) mr = go.AddComponent<MeshRenderer>();

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font != null)
        {
            tm.font = font;
            mr.sharedMaterial = font.material;
        }

        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        tm.richText = false;
        return tm;
    }

    // ------------------------------------------------------------------

    static void BuildTextureDisplay(GameObject texGroup)
    {
        if (texGroup.transform.Find("BOARD_ConcreteBase") != null) return; // sudah ada

        var backdrop = EnsureLitColor(MatBackdrop, new Color(0.06f, 0.07f, 0.08f));
        var metal = EnsureLitColor(MatMetal, new Color(0.16f, 0.17f, 0.19f));

        // Panel dinding di sisi barat panggung, menghadap ke titik awal (+X).
        CreateCube("PANEL_TextureBackdrop", texGroup.transform,
            new Vector3(0f, 2.2f, 0f), new Vector3(0.06f, 1.3f, 3.6f), backdrop);

        var matBase = EnsureUnlitTexture(MatBase, DiffTex);
        var matNormal = EnsureUnlitTexture(MatNormal, NorTex);
        var matKenney = EnsureUnlitTexture(MatKenney, KenneyTex);

        CreateBoard("BOARD_ConcreteBase", texGroup.transform, -1.05f, matBase);
        CreateBoard("BOARD_ConcreteNormal", texGroup.transform, 0f, matNormal);
        CreateBoard("BOARD_KenneyColormap", texGroup.transform, 1.05f, matKenney);

        // Label menghadap +X (ke arah pemain). TextMesh default menghadap -Z,
        // jadi diputar -90 derajat pada Y.
        var faceEast = Quaternion.Euler(0f, -90f, 0f);
        CreateLabel("LBL_ConcreteBase", texGroup.transform,
            new Vector3(0.075f, 2.78f, -1.05f), faceEast, "BASE COLOR 4K", 0.085f, Color.white);
        CreateLabel("LBL_ConcreteNormal", texGroup.transform,
            new Vector3(0.075f, 2.78f, 0f), faceEast, "NORMAL MAP", 0.085f, Color.white);
        CreateLabel("LBL_KenneyColormap", texGroup.transform,
            new Vector3(0.075f, 2.78f, 1.05f), faceEast, "KENNEY COLORMAP", 0.085f, Color.white);
        CreateLabel("LBL_TextureTitle", texGroup.transform,
            new Vector3(0.075f, 3.22f, 0f), faceEast, "CONTOH TEXTURE", 0.12f,
            new Color(1f, 0.85f, 0.2f));

        // Kaki panel
        CreateCube("POST_TextureBackdrop_L", texGroup.transform,
            new Vector3(0f, 1.1f, -1.7f), new Vector3(0.08f, 2.2f, 0.08f), metal);
        CreateCube("POST_TextureBackdrop_R", texGroup.transform,
            new Vector3(0f, 1.1f, 1.7f), new Vector3(0.08f, 2.2f, 0.08f), metal);
    }

    static void CreateBoard(string name, Transform parent, float z, Material mat)
    {
        var board = CreateCube(name, parent,
            new Vector3(0.04f, 2.2f, z), new Vector3(0.04f, 0.85f, 0.95f), mat);
        // Collider tidak perlu untuk papan display.
        var col = board.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
    }

    static void BuildAreaSign(GameObject area)
    {
        if (area.transform.Find("SIGN_AreaDemonstrasi") != null) return;

        var metal = EnsureLitColor(MatMetal, new Color(0.16f, 0.17f, 0.19f));
        var sign = new GameObject("SIGN_AreaDemonstrasi");
        sign.transform.SetParent(area.transform, false);

        // Gapura di sisi timur panggung (menghadap titik awal).
        CreateCube("POST_Sign_L", sign.transform,
            new Vector3(3.05f, 1.7f, -1.25f), new Vector3(0.08f, 3.4f, 0.08f), metal);
        CreateCube("POST_Sign_R", sign.transform,
            new Vector3(3.05f, 1.7f, 1.25f), new Vector3(0.08f, 3.4f, 0.08f), metal);
        CreateCube("BOARD_SignTitle", sign.transform,
            new Vector3(3.05f, 3.45f, 0f), new Vector3(0.06f, 0.55f, 2.8f), metal);

        CreateLabel("LBL_AreaDemonstrasi", sign.transform,
            new Vector3(3.1f, 3.45f, 0f), Quaternion.Euler(0f, -90f, 0f),
            "AREA DEMONSTRASI", 0.17f, new Color(1f, 0.85f, 0.2f));
        CreateLabel("LBL_AreaSubtitle", sign.transform,
            new Vector3(3.1f, 3.05f, 0f), Quaternion.Euler(0f, -90f, 0f),
            "MODEL 3D  +  TEXTURE", 0.09f, Color.white);
    }

    static GameObject BuildStartPoint(GameObject produksi, GameObject area)
    {
        var start = GameObject.Find("START_POINT");
        if (start == null)
        {
            // Posisi spawn XR Origin.
            var xr = GameObject.Find("XR Origin (XR Rig)");
            Vector3 world = xr != null ? xr.transform.position : new Vector3(35.59f, 1f, 14.499f);
            world.y = 1f;

            start = new GameObject("START_POINT");
            start.transform.SetParent(produksi.transform, false);
            start.transform.position = world;
            start.transform.rotation = Quaternion.identity;
            start.transform.localScale = Vector3.one;
            Undo.RegisterCreatedObjectUndo(start, "Create START_POINT");
        }

        var pad = start.transform.Find("PAD_StartPoint");
        if (pad == null)
        {
            var matStart = EnsureUnlitColor(MatStart, new Color(0.1f, 1f, 0.45f));
            var go = CreateCube("PAD_StartPoint", start.transform,
                new Vector3(0f, 0.005f, 0f), new Vector3(1.4f, 0.01f, 1.4f), matStart);
            AddTeleportArea(go);
        }

        var sign = start.transform.Find("SIGN_StartPoint");
        if (sign == null)
        {
            var metal = EnsureLitColor(MatMetal, new Color(0.16f, 0.17f, 0.19f));
            var post = new GameObject("SIGN_StartPoint");
            post.transform.SetParent(start.transform, false);

            CreateCube("POST_StartSign", post.transform,
                new Vector3(-1.15f, 0.65f, 0.9f), new Vector3(0.07f, 1.3f, 0.07f), metal);
            CreateCube("BOARD_StartSign", post.transform,
                new Vector3(-1.15f, 1.3f, 0.9f), new Vector3(0.05f, 0.4f, 1.1f), metal);
            CreateLabel("LBL_StartPoint", post.transform,
                new Vector3(-1.1f, 1.3f, 0.9f), Quaternion.Euler(0f, -90f, 0f),
                "TITIK AWAL", 0.1f, new Color(0.2f, 1f, 0.2f));
        }

        return start;
    }

    static void BuildTeleportAnchors(GameObject area, GameObject start)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AnchorPrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("[M09] Prefab Teleport Anchor tidak ditemukan: " + AnchorPrefabPath);
            return;
        }

        // Anchor tujuan demo (di sisi timur panggung, menghadap model).
        if (area.transform.Find("TELEPORT_DemoAnchor") == null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, area.transform);
            go.name = "TELEPORT_DemoAnchor";
            go.transform.localPosition = new Vector3(2.2f, 0.02f, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var showcase = GameObject.Find("SHOWCASE_IndustrialMedia");
            if (showcase != null)
            {
                Vector3 target = showcase.transform.position;
                target.y = go.transform.position.y;
                Vector3 dir = target - go.transform.position;
                if (dir.sqrMagnitude > 0.001f)
                    go.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }

        // Anchor untuk kembali ke titik awal.
        if (start != null && start.transform.Find("TELEPORT_StartAnchor") == null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, start.transform);
            go.name = "TELEPORT_StartAnchor";
            go.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            go.transform.localRotation = Quaternion.LookRotation(
                (area.transform.position - start.transform.position).normalized, Vector3.up);
            go.transform.localScale = Vector3.one;
        }
    }

    static void AddTeleportArea(GameObject go)
    {
        if (go == null) return;
        if (go.GetComponent<Collider>() == null)
        {
            Debug.LogWarning("[M09] " + go.name + " tidak punya Collider untuk TeleportationArea.");
            return;
        }
        if (go.GetComponent<TeleportationArea>() == null)
            go.AddComponent<TeleportationArea>();
        EditorUtility.SetDirty(go);
    }

    // ------------------------------------------------------------------

    static Material EnsureUnlitTexture(string path, string texPath)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        mat.SetTexture("_BaseMap", tex);
        mat.SetTexture("_MainTex", tex);
        mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material EnsureUnlitColor(string path, Color color)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material EnsureLitColor(string path, Color color)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
