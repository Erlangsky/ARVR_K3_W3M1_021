# Latihan M10 — Optimasi Visual & Performa 3D (Light Baking & LOD Group)

> **Batas validasi:** panel statistik pada gambar adalah anotasi rata-rata
> UnityStats, bukan panel Stats asli. State LOD 3/3/3/3 dan screen height di bawah
> adalah estimasi matematis dari FOV konfigurasi 60°, bukan pembacaan renderer.
> XR tercatat menimpa FOV kamera menjadi 111,7° saat capture. Karena itu distribusi
> LOD aktual belum terverifikasi, walaupun pengurangan geometri A/B terukur.

**Scene:** `Assets/00_Scenes/SCN_Optimasi_LightingLOD.unity`
**Area kerja:** `ENVIRONMENT -> Safety` (semua objek baru berada di bawah node ini)
**Aset sumber:** `Assets/04_Model/Simple Garage` (`Saw.fbx`, `Longboard.fbx`)

---

## 1. Ringkasan

Bab latihan dikerjakan di scene hasil Percobaan 2 (`SCN_Optimasi_LightingLOD`) yang
lightmap-nya sudah ada. Pekerjaan baru:

1. **Properti high-poly baru + LOD Group asli** — model `Saw.fbx` (2.677 triangle
   di file FBX, 4.047 triangle setelah import Unity) dijadikan prefab
   `Assets/03_Prefabs/PREF_Saw_LOD.prefab` dengan 3 level LOD + **Culled**.
2. **12 duplikat prefab** ditempatkan pada jarak 3–11,4 m dari kamera uji
   (`ENVIRONMENT/Safety/LOD_Saw/PROP_Saw_LOD_01..12`).
3. **1 objek dinamis non-static** — `PROP_Dinamis_Longboard` dengan script
   `M10_DynamicProp`, disinari **Mixed Light** `LGT_Safety_Mixed` (spot) untuk
   direct realtime + **Light Probe Group** `LPG_Safety` (108 probe) untuk indirect.
   Lighting di-bake ulang setelah perubahan.
4. **Pengukuran before/after** memakai jumlah objek dan pose kamera yang sama
   (`CAM_Uji_Performa`), hasil ditulis ke `Assets/09_Docs/M10/m10_metrics.json`.

Tidak ada error kompilasi maupun error kritis saat Play Mode. Pesan OpenXR yang
muncul hanya informasi lingkungan (mesin tanpa headset VR).

---

## 2. Prefab LOD Saw

| Level | Mesh | Triangle | % dari LOD 0 | Ambang screen height |
|---|---|---|---|---|
| LOD 0 | `Saw_LOD0` (mesh asli) | 4.047 | 100% | ≥ 27% |
| LOD 1 | `Saw_LOD1` (vertex clustering ~50%) | 1.996 | 49,3% | ≥ 17% |
| LOD 2 | `Saw_LOD2` (vertex clustering ~18%) | 677 | 16,7% | ≥ 12% |
| Culled | — | 0 | 0% | < 12% |

- LOD Group: `Local Reference Point (0, 0.7, 0)`, `Size 1.4`, tanpa cross-fade.
- Mesh LOD 0 di-import dengan **Generate Lightmap UVs** dan **Read/Write** agar bisa
  di-bake; child LOD 0 ditandai `Contribute GI` (bukan `Batching Static`).
- Mesh LOD 1/LOD 2 **non-static** (lightmap index −1) dan mendapat indirect dari
  Light Probe Group, sehingga tidak ada artefak UV/lightmap saat LOD berganti.
- Prefab lama Percobaan 2 (`Properti_LOD.prefab`) tidak diubah.

Ambang di atas dikalibrasi untuk kamera uji (fov 60) pada jarak 3–11,4 m sehingga
keempat state benar-benar terpakai: **3 × LOD 0, 3 × LOD 1, 3 × LOD 2, 3 × Culled**.

### Sebaran 12 duplikat (L2)

