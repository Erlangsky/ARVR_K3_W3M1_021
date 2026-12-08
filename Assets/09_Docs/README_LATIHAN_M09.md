# Latihan MDL_ARVR_M09 — Scene `SCN_IndustrialMedia`

Dokumen ini merangkum pemenuhan seluruh kriteria Latihan Modul ARVR M09 pada
scene **`Assets/00_Scenes/SCN_IndustrialMedia.unity`**, termasuk sumber aset,
lisensi, tabel optimasi terukur, dan cara mendemonstrasikannya.

---

## 1. Ringkasan

Pekerjaan dilakukan pada scene `SCN_IndustrialMedia` dengan menambahkan area
pameran baru bernama **`SHOWCASE_IndustrialMedia`** di tengah area mesin
Produksi (world `(30.5, 1, 16)`), berisi:

| Objek | Jenis | Keterangan |
|---|---|---|
| `PAD_ConcreteFloor_4K` | Plane lantai | Material beton 4K (base color + **normal map**) |
| `MDL_Kenney_Conveyor` | Model eksternal | Kenney Factory Kit |
| `MDL_Kenney_Machine` | Model eksternal | Kenney Factory Kit |
| `MDL_Kenney_RobotArm` | Model eksternal | Kenney Factory Kit |
| `PREF_Cog_Spin_01..03` | Prefab berulang | Prefab sama dipakai **3 kali**, berputar via Animator |
| `PROP_Grab_Cog` | Objek grab | `XRGrabInteractable` + `Rigidbody` + `BoxCollider` |
| `AUDIO_3D_Mechanical` | Audio 3D | `AudioSource` spatialBlend 1, rolloff Logarithmic |
| `LGT_Showcase` | Lampu | Point light penerangan area pameran |
| `SCREEN_3DLocalVideo` | Layar video 3D | `VideoPlayer` → RenderTexture → material layar |

Semua aset baru diberi prefiks penamaan yang konsisten
(`MAT_`, `MDL_`, `PREF_`, `ANM_`, `CTRL_`, `RT_`, `PROP_`, `FX_`, `AUDIO_`, `LGT_`, `SCREEN_`).

---

## 2. Sumber Aset & Lisensi

| Aset | Sumber | Lisensi |
|---|---|---|
| `machine.fbx`, `conveyor.fbx`, `robot-arm-a.fbx`, `cog-a.fbx`, `colormap.png` | Kenney — *Factory Kit 3.0* (www.kenney.nl) | **CC0 1.0** (public domain). Salinan lisensi: `Assets/04_Model/Kenney_Factory_Kit/License.txt` |
| `concrete_floor_4k.gltf` + `textures/*.jpg` | Material *concrete_floor_4k* (Poly Haven, disediakan modul MDL_ARVR_M09) | **CC0** (mengikuti paket modul) |
| Video `How This Industrial Machine Works ....mp4` | Aset lokal modul (sudah ada di `Assets/07_Images`) | Digunakan untuk pembelajaran |
| Audio `impactMetal_heavy_004.ogg` | Aset lokal modul (sudah ada di `Assets/06_Audios`) | Digunakan untuk pembelajaran |

Semua aset baru diletakkan di dalam struktur folder proyek:

```
Assets/
├── 00_Scenes/SCN_IndustrialMedia.unity
├── 02_Materials/
│   ├── MAT_Concrete_Floor_4K.mat      (base color + normal map + ARM)
│   ├── MAT_Kenney_Colormap.mat        (texture palette Kenney)
│   └── MAT_VideoScreen.mat            (Unlit + RenderTexture)
├── 03_Prefabs/PREF_Cog_Spin.prefab
├── 04_Model/
│   ├── Kenney_Factory_Kit/  (Models, Textures, License.txt)
│   └── ConcreteFloor_4K/    (gltf, bin, textures)
├── 05_Animation/
│   ├── ANM_Cog_Spin.anim
│   └── CTRL_Cog_Spin.controller
├── 07_Images/RT_IndustrialVideo.renderTexture
└── 09_Docs/README_LATIHAN_M09.md  + measurements.json
```

---

## 3. Pemenuhan Kriteria Latihan

