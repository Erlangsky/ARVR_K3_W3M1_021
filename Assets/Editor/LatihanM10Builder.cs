using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builder Latihan M10 (Optimasi Visual & Performa 3D - Light Baking & LOD Group).
///
/// Semua objek latihan diletakkan di hierarchy ENVIRONMENT > Safety:
///   LOD_Saw/               -> 12 duplikat prefab PREF_Saw_LOD (LOD Group 0/1/2 + Culled)
///   PROP_Dinamis_Longboard -> 1 objek dinamis non-static (Mixed Light + Light Probe)
///   LPG_Safety             -> Light Probe Group
///   LGT_Safety_Mixed       -> Spot Light mode Mixed
///
/// Cara pakai (command line):
///   Unity.exe -projectPath <project> -executeMethod LatihanM10Builder.Run -m10step build
///   Unity.exe -projectPath <project> -executeMethod LatihanM10Builder.Run -m10step bake
///   Unity.exe -projectPath <project> -executeMethod LatihanM10Builder.Run -m10step capture
/// </summary>
public static class LatihanM10Builder
{
    const string ScenePath = "Assets/00_Scenes/SCN_Optimasi_LightingLOD.unity";
    const string GarageRoot = "Assets/04_Model/Simple Garage";
    const string SawModelPath = GarageRoot + "/Models/Saw.fbx";
    const string LongboardModelPath = GarageRoot + "/Models/Longboard.fbx";

    const string PrefabDir = "Assets/03_Prefabs";
    const string MeshDir = "Assets/03_Prefabs/LOD_M10";
    const string PrefabPath = PrefabDir + "/PREF_Saw_LOD.prefab";
    const string LightingSettingsPath = "Assets/00_Scenes/SCN_Optimasi_LightingLOD/LS_M10_Latihan.lighting";
    const string DocDir = "Assets/09_Docs/M10";

    const string EnvName = "ENVIRONMENT";
    const string SafetyName = "Safety";
    const string PropGroupName = "LOD_Saw";
    const string DynamicName = "PROP_Dinamis_Longboard";
    const string ProbeName = "LPG_Safety";
    const string LightName = "LGT_Safety_Mixed";
    const string CaptureName = "CEK_Performa_M10";
    const string CameraName = "CAM_Uji_Performa";

    const float PropHeight = 1.4f;       // tinggi prefab LOD setelah dinormalisasi (meter)
    const float Lod1Ratio = 0.50f;       // ~50% poligon
    const float Lod2Ratio = 0.18f;       // ~18% poligon
    const int InstanceCount = 12;        // minimal 10 duplikat

    // Posisi duplikat (lokal terhadap ENVIRONMENT/Safety, meter) - variasi jarak 2-13 m.
    static readonly Vector3[] Placements =
    {
        new Vector3(7.0f, 0.5f, 2.5f),
        new Vector3(5.5f, 0.5f, 3.0f),
        new Vector3(7.5f, 0.5f, 0.5f),
        new Vector3(4.5f, 0.5f, 1.5f),
        new Vector3(6.0f, 0.5f, -1.5f),
        new Vector3(2.5f, 0.5f, 3.0f),
        new Vector3(4.0f, 0.5f, -3.5f),
        new Vector3(0.5f, 0.5f, 1.0f),
        new Vector3(1.5f, 0.5f, -3.0f),
        new Vector3(-2.0f, 0.5f, 3.0f),
        new Vector3(0.0f, 0.5f, -4.5f),
        new Vector3(-3.5f, 0.5f, 0.5f)
    };

    // Pose kamera uji - berada di dalam area Safety menghadap sudut terpadat.
    // Dipakai sama persis untuk skenario L1 (sebelum) dan L2 (sesudah).
    // Catatan: Safety berotasi 180 derajat terhadap ENVIRONMENT, sehingga posisi
    // dunia saw (world) = (2.72 - lokalX, 14.15 - lokalZ).
    const float CamX = 5.5f;
    const float CamY = 1.8f;
    const float CamZ = 17.5f;
    const float CamYaw = 237.5f;
    const float CamPitch = -8f;
    const float CamFov = 60f;