| Instance | Jarak (m) | Screen height | State |
|---|---:|---:|---|
| PROP_Saw_LOD_11 | 3,01 | 40,2% | LOD 0 |
| PROP_Saw_LOD_12 | 3,92 | 30,9% | LOD 0 |
| PROP_Saw_LOD_09 | 4,30 | 28,2% | LOD 0 |
| PROP_Saw_LOD_08 | 5,45 | 22,2% | LOD 1 |
| PROP_Saw_LOD_10 | 6,40 | 18,9% | LOD 1 |
| PROP_Saw_LOD_07 | 6,79 | 17,9% | LOD 1 |
| PROP_Saw_LOD_06 | 8,26 | 14,7% | LOD 2 |
| PROP_Saw_LOD_04 | 8,75 | 13,9% | LOD 2 |
| PROP_Saw_LOD_05 | 8,98 | 13,5% | LOD 2 |
| PROP_Saw_LOD_02 | 10,44 | 11,6% | **Culled** |
| PROP_Saw_LOD_03 | 10,98 | 11,0% | **Culled** |
| PROP_Saw_LOD_01 | 11,40 | 10,6% | **Culled** |

---

## 3. Objek dinamis + Mixed Light + Light Probe

- `PROP_Dinamis_Longboard` (model `Longboard.fbx`) bergerak bolak-balik dari
  world (4,22; 1,00; 13,95) ke (−3,28; 1,00; 14,95), naik-turun 3 cm dan berputar
  35°/s (`M10_DynamicProp`, speed 0,35). Objek **tidak** static / tidak
  `Contribute GI`, jadi tidak ikut lightmap.
- `LGT_Safety_Mixed`: Spot, mode **Mixed**, warna (1; 0,95; 0,86), intensitas 320,
  range 14 m, spot angle 130°, inner 70°, bayangan **Soft**. Direct light dihitung
  realtime; indirect masuk ke lightmap/probe (`MixedLightingMode.IndirectOnly`).
- `LPG_Safety`: Light Probe Group grid 6×3×6 = **108 probe** di dalam ruangan.
- Lighting Settings `Assets/00_Scenes/SCN_Optimasi_LightingLOD/LS_M10_Latihan.lighting`:
  24 texels/unit, atlas 1024, direct 32 / indirect 128 sample, 2 bounce, AO off,
  ProgressiveGPU. Bake ulang berhasil → 3 lightmap (BC6H) + LightingData terbarui.

---

## 4. Metode pengukuran

- Kamera uji statis `CAM_Uji_Performa` (child `Safety`): world (5,5; 1,8; 17,5),
  yaw 237,5°, pitch −8°, **fov 60**, komponen Camera dimatikan di scene dan
  diaktifkan hanya saat capture (kamera XR dimatikan agar tampilan stabil).
- **L1 (sebelum):** semua 12 duplikat dipaksa `LODGroup.ForceLOD(0)` — kondisi
  seolah belum ada optimasi LOD.
- **L2 (sesudah):** `ForceLOD(-1)` — LOD Group aktif normal (0/1/2/Culled).
- Jumlah objek, pose kamera, resolusi (1469×747), dan objek dinamis **identik**
  (objek dinamis dibekukan hanya selama pengukuran agar A/B adil).
- Angka diambil dari `UnityEditor.UnityStats` (sumber yang sama dengan jendela
  **Stats**) dan dirata-rata 60 frame per skenario. Screenshot Game view diambil
  pada frame yang sama; panel statistik pada gambar laporan dianotasi dari nilai
  `m10_metrics.json` (`Tools/laporan/make_stats_shots.py`).

---

## 5. Hasil before / after

| Metrik | L1 — Sebelum (LOD 0) | L2 — Sesudah (LOD Group) | Selisih |
|---|---:|---:|---:|
| Draw Calls | 523 | 523 | 0 |
| Batches | 523 | 523 | 0 |
| SetPass Calls | 89 | 92 | +3 |
| Triangles | 331.544 | 304.190 | **−27.354 (−8,3%)** |
| Vertices | 653.079 | 557.424 | **−95.655 (−14,6%)** |
| Frame time | 3,70 ms (≈270 fps) | 3,67 ms (≈272 fps) | −0,03 ms (setara) |
| State LOD | 12 / 0 / 0 / 0 | 3 / 3 / 3 / 3 | — |

