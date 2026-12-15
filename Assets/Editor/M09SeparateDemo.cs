using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>
/// Memisahkan area demonstrasi dari gedung pabrik menjadi pulau tersendiri:
///
///   Pulau DEMO  (world x 44..56, z 11.5..20.5)   Pulau START (x 60..64, z 14..18)
///   +-- AREA_DEMONSTRASI                        +-- START_POINT
///       +-- SHOWCASE_IndustrialMedia                +-- PAD_StartPlatform
///       |   +-- GROUP_Structure (lantai)            +-- PAD_StartPoint
///       |   +-- GROUP_Models (panggung model)       +-- SIGN_StartPoint
///       |   +-- GROUP_TextureDisplay (galeri)       +-- TELEPORT_StartAnchor
///       |   +-- GROUP_Interactables
///       |   +-- GROUP_Audio
///       |   +-- GROUP_Lighting
///       |   +-- GROUP_Video
///       +-- SIGN_AreaDemonstrasi
///       +-- TELEPORT_DemoAnchor
///
/// Model dan texture juga dipisah: galeri texture digeser 4.6 m ke sisi barat
/// panggung model, papan diberi jarak 1.5 m, dan ukuran teks diperkecil.
///
/// Menu: Tools > M09 > Separate Demo Area
/// </summary>
[InitializeOnLoad]
public static class M09SeparateDemo
{
    const string ScenePath = "Assets/00_Scenes/SCN_IndustrialMedia.unity";
    const string MarkerPath = "Temp/M09SeparateDemo.request";
    const string ConcreteMatPath = "Assets/02_Materials/MAT_Concrete_Floor_4K.mat";

    // Posisi pulau.
    static readonly Vector3 DemoCenter = new Vector3(50f, 1f, 16f);
    static readonly Vector3 StartCenter = new Vector3(62f, 1f, 16f);

    static M09SeparateDemo()
    {
        EditorApplication.delayCall += AutoRun;
    }

    static void AutoRun()
    {
        if (!File.Exists(MarkerPath)) return;

        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            Debug.LogWarning("[M09] Separate Demo dilewati: scene aktif bukan SCN_IndustrialMedia.");
            File.Delete(MarkerPath);
            return;
        }