    // Ambang LOD dikalibrasi untuk kamera uji (fov 60, size LOD Group 1,4 m):
    // dari 12 duplikat didapat 3 x LOD0, 3 x LOD1, 3 x LOD2 dan 3 x Culled.
    const float Lod0Threshold = 0.27f;   // >= 27% tinggi layar  -> LOD 0 (dekat)
    const float Lod1Threshold = 0.17f;   // 17-27%               -> LOD 1
    const float Lod2Threshold = 0.12f;   // 12-17%               -> LOD 2
                                         // < 12%                -> Culled

    static int lod0Tris, lod1Tris, lod2Tris;

    public static void Run()
    {
        string step = GetArg("-m10step") ?? "build";
        try
        {
            Debug.Log("[M10] Step: " + step + " | Unity " + Application.unityVersion);
            switch (step)
            {
                case "build": Build(); break;
                case "bake": Bake(GetArg("-m10baker") ?? "gpu"); break;
                case "capture": Capture(); return;
                case "finalize": FinalizeScene(); break;
                default: throw new Exception("Step tidak dikenal: " + step);
            }
            Debug.Log("[M10] Step selesai: " + step);
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogError("[M10] Step gagal (" + step + "): " + ex);
            EditorApplication.Exit(1);
        }
    }

    // =====================================================================
    // STEP 1: BUILD
    // =====================================================================
    static void Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureSawImporter();
        BuildLodPrefab();

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform safety = FindChild(FindInScene(EnvName), SafetyName);
        if (safety == null) throw new Exception("ENVIRONMENT > Safety tidak ditemukan");