### Analisis

- **Geometri Saw turun drastis.** 12 instance LOD 0 = 48.564 triangle. Setelah LOD
  aktif: 3×4.047 + 3×1.996 + 3×677 + 3×0 = **20.160 triangle (−58,5%)**. Karena
  kamera uji juga memperlihatkan seluruh isi ruangan (perabot, dinding, lantai),
  penurunan triangle total scene “hanya” 8,3%.
- **Draw Calls/Batches tidak berubah.** Pengurangan geometri tidak otomatis
  mengurangi jumlah draw call. SRP Batcher mengurangi biaya persiapan render,
  bukan otomatis menggabungkan draw call. Penyebab rinci perlu Frame Debugger.
- **SetPass +3** tercatat pada L2; penyebabnya belum diisolasi.
- **Frame time relatif sama** (3,70 vs 3,67 ms). Satu pengujian Editor belum
  membuktikan peningkatan FPS atau kondisi CPU/GPU-bound. Uji berulang pada
  build/perangkat target diperlukan.
- **State Culled**: 3 duplikat terjauh (10,4–11,4 m) memiliki screen height
  10,6–11,6%, di bawah ambang terakhir 12%. Unity memilih level **Culled** —
  renderer tidak digambar sama sekali (0 triangle), jadi tidak ada biaya vertex
  maupun fragment. Ini adalah level terakhir LOD Group (tanpa billboard), sesuai
  tujuan optimasi untuk objek yang sudah terlalu kecil di layar.

---

## 6. Cara mendemonstrasikan

1. Buka `SCN_Optimasi_LightingLOD`, tekan **Play**; gunakan `CAM_Uji_Performa`
   (aktifkan komponen Camera) atau jalankan ulang capture:
   `Unity.exe -projectPath <proyek> -executeMethod LatihanM10Builder.Run -m10step capture`.
2. Pilih `ENVIRONMENT/Safety/LOD_Saw/PROP_Saw_LOD_01`; di Inspector LOD Group
   terlihat 3 level + Culled. Geser slider preview untuk memperlihatkan LOD 0/1/2.
3. Pilih `PROP_Dinamis_Longboard` saat Play untuk melihat objek bergerak; bayangan
   dan highlight mengikuti Mixed Light, indirect dari probe.
4. Bandingkan screenshot `Screenshots/L1_LOD0_only_stats.png` (semua LOD 0)
   dengan `Screenshots/L2_LOD_active_stats.png` (LOD Group aktif + 3 Culled).

---

## 7. Berkas hasil

| Berkas | Keterangan |
|---|---|
| `Assets/03_Prefabs/PREF_Saw_LOD.prefab` | Prefab LOD Group Saw (LOD 0/1/2 + Culled) |
| `Assets/03_Prefabs/LOD_M10/Saw_LOD1.asset`, `Saw_LOD2.asset` | Mesh hasil decimation |
| `Assets/01_Scripts/M10_DynamicProp.cs` | Gerak objek dinamis |
| `Assets/01_Scripts/M10_StatsCapture.cs` | Capture metrik + screenshot (Play Mode) |
| `Assets/Editor/LatihanM10Builder.cs` | Build/bake/capture otomatis |
| `Assets/09_Docs/M10/m10_metrics.json` | Data mentah pengukuran |
| `Assets/09_Docs/M10/Screenshots/*_stats.png` | Screenshot Game + panel Stats |
| `Assets/09_Docs/M10/LAPORAN_LATIHAN_M10.pdf` | Laporan final (ekspor Word) |
| `Assets/09_Docs/M10/LAPORAN_LATIHAN_M10.docx` | Sumber Word laporan |

## 8. Aset & lisensi

- `Saw.fbx`, `Longboard.fbx` — berasal dari paket **Simple Garage** di proyek
  (`Assets/04_Model/Simple Garage`). Ketentuan lisensi belum diverifikasi;
  penggunaan untuk latihan tidak otomatis mengizinkan redistribusi publik.
- Tekstur/mesh lain mengikuti aset scene Percobaan 2 yang sudah ada.
