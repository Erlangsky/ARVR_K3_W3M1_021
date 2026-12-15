using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

[Serializable]
public class M10CaptureConfig
{
    public string safetyPath = "ENVIRONMENT/Safety";
    public string lodGroupName = "LOD_Saw";
    public string captureCameraName = "CAM_Uji_Performa";
    public string shotFolder = "Assets/09_Docs/M10/Screenshots";
    public string metricsPath = "Assets/09_Docs/M10/m10_metrics.json";
    public string flagPath = "Assets/09_Docs/M10/m10_capture_done.flag";
    public float camX = 11.5f;
    public float camY = 2.36f;
    public float camZ = 18.0f;
    public float camYaw = 237.5f;
    public float camPitch = -8f;
    public float camFov = 60f;
    public int warmupFrames = 30;
    public int sampleFrames = 60;
    public string lodTris = "";
    public string dynamicObject = "";
    public string dynamicLight = "";
    public string lightProbeInfo = "";
}

[Serializable]
public class M10LodInstance
{
    public string name;
    public float distance;
    public float screenHeight;
    public int level;
    public string world;
}

[Serializable]
public class M10ScenarioMetrics
{
    public string id;
    public string label;
    public string state;
    public int drawCalls = -1;
    public int batches = -1;
    public int setPassCalls = -1;
    public int triangles = -1;
    public int vertices = -1;
    public int shadowCasters = -1;
    public float frameTimeMs = -1f;
    public float fps = -1f;
    public string resolution = "";
    public int lod0;
    public int lod1;
    public int lod2;
    public int culled;
    public string screenshot = "";
    public List<M10LodInstance> instances = new List<M10LodInstance>();
}

[Serializable]
public class M10MetricsFile
{
    public string stamp;
    public string scene;
    public string unityVersion;
    public string renderPipeline;
    public string cameraPose;
    public string cameraObject;
    public string testObject;
    public int instanceCount;
    public string lodThresholds;
    public string lodTris;
    public string dynamicObject;
    public string dynamicLight;
    public string lightProbeInfo;
    public string method;
    public List<M10ScenarioMetrics> scenarios = new List<M10ScenarioMetrics>();
}

/// <summary>
/// Pengambil metrik performa Latihan M10 (Play Mode).
///
/// Skenario:
///   L1 = "sebelum"  -> semua duplikat dipaksa LOD 0 (ForceLOD 0), yaitu kondisi
///                      sebelum optimasi LOD Group.
///   L2 = "sesudah"  -> LOD Group aktif normal (ForceLOD -1) sehingga tiap duplikat
///                      memilih LOD 0 / LOD 1 / LOD 2 / Culled sesuai jarak.
///
/// Angka Draw Calls/Batches/SetPass/Tris/Verts dibaca dari UnityEditor.UnityStats
/// (sumber yang sama dengan jendela Stats) lalu dirata-rata; screenshot Game view
/// diambil pada frame yang sama dan dianotasi panel statistik saat laporan dibuat.
/// </summary>
public class M10_StatsCapture : MonoBehaviour
{
    private M10CaptureConfig cfg;
    private Camera shotCam;
    private readonly List<LODGroup> groups = new List<LODGroup>();
    private readonly List<M10ScenarioMetrics> results = new List<M10ScenarioMetrics>();

    private void Start()
    {
        cfg = LoadConfig();
        if (cfg == null) return;
        StartCoroutine(RunAll());
    }

    /// <summary>Kunci fov kamera uji (sistem XR kadang menimpa fov kamera lain).</summary>
    private void LateUpdate()
    {
        if (shotCam != null && cfg != null && !Mathf.Approximately(shotCam.fieldOfView, cfg.camFov))
            shotCam.fieldOfView = cfg.camFov;
    }

    private M10CaptureConfig LoadConfig()
    {
        string path = Path.Combine(Application.dataPath, "09_Docs", "M10", "m10_capture_config.json");
        if (!File.Exists(path)) { Debug.LogError("[M10] Config capture tidak ada: " + path); return null; }
        return JsonUtility.FromJson<M10CaptureConfig>(File.ReadAllText(path));
    }

