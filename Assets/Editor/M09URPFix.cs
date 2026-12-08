using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Projek ini memakai URP, tetapi ProjectSettings/GraphicsSettings.asset
/// sempat ter-reset sehingga "Default Render Pipeline" kosong. Akibatnya
/// semua material URP Lit dirender magenta (ungu) oleh pipeline Built-in.
///
/// Script ini mengembalikan PC_RPAsset sebagai pipeline default, baik
/// otomatis saat pipeline masih kosong maupun lewat menu Tools.
/// </summary>
[InitializeOnLoad]
public static class M09URPFix
{
    const string PcAssetPath = "Assets/Settings/PC_RPAsset.asset";

    static M09URPFix()
    {
        EditorApplication.delayCall += ApplyIfNeeded;
    }

    static void ApplyIfNeeded()
    {
        if (GraphicsSettings.defaultRenderPipeline == null)
            Apply();
    }

    [MenuItem("Tools/M09/Fix URP Render Pipeline")]
    static void ApplyFromMenu()
    {
        Apply();
    }

    static void Apply()
    {
        var pc = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PcAssetPath);
        if (pc == null)
        {
            Debug.LogError("[M09] PC_RPAsset tidak ditemukan di " + PcAssetPath);
            return;
        }

        GraphicsSettings.defaultRenderPipeline = pc;

        // Samakan pipeline di semua quality level agar tidak ada level yang
        // kembali ke Built-in.
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pc;
        }
        QualitySettings.SetQualityLevel(current, false);

        AssetDatabase.SaveAssets();
        // Simpan ProjectSettings agar pilihan pipeline tidak hilang saat editor ditutup.
        EditorApplication.delayCall += () =>
        {
            try { EditorApplication.ExecuteMenuItem("File/Save Project"); }
            catch { /* menu bisa berbeda antar versi; setting tetap tersimpan saat Unity keluar */ }
        };
        Debug.Log("[M09] Render pipeline URP dipasang: " + pc.name);
    }
}