        try
        {
            Apply();
            Debug.Log("[M09] Auto-separate area demonstrasi selesai (marker).");
        }
        finally
        {
            if (File.Exists(MarkerPath)) File.Delete(MarkerPath);
            AssetDatabase.Refresh();
        }
    }

    [MenuItem("Tools/M09/Separate Demo Area")]
    public static void Apply()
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

        var area = Find("AREA_DEMONSTRASI");
        var start = Find("START_POINT");
        var showcase = Find("SHOWCASE_IndustrialMedia");
        if (area == null || start == null || showcase == null)
        {
            Debug.LogError("[M09] AREA_DEMONSTRASI / START_POINT / SHOWCASE_IndustrialMedia tidak ditemukan.");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Separate M09 Demo Area");
        Undo.RegisterFullObjectHierarchyUndo(area, "Separate Demo Area");
        Undo.RegisterFullObjectHierarchyUndo(start, "Separate Start Point");

        // ---------------------------------------------------------------
        // 1. Pindahkan pulau demo ke lahan kosong di timur pabrik.
        // ---------------------------------------------------------------
        area.transform.position = DemoCenter;

        // ---------------------------------------------------------------
        // 2. Titik awal jadi dek terpisah di sisi timur pulau demo.
        // ---------------------------------------------------------------
        start.transform.position = StartCenter;

        var xr = GameObject.Find("XR Origin (XR Rig)");
        if (xr != null)
        {
            xr.transform.position = StartCenter;
            xr.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            Undo.RegisterFullObjectHierarchyUndo(xr, "Move XR Origin");
            EditorUtility.SetDirty(xr);
        }

        // ---------------------------------------------------------------
        // 3. Perluas lantai beton pulau demo (12 x 9 m).
        // ---------------------------------------------------------------
        var pad = Find("PAD_ConcreteFloor_4K");
        if (pad != null)
        {
            pad.transform.localScale = new Vector3(12f, 0.005f, 9f);
            pad.transform.localPosition = new Vector3(0f, 0.0025f, 0f);
            EnsureTeleportArea(pad);
            EditorUtility.SetDirty(pad);
        }

        // ---------------------------------------------------------------
        // 4. Dek titik awal terpisah (4 x 4 m) + area teleport.
        // ---------------------------------------------------------------
        var startPlatform = start.transform.Find("PAD_StartPlatform");
        if (startPlatform == null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "PAD_StartPlatform";
            go.transform.SetParent(start.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.0025f, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(4f, 0.005f, 4f);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(ConcreteMatPath);
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;

            Undo.RegisterCreatedObjectUndo(go, "Create PAD_StartPlatform");
            EnsureTeleportArea(go);
        }

        // ---------------------------------------------------------------
        // 5. Pisahkan galeri texture dari panggung model.
        // ---------------------------------------------------------------
        var tex = Find("GROUP_TextureDisplay");
        if (tex != null)
        {
            tex.transform.localPosition = new Vector3(-4.6f, 0f, 0f);
            EditorUtility.SetDirty(tex);
        }

        // Papan texture diberi jarak 1.5 m supaya tidak berdesakan.
        SetLocalZ(Find("BOARD_ConcreteBase"), -1.5f);
        SetLocalZ(Find("BOARD_ConcreteNormal"), 0f);
        SetLocalZ(Find("BOARD_KenneyColormap"), 1.5f);
        SetLocalZ(Find("LBL_ConcreteBase"), -1.5f);
        SetLocalZ(Find("LBL_ConcreteNormal"), 0f);
        SetLocalZ(Find("LBL_KenneyColormap"), 1.5f);

        var panel = Find("PANEL_TextureBackdrop");
        if (panel != null)
        {
            var s = panel.transform.localScale;
            s.z = 4.2f;
            panel.transform.localScale = s;
            EditorUtility.SetDirty(panel);
        }

        SetLocalZ(Find("POST_TextureBackdrop_L"), -2f);
        SetLocalZ(Find("POST_TextureBackdrop_R"), 2f);

        // ---------------------------------------------------------------
        // 6. Perkecil ukuran teks supaya tidak saling menimpa.
        //    TextMesh: tinggi dunia ~= characterSize * fontSize / 16.
        // ---------------------------------------------------------------
        ResizeLabel(Find("LBL_TextureTitle"), 0.16f);
        ResizeLabel(Find("LBL_ConcreteBase"), 0.10f);
        ResizeLabel(Find("LBL_ConcreteNormal"), 0.10f);
        ResizeLabel(Find("LBL_KenneyColormap"), 0.10f);
        ResizeLabel(Find("LBL_StartPoint"), 0.14f);
        ResizeLabel(Find("LBL_AreaDemonstrasi"), 0.24f);
        ResizeLabel(Find("LBL_AreaSubtitle"), 0.11f);

        // Gapura demo dilebarkan sedikit mengikuti lebar panel.
        SetLocalZ(Find("POST_Sign_L"), -2f);
        SetLocalZ(Find("POST_Sign_R"), 2f);
        var signBoard = Find("BOARD_SignTitle");
        if (signBoard != null)
        {
            var s = signBoard.transform.localScale;
            s.z = 4.2f;
            signBoard.transform.localScale = s;
            EditorUtility.SetDirty(signBoard);
        }

        // ---------------------------------------------------------------
        // 7. Kelompokkan pulau demo + titik awal di bawah root terpisah,
        //    bukan di dalam ENVIRONMENT/Produksi milik pabrik.
        // ---------------------------------------------------------------
        var demoRoot = Find("DEMO_LATIHAN_M09");
        if (demoRoot == null)
        {
            demoRoot = new GameObject("DEMO_LATIHAN_M09");
            demoRoot.transform.position = Vector3.zero;
            demoRoot.transform.rotation = Quaternion.identity;
            demoRoot.transform.localScale = Vector3.one;
            Undo.RegisterCreatedObjectUndo(demoRoot, "Create DEMO_LATIHAN_M09");
        }

        if (area.transform.parent != demoRoot.transform)
            area.transform.SetParent(demoRoot.transform, true);
        if (start.transform.parent != demoRoot.transform)
            start.transform.SetParent(demoRoot.transform, true);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[M09] Area demo dipisah dari pabrik. Demo di " + DemoCenter +
                  ", START_POINT di " + StartCenter + ".");
    }

    // ------------------------------------------------------------------

    static void EnsureTeleportArea(GameObject go)
    {
        if (go == null) return;
        if (go.GetComponent<Collider>() == null)
        {
            Debug.LogWarning("[M09] " + go.name + " tidak memiliki Collider; TeleportationArea dilewati.");
            return;
        }
        if (go.GetComponent<TeleportationArea>() == null)
            go.AddComponent<TeleportationArea>();
        EditorUtility.SetDirty(go);
    }

    static void SetLocalZ(GameObject go, float z)
    {
        if (go == null) return;
        var p = go.transform.localPosition;
        p.z = z;
        go.transform.localPosition = p;
        EditorUtility.SetDirty(go);
    }

    static void ResizeLabel(GameObject go, float characterSize)
    {
        if (go == null) return;
        var tm = go.GetComponent<TextMesh>();
        if (tm == null) return;
        tm.fontSize = 16;
        tm.characterSize = characterSize;
        EditorUtility.SetDirty(tm);
    }
}