    private IEnumerator RunAll()
    {
        Debug.Log("[M10] Capture mulai.");
        yield return new WaitForSeconds(1.5f);


        SetupCamera();
        yield return new WaitForSeconds(0.5f);
        CollectGroups();
        Debug.Log("[M10] LOD Group area Safety: " + groups.Count);

        // Bekukan objek dinamis selama pengukuran agar pose L1 dan L2 identik
        // (objek tetap non-static dan tetap disinari Mixed Light + Light Probe).
        var dyn = GameObject.Find("PROP_Dinamis_Longboard");
        if (dyn != null)
        {
            var b = dyn.GetComponent<M10_DynamicProp>();
            if (b != null) { b.enabled = false; Debug.Log("[M10] Objek dinamis dibekukan saat pengukuran"); }
        }

        // Pemanasan: paksa tiap level sekali agar shader/lightmap untuk LOD 1 dan 2
        // sudah terkompilasi sebelum angka diukur.
        for (int level = 0; level <= 2; level++)
        {
            ForceAll(level);
            yield return new WaitForSeconds(1.2f);
        }

        yield return Scenario("L1", "before", "SEBELUM optimasi - 12 duplikat memakai LOD 0",
            forceLevel: 0);
        yield return Scenario("L2", "after", "SESUDAH optimasi - LOD Group aktif (0 / 1 / 2 / Culled)",
            forceLevel: -1);

        WriteMetrics();
        string flag = Path.GetFullPath(Path.Combine(Application.dataPath, "..", cfg.flagPath));
        File.WriteAllText(flag, "done " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Debug.Log("[M10] Capture selesai.");
    }

    private void SetupCamera()
    {
        var go = GameObject.Find(cfg.captureCameraName);
        if (go != null)
        {
            shotCam = go.GetComponent<Camera>();
            if (shotCam == null) shotCam = go.AddComponent<Camera>();
            go.transform.position = new Vector3(cfg.camX, cfg.camY, cfg.camZ);
            go.transform.rotation = Quaternion.Euler(cfg.camPitch, cfg.camYaw, 0f);
            shotCam.fieldOfView = cfg.camFov;
            shotCam.depth = 100f;
            shotCam.enabled = true;
            // Jangan biarkan sistem XR menimpa fov kamera uji (XR memakai fov headset 111,66).
            shotCam.stereoTargetEye = StereoTargetEyeMask.None;
            go.SetActive(true);

            // Matikan kamera lain (XR Rig) agar Game view menampilkan kamera uji saja.
            int off = 0;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (c == shotCam) continue;
                if (c.enabled) { c.enabled = false; off++; }
            }
            Debug.Log("[M10] Kamera uji aktif di " + go.transform.position + " fov " + cfg.camFov +
                      " (kamera lain dimatikan: " + off + ")");
        }
        else
        {
            Debug.LogWarning("[M10] Kamera uji tidak ditemukan, memakai Main Camera.");
            shotCam = Camera.main;
        }
    }

    private void CollectGroups()
    {
        groups.Clear();
        var env = GameObject.Find("ENVIRONMENT");
        var safety = env != null ? env.transform.Find("Safety") : null;
        var root = safety != null ? safety.Find(cfg.lodGroupName) : null;
        if (root == null) { Debug.LogError("[M10] Grup " + cfg.lodGroupName + " tidak ditemukan"); return; }
        for (int i = 0; i < root.childCount; i++)
        {
            var g = root.GetChild(i).GetComponent<LODGroup>();
            if (g != null) groups.Add(g);
        }
    }

    private void ForceAll(int level)
    {
        foreach (var g in groups) g.ForceLOD(level);
    }

    private IEnumerator Scenario(string id, string state, string label, int forceLevel)
    {
        ForceAll(forceLevel);
        yield return new WaitForSeconds(1.5f);

        var m = new M10ScenarioMetrics { id = id, state = state, label = label };

        long draw = 0, batches = 0, setpass = 0, tris = 0, verts = 0, shadow = 0;
        float dtSum = 0f;
        int n = 0;
        for (int i = 0; i < Mathf.Max(20, cfg.sampleFrames); i++)
        {
            yield return null;
            draw += (long)Stat("drawCalls");
            batches += (long)Stat("batches");
            setpass += (long)Stat("setPassCalls");
            tris += (long)Stat("triangles");
            verts += (long)Stat("vertices");
            shadow += (long)Stat("shadowCasters");
            dtSum += Time.unscaledDeltaTime;
            n++;
        }
        if (n == 0) n = 1;

        m.drawCalls = (int)(draw / n);
        m.batches = (int)(batches / n);
        m.setPassCalls = (int)(setpass / n);
        m.triangles = (int)(tris / n);
        m.vertices = (int)(verts / n);
        m.shadowCasters = (int)(shadow / n);
        float avgDt = dtSum / n;
        m.frameTimeMs = avgDt * 1000f;
        m.fps = avgDt > 0f ? 1f / avgDt : -1f;
        m.resolution = Screen.width + "x" + Screen.height;

        DescribeInstances(m, forceLevel);

        // Screenshot final (setelah state stabil).
        string file = id + "_" + (state == "before" ? "LOD0_only" : "LOD_active") + ".png";
        ShotFile(file);
        m.screenshot = cfg.shotFolder + "/" + file;

        Debug.Log("[M10] " + id + " (" + state + ") DrawCalls=" + m.drawCalls + " Batches=" + m.batches +
                  " SetPass=" + m.setPassCalls + " Tris=" + m.triangles + " Verts=" + m.vertices +
                  " FrameMs=" + m.frameTimeMs.ToString("0.00") +
                  " LOD0/1/2/Culled=" + m.lod0 + "/" + m.lod1 + "/" + m.lod2 + "/" + m.culled);

        results.Add(m);
        yield return null;
        yield return null;
    }

