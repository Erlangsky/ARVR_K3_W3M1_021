# Latihan MDL_ARVR_M09 — Scene `SCN_IndustrialMedia`

Dokumen ini merangkum pemenuhan seluruh kriteria Latihan Modul ARVR M09 pada
scene **`Assets/00_Scenes/SCN_IndustrialMedia.unity`**, termasuk sumber aset,
lisensi, tabel optimasi terukur, dan cara mendemonstrasikannya.

---

## 1. Ringkasan

Pekerjaan dilakukan pada scene `SCN_IndustrialMedia` dengan menambahkan **pulau
demonstrasi terpisah** dari gedung pabrik. Area pameran **`SHOWCASE_IndustrialMedia`**
berada di world `(50, 1, 16)`, sedangkan **`START_POINT`** berada di dek sendiri
world `(62, 1, 16)` - terpisah sekitar 4 m dari tepi pulau demo, sehingga
perjalanan "titik awal -> teleport -> area demonstrasi" terasa nyata. Isi pulau:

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
└── 09_Docs/M09/README_LATIHAN_M09.md  + measurements.json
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
diimpor, dan disimpan di `Assets/09_Docs/M09/measurements.json`.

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

Area demonstrasi kini menjadi **root tersendiri** (`DEMO_LATIHAN_M09`), terpisah
dari `ENVIRONMENT` milik pabrik:

```
DEMO_LATIHAN_M09                     (root terpisah, world origin)
+-- AREA_DEMONSTRASI                 (pulau demo di world 50, 1, 16)
|   +-- SHOWCASE_IndustrialMedia
|   |   +-- GROUP_Structure
|   |   |   +-- PAD_ConcreteFloor_4K       (12 x 9 m, TeleportationArea)
|   |   +-- GROUP_Models
|   |   |   +-- MDL_Kenney_Conveyor
|   |   |   +-- MDL_Kenney_Machine
|   |   |   +-- MDL_Kenney_RobotArm
|   |   |   +-- PREF_Cog_Spin_01
|   |   |   +-- PREF_Cog_Spin_02
|   |   |   +-- PREF_Cog_Spin_03
|   |   +-- GROUP_TextureDisplay           (galeri, 4.6 m di barat panggung)
|   |   |   +-- PANEL_TextureBackdrop
|   |   |   +-- POST_TextureBackdrop_L / _R
|   |   |   +-- BOARD_ConcreteBase
|   |   |   +-- BOARD_ConcreteNormal
|   |   |   +-- BOARD_KenneyColormap
|   |   |   +-- LBL_TextureTitle / LBL_ConcreteBase / LBL_ConcreteNormal / LBL_KenneyColormap
|   |   +-- GROUP_Interactables
|   |   |   +-- PROP_Grab_Cog
|   |   +-- GROUP_Audio
|   |   |   +-- AUDIO_3D_Mechanical
|   |   +-- GROUP_Lighting
|   |   |   +-- LGT_Showcase
|   |   +-- GROUP_Video
|   |       +-- SCREEN_3DLocalVideo
|   +-- SIGN_AreaDemonstrasi
|   +-- TELEPORT_DemoAnchor
+-- START_POINT                       (dek start terpisah di world 62, 1, 16)
    +-- PAD_StartPlatform             (dek beton 4 x 4 m + TeleportationArea)
    +-- PAD_StartPoint
    +-- SIGN_StartPoint
    +-- TELEPORT_StartAnchor
```

Jarak tepi pulau demo (x = 56) ke dek start (x = 60) adalah 4 m, sehingga
keduanya terpisah dan pemain benar-benar melakukan teleport antar-area.
Di dalam pulau demo, panggung model dan galeri texture juga dipisahkan
(galeri 4.6 m di sisi barat panggung) dengan jarak antar papan 1.5 m agar
label tidak saling menimpa.

`PAD_ConcreteFloor_4K`, `PAD_StartPlatform`, `PAD_StartPoint`, dan lantai
`AREA1`-`AREA11` memakai komponen `TeleportationArea`. `TELEPORT_DemoAnchor`
dan `TELEPORT_StartAnchor` adalah prefab *Teleport Anchor* bawaan XR
Interaction Toolkit, sehingga pemain dapat berpindah titik awal <-> area
demonstrasi.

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
| `GROUP_` | Grup pengelompokan hierarki |
| `AREA_` / `SIGN_` / `PAD_` / `BOARD_` / `LBL_` | Penanda area, papan, alas, panel texture, label |

