# 09_Docs — Dokumentasi Latihan

Satu folder per modul. Semua dokumen, data pengukuran, dan screenshot untuk
modul tertentu berada di dalam folder modulnya.

```
Assets/09_Docs/
├── README.md                 ← indeks ini
├── M09/
│   ├── LAPORAN_LATIHAN_M09.pdf
│   ├── README_LATIHAN_M09.md
│   ├── measurements.json     ← data mentah pengukuran M09
│   └── Screenshots/          ← 01_particle … 05_grab + README_FOTO.md
└── M10/
    ├── LAPORAN_LATIHAN_M10.pdf   ← laporan final (hasil Word)
    ├── LAPORAN_LATIHAN_M10.docx  ← sumber Word laporan
    ├── README_LATIHAN_M10.md     ← dokumentasi teknis + batas validasi
    ├── m10_build_info.json       ← hasil langkah build
    ├── m10_capture_config.json   ← konfigurasi capture
    ├── m10_metrics.json          ← data mentah pengukuran L1/L2
    └── Screenshots/              ← L1/L2 + varian *_stats.png
```

## Catatan

- `LAPORAN_LATIHAN_M10.pdf` dan `.docx` adalah laporan final milik mahasiswa.
  Skrip laporan otomatis tidak menimpanya; draft dibuat di
  `Tools/laporan/build/` (diabaikan git).
- `m10_capture_done.flag` hanya muncul sementara saat proses capture berjalan.
- Jangan memindahkan berkas dari folder ini tanpa memperbarui path di
  `Assets/01_Scripts/M10_StatsCapture.cs` dan `Assets/Editor/LatihanM10Builder.cs`.