        PlaceLodInstances(safety);
        BuildDynamicProp(safety);
        BuildProbeGroup(safety);
        ConfigureLights(safety);
        EnsureLightingSettings();
        EnsureCaptureCamera(safety);
        EnsureCaptureObject();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        WriteBuildInfo();
        WriteCaptureConfig();
        Debug.Log("[M10] Build selesai. LOD tris: " + lod0Tris + "/" + lod1Tris + "/" + lod2Tris);
    }

    static void ConfigureSawImporter()
    {
        var mi = AssetImporter.GetAtPath(SawModelPath) as ModelImporter;
        if (mi == null) throw new Exception("ModelImporter tidak ditemukan: " + SawModelPath);
        bool changed = false;
        if (!mi.generateSecondaryUV) { mi.generateSecondaryUV = true; changed = true; } // Generate Lightmap UVs
        if (!mi.isReadable) { mi.isReadable = true; changed = true; }                     // untuk simplifikasi LOD
        if (changed) mi.SaveAndReimport();
        Debug.Log("[M10] Import Saw: Generate Lightmap UVs = " + mi.generateSecondaryUV + ", Read/Write = " + mi.isReadable);
    }

    // ---------------------------------------------------------------------
    // Prefab LOD: LOD0 (100%), LOD1 (~50%), LOD2 (~18%), lalu Culled < 10%
    // ---------------------------------------------------------------------
    static void BuildLodPrefab()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(SawModelPath);
        if (model == null) throw new Exception("Saw.fbx tidak ditemukan");

        if (File.Exists(PrefabPath)) AssetDatabase.DeleteAsset(PrefabPath);
        if (AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.DeleteAsset(MeshDir);
        EnsureFolder(MeshDir);

        var root = new GameObject("PREF_Saw_LOD");
        try
        {
            var lod0 = InstantiateModel(model, root.transform, "Saw_LOD0");
            var lod1 = InstantiateModel(model, root.transform, "Saw_LOD1");
            var lod2 = InstantiateModel(model, root.transform, "Saw_LOD2");

            lod0Tris = CountTris(lod0);
            SimplifyClone(lod0, lod1, Lod1Ratio, 1);
            lod1Tris = CountTris(lod1);
            SimplifyClone(lod0, lod2, Lod2Ratio, 2);
            lod2Tris = CountTris(lod2);

            NormalizeLods(new[] { lod0.transform, lod1.transform, lod2.transform });

            var renderers0 = CollectRenderers(lod0);
            var renderers1 = CollectRenderers(lod1);
            var renderers2 = CollectRenderers(lod2);

            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(Lod0Threshold, renderers0),
                new LOD(Lod1Threshold, renderers1),
                new LOD(Lod2Threshold, renderers2)
            });
            group.size = PropHeight;
            group.localReferencePoint = new Vector3(0f, PropHeight * 0.5f, 0f);
            group.fadeMode = LODFadeMode.None;

            // Hanya LOD0 yang ikut baking GI (best practice: LOD lain mengikuti probe/ambient).
            foreach (var t in lod0.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ContributeGI);
            foreach (var t in lod1.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            foreach (var t in lod2.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            GameObjectUtility.SetStaticEditorFlags(root, StaticEditorFlags.ContributeGI);

            // Satu collider sederhana di root (LOD1/2 tidak membawa collider).
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, PropHeight * 0.5f, 0f);
            var b = BoundsOf(renderers0);
            box.size = new Vector3(b.size.x, b.size.y, b.size.z);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[M10] Prefab LOD dibuat: " + PrefabPath);
    }

    static GameObject InstantiateModel(GameObject model, Transform parent, string name)
    {
        var go = (GameObject)UnityEngine.Object.Instantiate(model, parent);
        go.name = name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var a in go.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(a);
        return go;
    }

    static Renderer[] CollectRenderers(GameObject go)
    {
        return go.GetComponentsInChildren<MeshRenderer>(true).Cast<Renderer>().ToArray();
    }

    static int CountTris(GameObject go)
    {
        int total = 0;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = mf.sharedMesh;
            if (m == null) continue;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var desc = m.GetSubMesh(s);
                total += desc.indexCount / 3;
            }
        }
        return total;
    }

    static void SimplifyClone(GameObject source, GameObject target, float ratio, int lodLevel)
    {
        var fSrc = source.GetComponentsInChildren<MeshFilter>(true);
        var fDst = target.GetComponentsInChildren<MeshFilter>(true);
        if (fSrc.Length != fDst.Length)
        {
            Debug.LogWarning("[M10] Jumlah MeshFilter beda: " + fSrc.Length + " vs " + fDst.Length);
        }
        var cache = new Dictionary<int, Mesh>();

        int n = Mathf.Min(fSrc.Length, fDst.Length);
        for (int i = 0; i < n; i++)
        {
            var src = fSrc[i].sharedMesh;
            if (src == null) continue;

            Mesh simplified;
            if (cache.TryGetValue(src.GetInstanceID(), out simplified))
            {
                fDst[i].sharedMesh = simplified;
                continue;
            }

            int srcTris = CountMeshTris(src);
            simplified = SimplifyToRatio(src, ratio, lodLevel, i, out int dstTris);
            cache[src.GetInstanceID()] = simplified;
            fDst[i].sharedMesh = simplified;

            var rSrc = fSrc[i].GetComponent<Renderer>();
            var rDst = fDst[i].GetComponent<Renderer>();
            if (rSrc != null && rDst != null) rDst.sharedMaterials = rSrc.sharedMaterials;

            Debug.Log("[M10] " + src.name + " LOD" + lodLevel + ": " + srcTris + " -> " + dstTris + " tris");
        }
    }

    static int CountMeshTris(Mesh m)
    {
        int total = 0;
        for (int s = 0; s < m.subMeshCount; s++) total += (int)(m.GetSubMesh(s).indexCount / 3);
        return total;
    }

    static Mesh SimplifyToRatio(Mesh src, float ratio, int lodLevel, int part, out int dstTris)
    {
        int srcTris = CountMeshTris(src);
        int target = Mathf.Max(4, Mathf.RoundToInt(srcTris * ratio));

        Mesh best = null;
        int bestTris = 0;

        // Resolusi grid dinaikkan sampai jumlah triangle melewati target,
        // lalu dipakai kandidat terakhir yang masih di bawah target.
        for (int res = 2; res <= 320; res++)
        {
            Mesh candidate = ClusterMesh(src, res);
            int tris = CountMeshTris(candidate);
            if (tris > target)
            {
                UnityEngine.Object.DestroyImmediate(candidate);
                break;
            }
            if (best != null) UnityEngine.Object.DestroyImmediate(best);
            best = candidate;
            bestTris = tris;
        }

        if (best == null)
        {
            // Objek sangat kecil: pakai hasil paling kasar yang tersedia.
            best = ClusterMesh(src, 2);
            bestTris = CountMeshTris(best);
        }
        dstTris = bestTris;

        if (best == null) throw new Exception("Gagal menyederhanakan mesh " + src.name);
        Debug.Log("[M10] Simplifikasi " + src.name + " LOD" + lodLevel + ": target " + target + " tris, hasil " + bestTris + " tris");

        string meshPath = MeshDir + "/MESH_" + Sanitize(src.name) + "_LOD" + lodLevel + "_" + part.ToString("00") + ".asset";
        best.name = Path.GetFileNameWithoutExtension(meshPath);
        if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(best, meshPath);
        return best;
    }

    /// <summary>Vertex clustering sederhana: menggabungkan vertex per sel grid lalu rebuild triangle.</summary>
    static Mesh ClusterMesh(Mesh src, int res)
    {
        var sv = src.vertices;
        var sn = src.normals;
        var suv = src.uv;
        Bounds b = src.bounds;
        Vector3 size = b.size;
        float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        if (maxDim < 1e-6f) maxDim = 1f;
        float cell = maxDim / res;

        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var counts = new List<int>();
        var subTris = new List<List<int>>();

        for (int sub = 0; sub < src.subMeshCount; sub++)
        {
            var map = new Dictionary<Vector3Int, int>();
            var tris = src.GetTriangles(sub);
            var outTris = new List<int>(tris.Length);

            int[] idx = new int[3];
            for (int t = 0; t < tris.Length; t += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    int vi = tris[t + k];
                    Vector3 p = sv[vi];
                    var key = new Vector3Int(
                        Mathf.FloorToInt((p.x - b.min.x) / cell),
                        Mathf.FloorToInt((p.y - b.min.y) / cell),
                        Mathf.FloorToInt((p.z - b.min.z) / cell));

                    int index;
                    if (!map.TryGetValue(key, out index))
                    {
                        index = verts.Count;
                        map[key] = index;
                        verts.Add(Vector3.zero);
                        normals.Add(Vector3.zero);
                        uvs.Add(Vector2.zero);
                        counts.Add(0);
                    }
                    verts[index] += p;
                    if (sn.Length > 0) normals[index] += sn[vi];
                    if (suv.Length > 0) uvs[index] += suv[vi];
                    counts[index]++;
                    idx[k] = index;
                }

                if (idx[0] == idx[1] || idx[1] == idx[2] || idx[0] == idx[2]) continue;
                outTris.Add(idx[0]);
                outTris.Add(idx[1]);
                outTris.Add(idx[2]);
            }
            subTris.Add(outTris);
        }

        for (int i = 0; i < verts.Count; i++)
        {
            int c = Mathf.Max(1, counts[i]);
            verts[i] = verts[i] / c;
            normals[i] = normals[i].sqrMagnitude > 0.000001f ? normals[i].normalized : Vector3.up;
            uvs[i] = uvs[i] / c;
        }

        var mesh = new Mesh { name = src.name + "_cluster" };
        if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = subTris.Count;
        for (int s = 0; s < subTris.Count; s++) mesh.SetTriangles(subTris[s], s, false);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Normalisasi tinggi prefab + taruh di lantai (y=0) dan center di X/Z.</summary>
    static void NormalizeLods(Transform[] roots)
    {
        var b = BoundsOf(roots[0].GetComponentsInChildren<MeshRenderer>(true).Cast<Renderer>().ToArray());
        if (b.size.y <= 0.0001f) return;
        float k = PropHeight / b.size.y;
        foreach (var r in roots)
        {
            r.localScale = r.localScale * k;
        }

        b = BoundsOf(roots[0].GetComponentsInChildren<MeshRenderer>(true).Cast<Renderer>().ToArray());
        Vector3 delta = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        foreach (var r in roots)
        {
            r.localPosition += delta;
        }
    }

    static Bounds BoundsOf(Renderer[] renderers)
    {
        if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.1f);
        var b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    // ---------------------------------------------------------------------
    // Penempatan 12 duplikat prefab LOD di area Safety
    // ---------------------------------------------------------------------
    static void PlaceLodInstances(Transform safety)
    {
        var old = safety.Find(PropGroupName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var group = new GameObject(PropGroupName);
        group.transform.SetParent(safety, false);
        group.transform.localPosition = Vector3.zero;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) throw new Exception("Prefab LOD tidak ada: " + PrefabPath);

        for (int i = 0; i < InstanceCount; i++)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
            inst.name = "PROP_Saw_LOD_" + (i + 1).ToString("00");
            inst.transform.localPosition = Placements[i % Placements.Length];
            inst.transform.localRotation = Quaternion.Euler(0f, 200f + i * 13f, 0f);
            inst.transform.localScale = Vector3.one;
        }
        Debug.Log("[M10] " + InstanceCount + " duplikat prefab LOD ditempatkan di " + EnvName + "/" + SafetyName);
    }

    // ---------------------------------------------------------------------
    // Objek dinamis (non-static): longboard bergerak + script M10_DynamicProp
    // ---------------------------------------------------------------------
    static void BuildDynamicProp(Transform safety)
    {
        var old = safety.Find(DynamicName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(LongboardModelPath);
        if (model == null) throw new Exception("Longboard.fbx tidak ditemukan");

        var go = (GameObject)UnityEngine.Object.Instantiate(model, safety);
        go.name = DynamicName;

        // Normalisasi ukuran (panjang ~0.85 m) lalu letakkan di lantai.
        var b = BoundsOf(CollectRenderers(go));
        float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (maxDim > 0.0001f) go.transform.localScale = go.transform.localScale * (0.85f / maxDim);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);

        Vector3 localA = new Vector3(-1.5f, 0.5f, 0.2f);
        Vector3 localB = new Vector3(6.0f, 0.5f, -0.8f);
        go.transform.localPosition = localA;

        // Letakkan tepat di atas lantai area Safety.
        var bb = BoundsOf(CollectRenderers(go));
        float floorY = safety.TransformPoint(new Vector3(0f, 0.5f, 0f)).y;
        go.transform.position += Vector3.up * (floorY - bb.min.y);

        // Pastikan benar-benar non-static.
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);

        var controller = go.GetComponent<M10_DynamicProp>();
        if (controller == null) controller = go.AddComponent<M10_DynamicProp>();
        controller.pointA = safety.TransformPoint(localA);
        controller.pointB = safety.TransformPoint(localB);
        controller.speed = 0.35f;

        Debug.Log("[M10] Objek dinamis dibuat: " + DynamicName + " (non-static, jalur " + controller.pointA + " -> " + controller.pointB + ")");
    }

    // ---------------------------------------------------------------------
    // Light Probe Group untuk objek dinamis
    // ---------------------------------------------------------------------
    static void BuildProbeGroup(Transform safety)
    {
        var old = safety.Find(ProbeName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var go = new GameObject(ProbeName);
        go.transform.SetParent(safety, false);

        int nx = 6, ny = 3, nz = 6;
        Vector3 min = new Vector3(-5.5f, 0.8f, -5.5f);
        Vector3 max = new Vector3(8.5f, 2.4f, 4.5f);
        var probes = new List<Vector3>(nx * ny * nz);
        for (int y = 0; y < ny; y++)
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    probes.Add(new Vector3(
                        Mathf.Lerp(min.x, max.x, nx > 1 ? x / (float)(nx - 1) : 0.5f),
                        Mathf.Lerp(min.y, max.y, ny > 1 ? y / (float)(ny - 1) : 0.5f),
                        Mathf.Lerp(min.z, max.z, nz > 1 ? z / (float)(nz - 1) : 0.5f)));
                }

        var lpg = go.AddComponent<LightProbeGroup>();
        lpg.probePositions = probes.ToArray();
        Debug.Log("[M10] Light Probe Group dibuat: " + probes.Count + " probe di area " + SafetyName);
    }

    // ---------------------------------------------------------------------
    // Spotlight Mixed di area Safety + lighting settings
    // ---------------------------------------------------------------------
    static void ConfigureLights(Transform safety)
    {
        var old = safety.Find(LightName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var go = new GameObject(LightName);
        go.transform.SetParent(safety, false);
        go.transform.localPosition = new Vector3(1.7f, 2.3f, -0.6f);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        var light = go.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = new Color(1f, 0.95f, 0.86f);
        light.intensity = 320f;
        light.range = 14f;
        light.spotAngle = 130f;
        light.innerSpotAngle = 70f;
        light.shadows = LightShadows.Soft;
        light.lightmapBakeType = LightmapBakeType.Mixed;
        light.bounceIntensity = 1f;
        light.renderMode = LightRenderMode.Auto;

        // Spot light lama (Percobaan 1) tetap Baked seperti hasil percobaan sebelumnya.
        var bakedSpot = GameObject.Find("Point Light");
        if (bakedSpot != null)
        {
            var l = bakedSpot.GetComponent<Light>();
            if (l != null)
            {
                l.lightmapBakeType = LightmapBakeType.Baked;
                Debug.Log("[M10] Point Light Percobaan 1 dipertahankan Baked (mode " + l.lightmapBakeType + ")");
            }
        }

        Debug.Log("[M10] Mixed Light dibuat: " + LightName + " (Spot, intensity " + light.intensity + ", shadows Soft)");
    }

    static void EnsureLightingSettings()
    {
        if (File.Exists(LightingSettingsPath)) AssetDatabase.DeleteAsset(LightingSettingsPath);

        var ls = new LightingSettings();
        ls.name = "LS_M10_Latihan";
        AssetDatabase.CreateAsset(ls, LightingSettingsPath);

        ls.bakedGI = true;
        ls.realtimeGI = false;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        ls.lightmapResolution = 24f;     // 20-40 texels/unit sesuai modul
        ls.lightmapMaxSize = 1024;
        ls.lightmapPadding = 2;
        ls.directSampleCount = 32;
        ls.indirectSampleCount = 128;
        ls.environmentSampleCount = 128;
        ls.maxBounces = 2;
        ls.ao = false;
        ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
        ls.filteringMode = LightingSettings.FilterMode.Auto;

        // Baking otomatis dimatikan (OnDemand).
        var so = new SerializedObject(ls);
        var wf = so.FindProperty("m_GIWorkflowMode");
        if (wf != null) { wf.intValue = 1; so.ApplyModifiedPropertiesWithoutUndo(); }

        EditorUtility.SetDirty(ls);
        AssetDatabase.SaveAssets();
        Lightmapping.lightingSettings = ls;

        Debug.Log("[M10] Lighting Settings: res=" + ls.lightmapResolution + " texels/unit, direct=" +
                  ls.directSampleCount + ", indirect=" + ls.indirectSampleCount + ", mapper=" + ls.lightmapper);
    }

    static void EnsureCaptureObject()
    {
        var old = FindInScene(CaptureName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var go = new GameObject(CaptureName);
        go.AddComponent<M10_StatsCapture>();
        go.SetActive(false);
        Debug.Log("[M10] Objek capture performa dibuat (non-aktif): " + CaptureName);
    }

    /// <summary>Kamera uji statis (fov 60) yang dipakai untuk screenshot & metrik L1/L2.</summary>
    static void EnsureCaptureCamera(Transform safety)
    {
        var old = safety.Find(CameraName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var go = new GameObject(CameraName);
        go.transform.SetParent(safety, false);
        go.transform.position = new Vector3(CamX, CamY, CamZ);
        go.transform.rotation = Quaternion.Euler(CamPitch, CamYaw, 0f);

        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = CamFov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.allowHDR = true;
        cam.allowMSAA = true;

        var audio = go.AddComponent<AudioListener>();
        audio.enabled = false;

        // GameObject tetap aktif (agar mudah dicari saat Play Mode) tetapi komponen
        // Camera dimatikan supaya tidak ikut render di sesi normal.
        cam.enabled = false;
        Debug.Log("[M10] Kamera uji dibuat (non-aktif): " + CameraName + " di " + go.transform.position + " fov " + CamFov);
    }

    // =====================================================================
    // STEP 2: BAKE
    // =====================================================================
    static void Bake(string baker)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EnsureLightingSettings();

        if (Lightmapping.lightingSettings != null)
        {
            Lightmapping.lightingSettings.lightmapper = baker == "cpu"
                ? LightingSettings.Lightmapper.ProgressiveCPU
                : LightingSettings.Lightmapper.ProgressiveGPU;
        }

        Debug.Log("[M10] Bake dimulai (" + baker + ") ...");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        bool ok = Lightmapping.Bake();
        watch.Stop();
        Debug.Log("[M10] Bake selesai: " + ok + " dalam " + (watch.Elapsed.TotalMinutes).ToString("0.0") + " menit");

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.Refresh();
    }

    // =====================================================================
    // STEP 3: CAPTURE (Play Mode)
    // =====================================================================
    // Catatan: saat masuk Play Mode, domain script di-reload sehingga delegate
    // EditorApplication.update hilang. Karena itu status proses disimpan di file
    // penanda (Temp/m10_capture_armed) dan handler didaftarkan ulang setiap domain
    // load lewat [InitializeOnLoadMethod].
    static string ArmedPath { get { return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "Temp", "m10_capture_armed")); } }
    static string DonePath { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "09_Docs", "M10", "m10_capture_done.flag")); } }

    [InitializeOnLoadMethod]
    static void RegisterCaptureWatchdog()
    {
        EditorApplication.update -= WatchCapture;
        EditorApplication.update += WatchCapture;
    }

    static void WatchCapture()
    {
        if (!File.Exists(ArmedPath)) return;
        double age = (DateTime.Now - File.GetLastWriteTime(ArmedPath)).TotalSeconds;

        if (EditorApplication.isPlaying)
        {
            if (File.Exists(DonePath))
            {
                Debug.Log("[M10] Capture selesai, keluar dari Play Mode");
                EditorApplication.isPlaying = false;
            }
            else if (age > 300)
            {
                Debug.LogError("[M10] Capture timeout 300 s, keluar dari Play Mode");
                File.WriteAllText(DonePath, "timeout");
                EditorApplication.isPlaying = false;
            }
            return;
        }

        if (File.Exists(DonePath) || age > 330)
        {
            File.Delete(ArmedPath);
            if (File.Exists(DonePath)) File.Delete(DonePath);
            FinalizeScene();
            Debug.Log("[M10] Exit. Screenshot + metrik di Assets/09_Docs/M10");
            EditorApplication.update -= WatchCapture;
            EditorApplication.Exit(0);
        }
    }

    static void Capture()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EnsureCaptureCamera(FindChild(FindInScene(EnvName), SafetyName));
        EnsureCaptureObject();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        string metrics = Path.GetFullPath(Path.Combine(Application.dataPath, "09_Docs", "M10", "m10_metrics.json"));
        if (File.Exists(DonePath)) File.Delete(DonePath);
        if (File.Exists(metrics)) File.Delete(metrics);

        var cap = FindInScene(CaptureName);
        if (cap == null) { Debug.LogError("[M10] Objek capture tidak ada"); EditorApplication.Exit(1); return; }
        cap.SetActive(true);

        WriteCaptureConfig();

        File.WriteAllText(ArmedPath, DateTime.Now.ToString("o"));
        EditorApplication.isPlaying = true;
        Debug.Log("[M10] Masuk Play Mode untuk pengukuran...");
    }

    static void FinalizeScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path)) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var cap = FindInScene(CaptureName);
        if (cap != null) cap.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // =====================================================================
    // Output dokumen (config + build info)
    // =====================================================================
    static void WriteCaptureConfig()
    {
        if (lod0Tris == 0) ReadBuildInfo();

        var cfg = new M10CaptureConfig
        {
            captureCameraName = CameraName,
            camX = CamX,
            camY = CamY,
            camZ = CamZ,
            camYaw = CamYaw,
            camPitch = CamPitch,
            camFov = CamFov,
            lodTris = "LOD0 " + lod0Tris + " tris / LOD1 " + lod1Tris + " tris / LOD2 " + lod2Tris + " tris",
            dynamicObject = "Longboard (04_Model/Simple Garage/Models/Longboard.fbx), script M10_DynamicProp, non-static",
            dynamicLight = LightName + " (Spot, mode Mixed, shadows Soft)",
            lightProbeInfo = "Light Probe Group LPG_Safety, grid 6x3x6 = 108 probe"
        };
        string path = Path.Combine(Application.dataPath, "09_Docs", "M10", "m10_capture_config.json");
        File.WriteAllText(path, JsonUtility.ToJson(cfg, true));
        AssetDatabase.ImportAsset("Assets/09_Docs/M10/m10_capture_config.json");
    }

    /// <summary>Baca lagi angka triangle LOD dari hasil langkah build (proses terpisah).</summary>
    static void ReadBuildInfo()
    {
        string path = Path.Combine(Application.dataPath, "09_Docs", "M10", "m10_build_info.json");
        if (!File.Exists(path)) return;
        string json = File.ReadAllText(path);
        lod0Tris = ParseInt(json, "lod0Tris");
        lod1Tris = ParseInt(json, "lod1Tris");
        lod2Tris = ParseInt(json, "lod2Tris");
    }

    static int ParseInt(string json, string key)
    {
        string token = "\"" + key + "\":";
        int i = json.IndexOf(token, StringComparison.Ordinal);
        if (i < 0) return 0;
        i += token.Length;
        int end = i;
        while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '-' || json[end] == ' ')) end++;
        int v;
        return int.TryParse(json.Substring(i, end - i).Trim(), out v) ? v : 0;
    }

    static void WriteBuildInfo()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine("  \"unityVersion\": \"" + Application.unityVersion + "\",");
        sb.AppendLine("  \"scene\": \"" + ScenePath + "\",");
        sb.AppendLine("  \"prefab\": \"" + PrefabPath + "\",");
        sb.AppendLine("  \"lod0Tris\": " + lod0Tris + ",");
        sb.AppendLine("  \"lod1Tris\": " + lod1Tris + ",");
        sb.AppendLine("  \"lod2Tris\": " + lod2Tris + ",");
        sb.AppendLine("  \"lod1Percent\": " + (lod0Tris > 0 ? (100f * lod1Tris / lod0Tris) : 0).ToString("0.0") + ",");
        sb.AppendLine("  \"lod2Percent\": " + (lod0Tris > 0 ? (100f * lod2Tris / lod0Tris) : 0).ToString("0.0") + ",");
        sb.AppendLine("  \"instances\": " + InstanceCount + ",");
        sb.AppendLine("  \"stamp\": \"" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\"");
        sb.AppendLine("}");
        string path = Path.Combine(Application.dataPath, "09_Docs", "M10", "m10_build_info.json");
        File.WriteAllText(path, sb.ToString());
    }

    // =====================================================================
    // Helpers
    // =====================================================================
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

    static string Sanitize(string name)
    {
        var chars = name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray();
        return new string(chars);
    }

    static string GetArg(string key)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
        return null;
    }

    static GameObject FindInScene(string name)
    {
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.gameObject;
        }
        return null;
    }

    static Transform FindChild(GameObject parent, string childName)
    {
        if (parent == null) return null;
        foreach (var t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == childName) return t;
        return null;
    }
}