Tidak ada lagi objek bernama generik seperti `Plane` atau `Cube` untuk objek
pameran; semuanya sudah diberi nama sesuai fungsi.

---

## 6. Cara Mendemonstrasikan

1. Buka `Assets/00_Scenes/SCN_IndustrialMedia.unity` lalu tekan **Play**.
   Rig aktif adalah `XR Origin (XR Rig)` dengan `XR Interaction Simulator`
   (kontrol keyboard/mouse di Game view).
2. **Titik awal** - pemain spawn di `START_POINT` (world 62, 1, 16) di atas
   `PAD_StartPlatform`, menghadap pulau demonstrasi. Antara dek start dan pulau
   demo terdapat celah +-4 m, jadi keduanya benar-benar terpisah.
3. **Teleport ke area demonstrasi** - arahkan ray teleport ke lantai beton
   `PAD_ConcreteFloor_4K` atau ke `TELEPORT_DemoAnchor`, lalu tekan tombol
   teleport. Anchor berada di depan panggung dan otomatis menghadap ke model.
4. **Tunjukkan model 3D** - sorot `MDL_Kenney_Conveyor`, `MDL_Kenney_Machine`,
   `MDL_Kenney_RobotArm`, dan tiga roda gigi `PREF_Cog_Spin_01..03` yang
   berputar (animasi `ANM_Cog_Spin` + `CTRL_Cog_Spin`).
5. **Tunjukkan texture** - berjalan/teleport ke galeri texture yang terpisah
   4.6 m di sisi barat panggung model: papan `BOARD_ConcreteBase` (base color
   4K), `BOARD_ConcreteNormal` (normal map), dan `BOARD_KenneyColormap`
   (palette Kenney), lengkap dengan label berukuran proporsional.
6. **Audio 3D** - dekatkan/jauhkan kamera dari `AUDIO_3D_Mechanical`; volume
   mengecil sesuai jarak (rolloff Logarithmic).
7. **Video 3D lokal** - arahkan pandangan ke `SCREEN_3DLocalVideo`; video
   berputar otomatis dari file `.mp4` lokal (tidak butuh internet).
8. **Grab** - arahkan ray interaktor ke `PROP_Grab_Cog`, tahan tombol grab,
   lalu lempar/lepaskan.
9. **Particle System** - percikan pada `FX_MachineSpark` di area mesin.
10. **Kembali ke titik awal** - gunakan `TELEPORT_StartAnchor` yang berada di
    `START_POINT` untuk kembali ke posisi awal.

---

## 7. Catatan Teknis

- Area demonstrasi (`AREA_DEMONSTRASI`, `START_POINT`, papan texture, gapura,
  teleport anchor) dibangun oleh `Assets/Editor/M09DemoArea.cs`
  (menu `Tools > M09 > Build Demo Area`).
- Perapian hierarki dilakukan oleh `Assets/Editor/M09TidyHierarchy.cs`
  (menu `Tools > M09 > Tidy Scene Hierarchy`).
- Pemisahan pulau demo dari gedung pabrik (pindah ke world `(50, 1, 16)`),
  pemindahan `START_POINT`/XR Origin ke dek terpisah `(62, 1, 16)`, serta
  pemisahan galeri texture dari panggung model dilakukan oleh
  `Assets/Editor/M09SeparateDemo.cs` (menu `Tools > M09 > Separate Demo Area`).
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


---

## 8. Laporan PDF

Draft laporan tersedia di `Assets/09_Docs/M09/LAPORAN_LATIHAN_M09.pdf` (dibuat
otomatis, 4 halaman). Laporan berisi identitas, screenshot pengujian, tabel
optimasi before/after, sumber aset & lisensi, serta ringkasan kriteria.

- Generator: `Tools/laporan/build_report.py` (jalankan
  `Tools/laporan/Build Laporan PDF.bat`).
- Identitas: isi `Tools/laporan/identity.json` (`nama`, `nim`, `kelas`).
- Screenshot: simpan ke `Assets/09_Docs/M09/Screenshots/` dengan nama
  `01_particle.jpg`, `02_teleport.jpg`, `03_texture.jpg`, `04_model.jpg`,
  `05_grab.jpg` (caption bisa diubah lewat `captions.json`), lalu build
  ulang.