    private void DescribeInstances(M10ScenarioMetrics m, int forceLevel)
    {
        var lods = groups.Count > 0 ? groups[0].GetLODs() : new LOD[0];
        foreach (var g in groups)
        {
            var inst = new M10LodInstance { name = g.name };
            inst.distance = Vector3.Distance(shotCam.transform.position, g.transform.TransformPoint(g.localReferencePoint));
            inst.world = g.transform.position.ToString("0.00");
            inst.screenHeight = ScreenHeight(g);
            // L1 memaksa semua duplikat ke LOD 0 (kondisi sebelum optimasi), jadi
            // level yang benar-benar dirender adalah LOD 0 untuk semua instance.
            inst.level = forceLevel >= 0 ? forceLevel : LevelOf(g, lods, inst.screenHeight);
            switch (inst.level)
            {
                case 0: m.lod0++; break;
                case 1: m.lod1++; break;
                case 2: m.lod2++; break;
                default: m.culled++; break;
            }
            m.instances.Add(inst);
        }
    }

    private float ScreenHeight(LODGroup g)
    {
        float dist = Vector3.Distance(shotCam.transform.position, g.transform.TransformPoint(g.localReferencePoint));
        if (dist < 0.01f) dist = 0.01f;
        // Pakai fov dari konfigurasi (fov kamera bisa diubah sementara oleh sistem XR).
        float halfFov = cfg.camFov * 0.5f * Mathf.Deg2Rad;
        return g.size / (2f * dist * Mathf.Tan(halfFov));
    }

    private static int LevelOf(LODGroup g, LOD[] lods, float height)
    {
        for (int i = 0; i < lods.Length; i++)
            if (height >= lods[i].screenRelativeTransitionHeight) return i;
        return 99; // di bawah ambang terakhir = Culled
    }

    private void ShotFile(string file)
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", cfg.shotFolder));
        Directory.CreateDirectory(folder);
        string full = Path.Combine(folder, file);
        if (File.Exists(full)) File.Delete(full);
        ScreenCapture.CaptureScreenshot(full, 1);
    }

    private void WriteMetrics()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", cfg.metricsPath));
        Directory.CreateDirectory(Path.GetDirectoryName(path));

        var data = new M10MetricsFile
        {
            stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            scene = "Assets/00_Scenes/SCN_Optimasi_LightingLOD.unity",
            unityVersion = Application.unityVersion,
            renderPipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null
                ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.GetType().Name : "Built-in",
            cameraPose = "pos (" + cfg.camX.ToString("0.##") + ", " + cfg.camY.ToString("0.##") + ", " + cfg.camZ.ToString("0.##") +
                         ")  yaw " + cfg.camYaw.ToString("0.#") + "  fov " + cfg.camFov.ToString("0.#"),
            cameraObject = cfg.captureCameraName,
            testObject = "Saw (Assets/04_Model/Simple Garage/Models/Saw.fbx)",
            instanceCount = groups.Count,
            lodThresholds = string.Join(" / ", Levels()),
            lodTris = cfg.lodTris,
            dynamicObject = cfg.dynamicObject,
            dynamicLight = cfg.dynamicLight,
            lightProbeInfo = cfg.lightProbeInfo,
            method = "Draw Calls/Batches/SetPass Calls/Tris/Verts dibaca dari UnityStats (jendela Stats) di Play Mode, " +
                     "rata-rata " + Mathf.Max(20, cfg.sampleFrames) + " frame per skenario, resolusi dan pose kamera identik. " +
                     "L1 = semua duplikat dipaksa LOD 0 (ForceLOD 0). L2 = LOD Group aktif normal.",
            scenarios = new List<M10ScenarioMetrics>(results)
        };
        File.WriteAllText(path, JsonUtility.ToJson(data, true));
        Debug.Log("[M10] Metrik ditulis: " + path);
    }

    private string[] Levels()
    {
        if (groups.Count == 0) return new string[0];
        var lods = groups[0].GetLODs();
        var list = new List<string>();
        for (int i = 0; i < lods.Length; i++)
            list.Add("LOD" + i + " >= " + (lods[i].screenRelativeTransitionHeight * 100f).ToString("0") + "%");
        list.Add("Culled < " + (lods[lods.Length - 1].screenRelativeTransitionHeight * 100f).ToString("0") + "%");
        return list.ToArray();
    }

    // ------------------------------------------------------------------
    // Statistik: baca properti statis UnityEditor.UnityStats lewat reflection
    // (kelas yang sama dengan sumber jendela Stats di Editor).
    // ------------------------------------------------------------------
    private static Type statsType;
    private static bool scanned;

    private static float Stat(string name)
    {
        if (!scanned)
        {
            scanned = true;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType("UnityEditor.UnityStats");
                if (t != null) { statsType = t; break; }
            }
            if (statsType == null) Debug.LogWarning("[M10] UnityStats tidak ditemukan, metrik = -1");
        }
        if (statsType == null) return -1f;
        var prop = statsType.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        if (prop == null) return -1f;
        object v = prop.GetValue(null);
        if (v is int i) return i;
        if (v is float f) return f;
        if (v is double d) return (float)d;
        if (v is long l) return l;
        return -1f;
    }
}