| # | Kriteria | Implementasi di scene | Status |
|---|---|---|---|
| 1 | ≥ 3 model 3D eksternal | 4 model Kenney: `MDL_Kenney_Conveyor`, `MDL_Kenney_Machine`, `MDL_Kenney_RobotArm`, `PROP_Grab_Cog` (+ `PAD_ConcreteFloor_4K` dari glTF) | ✅ |
| 2 | ≥ 1 prefab dipakai lebih dari sekali | `PREF_Cog_Spin_01`, `_02`, `_03` (3 instance prefab yang sama) | ✅ |
| 3 | ≥ 2 material bertekstur berbeda | `MAT_Concrete_Floor_4K` dan `MAT_Kenney_Colormap` (+ `MAT_VideoScreen`) | ✅ |
| 4 | ≥ 1 material memakai normal map | `MAT_Concrete_Floor_4K` → `_BumpMap` = `concrete_floor_nor_gl_4k.jpg`, keyword `_NORMALMAP` aktif | ✅ |
| 5 | Audio 3D (terbukti berubah dengan jarak) | `AUDIO_3D_Mechanical`: `spatialBlend = 1`, `rolloffMode = Logarithmic`, `minDistance = 1`, `maxDistance = 18`; AudioSource mesin lama juga di-set 3D | ✅ |
| 6 | Layar video 3D lokal (tanpa internet) | `SCREEN_3DLocalVideo`: `VideoPlayer` memakai clip `.mp4` lokal, `renderMode = RenderTexture`, target `RT_IndustrialVideo`, material `MAT_VideoScreen` | ✅ |
| 7 | Animation Clip + Animator | `ANM_Cog_Spin.anim` (rotasi 0→360°, loop) + `CTRL_Cog_Spin.controller` dipasang pada `PREF_Cog_Spin` | ✅ |
| 8 | Particle System relevan | `FX_MachineSpark` aktif di area mesin (percikan las/gesekan), dioptimasi rate 10 / max 25 | ✅ |
| 9 | Objek dapat di-grab | `PROP_Grab_Cog` dengan `XRGrabInteractable` + `Rigidbody` + `BoxCollider`; root `INTERACTABLE_OBJECTS` diaktifkan | ✅ |
| 10 | Area teleport valid | `TELEPORTATION_AREA` aktif berisi `AREA1`–`AREA11` dengan komponen `TeleportationArea` + `MeshCollider` | ✅ |
| 11 | ≥ 3 optimasi aset + tabel before/after | Lihat bagian 4 (4 optimasi tekstur terukur + optimasi audio/partikel/material) | ✅ |
| 12 | Hierarki, folder, penamaan, catatan lisensi | Lihat bagian 2 dan 5 | ✅ |

---

## 4. Tabel Optimasi Aset (Before / After)

Pengukuran dilakukan otomatis oleh `Assets/Editor/LatihanM09Builder.cs`
menggunakan `Profiler.GetRuntimeMemorySizeLong` pada tekstur yang sudah
diimpor, dan disimpan di `Assets/09_Docs/measurements.json`.

| # | Aset | Sebelum (4096 / asli) | Sesudah (optimasi) | Penghematan memori |
|---|---|---|---|---|
| 1 | `concrete_floor_diff_4k.jpg` (base color) | 4096×4096 — 11.185.720 B (≈ 10.7 MB) | 1024×1024 — 699.960 B (≈ 684 KB) | **93.7 %** |
| 2 | `concrete_floor_nor_gl_4k.jpg` (normal) | 4096×4096 — 22.370.544 B (≈ 21.3 MB) | 1024×1024 — 1.399.024 B (≈ 1.33 MB) | **93.7 %** |
| 3 | `concrete_floor_arm_4k.jpg` (metallic/roughness) | 4096×4096 — 11.185.720 B (≈ 10.7 MB) | 1024×1024 — 699.960 B (≈ 684 KB) | **93.7 %** |
| 4 | `colormap.png` (palette Kenney) | 512×512 — 175.672 B (≈ 172 KB) | 256×256 — 44.600 B (≈ 44 KB) | **74.6 %** |
| | **Total tekstur** | **44.917.656 B (≈ 42.8 MB)** | **2.843.544 B (≈ 2.7 MB)** | **≈ 93.7 % (hemat ≈ 40.1 MB)** |

Optimasi tambahan (non-tekstur):

