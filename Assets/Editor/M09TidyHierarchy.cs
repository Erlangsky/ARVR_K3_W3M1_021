using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Merapikan hierarki scene SCN_IndustrialMedia:
///   ENVIRONMENT
///   └── Produksi
///       └── SHOWCASE_IndustrialMedia
///           ├── GROUP_Structure      (PAD beton)
///           ├── GROUP_Models         (3 model Kenney + 3 cog)
///           ├── GROUP_Interactables  (PROP_Grab_Cog)
///           ├── GROUP_Audio          (AUDIO_3D_Mechanical)
///           ├── GROUP_Lighting       (LGT_Showcase)
///           └── GROUP_Video          (SCREEN_3DLocalVideo)
///
/// Jalankan lewat menu: Tools > M09 > Tidy Scene Hierarchy
/// </summary>
[InitializeOnLoad]
public static class M09TidyHierarchy
{
    const string ScenePath = "Assets/00_Scenes/SCN_IndustrialMedia.unity";
    const string MarkerPath = "Temp/M09TidyHierarchy.request";

    static M09TidyHierarchy()
    {
        EditorApplication.delayCall += AutoRunIfRequested;
    }

    static void AutoRunIfRequested()
    {
        if (!File.Exists(MarkerPath)) return;

        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            Debug.LogWarning("[M09] Auto-tidy dilewati: scene aktif bukan SCN_IndustrialMedia. " +
                             "Buka scene tersebut lalu klik Tools > M09 > Tidy Scene Hierarchy.");
            File.Delete(MarkerPath);
            return;
        }

        try
        {
            Tidy();
            Debug.Log("[M09] Auto-tidy dijalankan dari marker.");
        }
        finally
        {
            if (File.Exists(MarkerPath)) File.Delete(MarkerPath);
            AssetDatabase.Refresh();
        }
    }

    [MenuItem("Tools/M09/Tidy Scene Hierarchy")]
    public static void Tidy()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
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
        var environment = Find("ENVIRONMENT");
        var produksi = Find("Produksi");

        if (showcase == null || environment == null || produksi == null)
        {
            Debug.LogError("[M09] SHOWCASE_IndustrialMedia / ENVIRONMENT / Produksi tidak ditemukan.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(showcase, "Tidy M09 Showcase");
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Tidy M09 Hierarchy");

        GameObject Group(string name)
        {
            var existing = showcase.transform.Find(name);
            if (existing != null) return existing.gameObject;

            var go = new GameObject(name);
            go.transform.SetParent(showcase.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            return go;
        }

        var structure = Group("GROUP_Structure");
        var models = Group("GROUP_Models");
        var interactables = Group("GROUP_Interactables");
        var audio = Group("GROUP_Audio");
        var lighting = Group("GROUP_Lighting");
        var video = Group("GROUP_Video");

        void Move(string name, Transform parent)
        {
            var go = Find(name);
            if (go == null)
            {
                Debug.LogWarning("[M09] Objek tidak ditemukan: " + name);
                return;
            }
            if (go.transform.parent == parent) return;

            Undo.RegisterFullObjectHierarchyUndo(go, "Move " + name);
            go.transform.SetParent(parent, true);
            Debug.Log("[M09] " + name + " -> " + parent.name);
        }

        Move("PAD_ConcreteFloor_4K", structure.transform);

        Move("MDL_Kenney_Conveyor", models.transform);
        Move("MDL_Kenney_Machine", models.transform);
        Move("MDL_Kenney_RobotArm", models.transform);
        Move("PREF_Cog_Spin_01", models.transform);
        Move("PREF_Cog_Spin_02", models.transform);
        Move("PREF_Cog_Spin_03", models.transform);

        Move("PROP_Grab_Cog", interactables.transform);
        Move("AUDIO_3D_Mechanical", audio.transform);
        Move("LGT_Showcase", lighting.transform);
        Move("SCREEN_3DLocalVideo", video.transform);

        // Jadikan showcase bagian dari ruang Produksi supaya tidak lagi jadi root.
        if (showcase.transform.parent != produksi.transform)
        {
            showcase.transform.SetParent(produksi.transform, true);
            Debug.Log("[M09] SHOWCASE_IndustrialMedia -> ENVIRONMENT/Produksi");
        }

        // Urutkan group secara konsisten.
        structure.transform.SetSiblingIndex(0);
        models.transform.SetSiblingIndex(1);
        interactables.transform.SetSiblingIndex(2);
        audio.transform.SetSiblingIndex(3);
        lighting.transform.SetSiblingIndex(4);
        video.transform.SetSiblingIndex(5);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[M09] Selesai. Hierarchy dirapikan dan scene disimpan.");
    }
}
