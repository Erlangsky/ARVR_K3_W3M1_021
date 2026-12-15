# Screenshot Pengujian - Latihan MDL_ARVR_M09

Taruh screenshot di folder ini (format **PNG** atau **JPG**), lalu jalankan
`Tools\laporan\Build Laporan PDF.bat` untuk memperbarui draft PDF di
`Tools\laporan\build\`.

## Nama file yang dipakai laporan

| Nama file | Isi yang diharapkan |
|---|---|
| `01_particle.jpg` | Pengujian **particle system**: percikan api pada mesin (`FX_MachineSpark`). |
| `02_teleport.jpg` | Pengujian **teleport**: ray teleport aktif menuju area tujuan. |
| `03_texture.jpg` | Pengujian **texture**: papan texture tampil jelas (base color, normal map, colormap). |
| `04_model.jpg` | Pengujian **model 3D**: mesin, conveyor, dan robot arm tampil di scene. |
| `05_grab.jpg` | Pengujian **grab**: interaksi controller dengan objek. |

Urutan file menentukan urutan tampil di laporan. File lain yang ada di folder
ini tetap dimasukkan sebagai dokumentasi tambahan dengan judul otomatis.

Judul/caption tiap gambar bisa diubah lewat `captions.json` di folder ini,
misalnya:

```json
{
  "01_particle.jpg": "Pengujian particle: percikan api pada mesin",
  "02_teleport.jpg": "Pengujian teleport menuju area demonstrasi"
}
```

## Cara mengambil screenshot

1. Buka `Assets/00_Scenes/SCN_IndustrialMedia.unity`, tekan **Play**.
2. Gunakan **XR Interaction Simulator** (WASD + mouse) untuk melihat area.
   Teleport ke `TELEPORT_DemoAnchor` untuk sampai ke depan panggung model.
3. Ambil screenshot dengan **Win + Shift + S** (Snipping Tool) atau tombol
   screenshot di headset, lalu simpan ke folder ini.
4. Untuk screenshot Hierarchy, hentikan Play lalu buka panel Hierarchy di
   Unity Editor dan tangkap layarnya.
5. Jalankan ulang `Build Laporan PDF.bat`.

Identitas pada halaman pertama diambil dari `Tools\laporan\identity.json`.
Isi `nama`, `nim`, dan `kelas` di file itu sebelum build final.
