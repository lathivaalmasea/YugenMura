# Yūgen Mura — Japanese Village VR Experience

**Pengalaman Realitas Virtual interaktif desa Jepang berbasis Unity 6 dengan lingkungan, arsitektur, vegetasi, dan dekorasi prosedural.**

![Unity](https://img.shields.io/badge/Unity-6000.5.10f1-000000?logo=unity&logoColor=white) ![URP](https://img.shields.io/badge/URP-17.5.0-222C37) ![XRI](https://img.shields.io/badge/XR%20Interaction%20Toolkit-3.3.2-1C1C1C) ![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Android-3A5473) ![Type](https://img.shields.io/badge/Project-Academic%20Portfolio-3A5473)

> **Status:** Proyek individu mata kuliah *Realitas Virtual dan Augmentasi* oleh **Lathiva Safina Almasea**. Seluruh fitur utama—menu utama, eksplorasi desa, teleportasi *ray*, interaksi objek, pergantian waktu, *Photo Mode*, dan *scene* demo XR—telah tersedia. Simulasi XR saat ini berjalan menggunakan **XR Interaction Simulator** di Unity Editor; belum tersedia *build* Cardboard maupun verifikasi pada headset VR fisik, dan pengukuran performa pada perangkat Android memerlukan pengujian lanjutan.

## Tampilan Aplikasi

### Main Menu

<p align="center">
  <img src="Documentation/Screenshots/01_MainMenu.png" alt="Main Menu Yūgen Mura" width="700" />
</p>

| Sakura Garden | Traditional House Interior |
| :---: | :---: |
| ![Sakura Garden](Documentation/Screenshots/07_SakuraGarden.png) | ![Traditional House Interior](Documentation/Screenshots/06_TraditionalHouseInterior.png) |

| Fuji Viewpoint | Teleportation Ray |
| :---: | :---: |
| ![Fuji Viewpoint](Documentation/Screenshots/09_FujiViewpoint.png) | ![Teleportation Ray](Documentation/Screenshots/11_TeleportationRay.png) |

<details>
<summary><b>Lihat tampilan simulasi XR (XR Interaction Simulator)</b></summary>

<br>

<p align="center">
  <img src="Documentation/Screenshots/20_XRSimulation.png" alt="Simulasi XR Yūgen Mura" width="720" />
</p>

</details>

## Tentang Proyek

**Yūgen Mura** menghadirkan eksplorasi desa Jepang di atas *Unity Terrain* berukuran **220 × 220 m** dengan empat *Terrain Layer*. Gunung Fuji, arsitektur tradisional, vegetasi, material, shader air, serta dekorasi lingkungan dibangun secara prosedural. Mode desktop Windows dan Android memakai `Character Controller`, gravitasi, serta *collision*, sedangkan menu **Destinasi** menghubungkan **tujuh area** termasuk *Traditional House* dan *Red Bridge*.

**Teknologi utama:** **Unity 6000.5.10f1**, **C#**, **URP 17.5.0**, **Input System 1.20.0**, **XR Interaction Toolkit 3.3.2**, **XR Plug-in Management 4.5.4**, dan **OpenXR 1.17.1**.

## Kontrol

| Tindakan | Windows | Android |
| --- | --- | --- |
| Bergerak | `WASD`, `Shift` untuk lebih cepat | Joystick sisi kiri |
| Melihat | Mouse | Geser sisi kanan |
| Teleportasi *ray* | `T` untuk bidik, klik kiri untuk pindah | Bidik, arahkan, lalu ketuk **Pindah** |
| Interaksi | `E` saat *prompt* muncul | Tombol **Interaksi** |
| Destinasi | `M` atau `Tab` untuk klik HUD | **Destinasi** |
| Waktu | `Y` atau `Tab` untuk klik HUD | **Waktu** |
| Jeda | `Esc` | **Jeda** |
| *Photo Mode* | `F12` atau menu jeda | Menu jeda |

Pada menu Windows, gunakan tombol panah atau `Tab` untuk berpindah fokus dan `Enter` untuk memilih. Saat eksplorasi, `Tab` membuka atau mengunci kembali kursor.

Arahkan teleportasi ke jalan batu untuk memeriksa indikator lingkaran *turquoise* (tujuan aman); atap, dinding, dan air ditolak secara otomatis. *Photo Mode* menyimpan hasil PNG ke `Application.persistentDataPath` (di PC, tekan `F12` lalu pilih **Ambil Foto**).

## Membuka Proyek & Demo XR

1. Buka folder proyek lewat Unity Hub menggunakan **Unity 6000.5.10f1**. Pasang modul *Android Build Support* (beserta Android SDK & NDK Tools, OpenJDK) dan *Windows Build Support* sesuai target.
2. Pilih menu **Yugen Mura → Open Main Menu**, lalu tekan **Play** dan pilih **Mulai Eksplorasi** (kedua *scene* berbagi *prefab* lingkungan dengan satu kamera aktif per *scene*). Gunakan **Open Exploration Scene** untuk langsung menguji permainan.
3. Pilih **Yugen Mura → Validate Project** untuk memeriksa *Terrain Collider*, tujuh tujuan, kamera, *Audio Listener*, dan referensi. Untuk membangkitkan ulang habitat prosedural, pilih **Generate Complete Project** (aset di `Assets/YugenMura/Generated` dibuat ulang oleh generator; simpan modifikasi manual pada aset terpisah).
4. Untuk mencoba alur XR, pilih **Yugen Mura → Open XR Demo**. Paket *XR Interaction Toolkit 3.3.2* memakai *XR Origin* dari *Starter Assets*, *XR Interaction Manager*, *ray* pengendali, *Teleportation Provider*, area, dan *anchor* XRI, serta **XR Interaction Simulator** untuk simulasi virtual di Editor. Gunakan **Generate XR Demo** bila perlu mengimpor ulang *rig* dan simulator resmi (impor pertama umumnya memerlukan koneksi internet).

*XR Plug-in Management* menyediakan loader **OpenXR** untuk *build* XR Windows opsional (**Build Windows XR**). APK handheld tidak memuat tombol Cardboard.

## Build & Dokumentasi

- **Build Android APK:** Menghasilkan `Builds/Android/YugenMura.apk` (IL2CPP ARM64, min API 26, OpenGL ES 3, *landscape*, tanda tangan *debug* Unity untuk instalasi lokal).
- **Build Windows:** Menghasilkan `Builds/Windows/YugenMura.exe` (jalankan bersama folder *Data*, `UnityPlayer.dll`, dan file pendukungnya).
- **Capture Preview Screenshots:** Merender kamera *scene* ke `Documentation/Screenshots` (snapshot menu dan skenario QA diambil dari *player* Windows dengan argumen `-yugen-preview "<folder output>"`).

Target 30 FPS pada profil *Low* dan 60 FPS pada profil kualitas lain merupakan target konfigurasi; performa aktual pada perangkat Android masih memerlukan pengukuran langsung.

## Struktur Proyek

| Path | Isi |
| --- | --- |
| `Assets/YugenMura/` | Aset utama (`Art/`, `Editor/`, `Generated/`, `Scenes/`, `Scripts/`, `Settings/`). |
| `Assets/` *(lainnya)* | Konfigurasi `XR/`, `XRI/`, `Samples/`, `Settings/`, `Scenes/`, `Plugins/`, dan `TutorialInfo/`. |
| `Packages/` | `manifest.json` dan `packages-lock.json` dependensi paket Unity resmi. |
| `ProjectSettings/` | Konfigurasi proyek Unity `6000.5.10f1`, input, URP, dan XR/OpenXR. |
| `Documentation/` | Tangkapan layar aplikasi (`Screenshots/`), perbandingan visual, dan laporan pengujian (`Testing/`). |
| `ThirdPartyAssets.md` | Daftar sumber serta lisensi aset pihak ketiga dan referensi *art direction*. |

## Dokumentasi Terkait

- [Laporan pengujian (`Test_Report.md`)](Documentation/Testing/Test_Report.md)
- [Sumber dan lisensi aset pihak ketiga (`ThirdPartyAssets.md`)](ThirdPartyAssets.md) — mencakup lisensi SIL Open Font License 1.1 untuk *Cormorant Garamond* dan *Manrope / Village Sans* di `Assets/YugenMura/Art/` serta pemberitahuan paket bawaan Unity XR Interaction Toolkit.