| Optimasi | Sebelum | Sesudah | Alasan |
|---|---|---|---|
| Audio 3D `impactMetal_heavy_004.ogg` | Stereo 44.1 kHz | **Mono** (`forceToMono`), Vorbis q0.7, Decompress On Load | Suara posisi 3D tidak butuh stereo; menghemat ±50 % PCM saat dimuat |
| `FX_MachineSpark` Particle System | Emission 20/detik, Max Particles 50 | Emission **10/detik**, Max Particles **25** | Mengurangi beban simulasi partikel hingga 50 % |
| Material Kenney | Tiap objek/material terpisah | **Satu** `MAT_Kenney_Colormap` dipakai bersama oleh 3 model + 3 instance prefab + objek grab | Mengurangi jumlah material & draw call |
| Collider prop baru | MeshCollider (mahal) | **BoxCollider** (primitif) | Collider lebih murah untuk objek kecil yang dapat di-grab |

> Catatan: nilai "sebelum" adalah kondisi sumber 4K asli (sesuai file di disk),
> bukan kondisi setelah diimpor ulang. Angka "sesudah" adalah hasil impor final
> yang dipakai scene.

---

## 5. Hierarki & Penamaan

Root baru di scene:

```
SCREEN_3DLocalVideo           (root, layar video 3D)
SHOWCASE_IndustrialMedia      (root, area pameran)
├── PAD_ConcreteFloor_4K
├── MDL_Kenney_Conveyor
├── MDL_Kenney_Machine
├── MDL_Kenney_RobotArm
├── PREF_Cog_Spin_01
├── PREF_Cog_Spin_02
├── PREF_Cog_Spin_03
├── PROP_Grab_Cog
├── AUDIO_3D_Mechanical
└── LGT_Showcase
```

Konvensi penamaan yang dipakai konsisten dengan isi proyek:

| Prefiks | Arti |
|---|---|
| `MAT_` | Material |
| `MDL_` | Model / mesh |
| `PREF_` | Prefab |
| `PROP_` | Objek interaktif (grab) |
| `ANM_` | Animation Clip |
| `CTRL_` | Animator Controller |
| `RT_` | Render Texture |
| `FX_` | Efek / Particle System |
| `AUDIO_` | Sumber audio |
| `LGT_` | Lampu |
| `SCREEN_` | Layar video |

Tidak ada lagi objek bernama generik seperti `Plane` untuk layar; sudah
di-rename menjadi `SCREEN_3DLocalVideo`.

---

## 6. Cara Mendemonstrasikan

1. Buka `Assets/00_Scenes/SCN_IndustrialMedia.unity`.
2. Tekan **Play**. Rig aktif adalah `XR Origin (XR Rig)` dengan
   `XR Interaction Simulator` (kontrol keyboard/mouse di Game view).
3. **Model eksternal & prefab berulang** — lihat area `SHOWCASE_IndustrialMedia`
   di tengah ruang Produksi: conveyor, mesin, robot arm, dan 3 roda gigi
   (`PREF_Cog_Spin_01..03`) yang berputar.
4. **Material bertekstur** — lantai pameran memakai beton 4K dengan normal map;
   model Kenney memakai palette `colormap.png`.
5. **Audio 3D** — dekatkan/jauhkan kamera dari `AUDIO_3D_Mechanical`; volume
   mengecil sesuai jarak (rolloff Logarithmic).
6. **Video 3D lokal** — arahkan pandangan ke `SCREEN_3DLocalVideo`; video
   berputar otomatis dari file `.mp4` lokal (tidak butuh internet).
7. **Grab** — arahkan ray interaktor ke `PROP_Grab_Cog`, tahan tombol grab,
   lalu lempar/lepaskan.
8. **Teleport** — gunakan ray teleport ke lantai `AREA1`–`AREA11`.
9. **Particle System** — percikan pada `FX_MachineSpark` di area mesin.
10. **Animasi** — roda gigi berputar karena `ANM_Cog_Spin` + `CTRL_Cog_Spin`
    pada prefab.

---

## 7. Catatan Teknis

- Scene dibangun ulang secara idempoten oleh
  `Assets/Editor/LatihanM09Builder.cs` (menu batchmode
  `-executeMethod LatihanM09Builder.Build`).
- Video memakai `RenderTexture` `RT_IndustrialVideo` (1280×720) yang di-bind ke
  `MAT_VideoScreen`, sehingga tampil di permukaan layar 3D — bukan hanya
  overlay UI.
- Animator roda gigi memakai curve `localEulerAnglesRaw.y` 0→360° dengan
  `loopTime = true`.
- `measurements.json` dihasilkan ulang setiap kali builder dijalankan sehingga
  tabel optimasi selalu sinkron dengan kondisi impor terakhir.
