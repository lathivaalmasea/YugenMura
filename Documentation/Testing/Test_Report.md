# Perbaikan bounds dua mesh kaki Fuji

`Eastern shoulder` dan `Western forest ridge` diregenerasi pada aset yang sama. Generator membatasi nilai sinus di sisi bawah sebelum pangkat pecahan. Pada masing-masing mesh, jumlah posisi non-finite turun dari 91 menjadi 0 dari total 1.587 vertex. Seluruh normal dan bounds tersimpan bernilai finite setelah dihitung ulang. Seluruh posisi yang sebelumnya finite, koordinat X/Z, dan indeks segitiga identik. Audit 584 aset mesh prosedural dengan 2.417.808 vertex tidak menemukan kasus lain.

Build Windows dan Play Mode XR setelah impor tidak lagi mencatat `abnormal mesh bounds`. Windows mencatat 21 uji runtime, 50 uji UI, dan 7 uji ray lulus. XR Simulator berhasil mendaftarkan perangkat virtual dan memindahkan XR Origin ke tujuh anchor. Tangkapan sebelum dan sesudah dari Fuji Viewpoint tersedia di `Documentation/Implementation_Preview`.

Build Android 1.0.0 (versionCode 3) berukuran 57.320.879 byte. APK memakai application ID `com.yugenmura.vrexploration`, sertifikat penandatanganan yang sama, ABI ARM64, IL2CPP, OpenGL ES 3, dan minimum API 26. APK revisi ini belum diuji pada perangkat fisik.

Log revisi berada di `Logs/MeshBoundsReimportFinal.log`, `Logs/MeshBoundsWindows.log`, `Logs/MeshBoundsQA.log`, `Logs/MeshBoundsXR.log`, dan `Logs/MeshBoundsAndroid.log`. Cadangan dibuat di `Backups/PreMeshBounds`. 

# Regresi Bidik dan Pindah di Android

APK sebelumnya (57,1 MB, versionCode 1) berhasil dipasang dan dijalankan pada perangkat Android dengan profil Low menurut uji pengguna. Pengguna melaporkan lag pada Bidik dan Pindah, sementara menu Destinasi berjalan lancar. ADB tidak menemukan perangkat pada pengujian revisi ini. Pengukuran frame time, input sentuh dan multitouch, serta pemasangan APK versionCode 2 di perangkat Android masih menunggu uji fisik.

Audit kode menemukan bahwa Bidik menjalankan raycast, pemeriksaan ruang tubuh pada permukaan yang memenuhi syarat, dan 40 pembaruan titik lingkaran satu per satu. Menu Destinasi hanya memvalidasi titik anchor saat dipilih. Kedua jalur memakai coroutine yang sama untuk fade, perpindahan, partikel, dan audio. Audit ini menunjukkan sumber kerja tambahan saat membidik. Kontribusinya terhadap lonjakan frame time pada perangkat Android belum diukur.

Revisi memakai ulang buffer garis, profil lingkaran, dan klip audio kedatangan. Pratinjau Android dapat memakai ulang pemeriksaan tujuan hingga 100 ms bila collider, titik, dan normal permukaan hampir sama. Konfirmasi mengambil hasil raycast dan pemeriksaan ruang baru. Ray bebas divalidasi kembali sebelum perpindahan, dan konfirmasi tambahan diabaikan selama perpindahan. Marker Unity Profiler mencakup aktivasi Bidik, raycast, ruang pendaratan, pembaruan indikator, konfirmasi, perpindahan dan efek, serta kontrol sentuh.

- **Windows** — 21 uji runtime, 50 uji UI, dan 7 uji ray tambahan lulus. Uji ray tambahan mencakup aktivasi, pembatalan, tujuan yang berubah sebelum konfirmasi, indikator tidak valid, penyaringan layer dinding dan atap, perpindahan kedua, serta konfirmasi ganda. Uji Windows tidak mencakup input pada layar sentuh fisik.
- **XR Simulator** — headset dan pengendali virtual terdaftar. Ketujuh anchor memindahkan XR Origin melalui Teleportation Provider.
- **Multitouch sintetis di Unity Play Mode** — 4 pemeriksaan lulus. Sentuhan yang bermula di area Bidik tidak mengambil alih joystick atau kamera. Dua jari dapat menggerakkan pemain dan mengarahkan kamera secara bersamaan. Lepas dan batal melepaskan kepemilikan sentuhan. Bukti di `Logs/MobileRayTouch.log`.
- **APK** — 57.158.311 byte, `com.yugenmura.vrexploration`, versionCode 2, min API 26 dan target API 36. Manifest menyatakan OpenGL ES 3.0 dan ABI ARM64. Paket berisi `libil2cpp.so` dan tanda tangan APK v2 memakai sertifikat Android Debug yang sama dengan build sebelumnya.
- **Bukti** — `Logs/MobileRayQA.log`, `Logs/MobileRayWindows.log`, `Logs/MobileRayXR.log`, dan `Logs/MobileRayAndroid.log`. Cadangan paket sebelumnya tersedia di `Backups/PreMobileRay/Submission`.

# Regresi Fuji dan HUD atas

Revisi ini mengganti mesh Fuji dengan profil kawah bertingkat, alur drainase, apron lava, dan dua mesh bukit kaki. Diameter dasar nominal berubah dari 652 menjadi 752 unit dunia. Kamera bukit dan arah hadap saat tiba diselaraskan ke puncak, sementara posisi ketujuh anchor tetap. HUD atas memakai kartu lokasi setinggi 45 unit UI dan satu bilah navigasi dengan tiga target terpisah. 

Windows final lulus **21 uji runtime dan 50 uji UI** tanpa kegagalan. Uji UI mengaktifkan rute aksi IMGUI secara otomatis. Simulator XR mendaftarkan perangkat virtual dan memindahkan XR Origin ke ketujuh tujuan. Render ditinjau di Entrance Gate, Traditional House dan Fuji Viewpoint, termasuk suasana siang, Golden Hour, serta malam. Perbandingan aktual ada di `Documentation/Fuji_HUD_Comparison.jpg`.

Log revisi ada di `Logs/FujiHudWindows.log`, `Logs/FujiHudQA.log`, `Logs/FujiHudXR.log`, dan `Logs/FujiHudAndroid.log`. Versi sebelumnya ada di `Backups/PreFujiHud`.

## Rincian cakupan dari revisi presentasi sebelumnya


Unity 6000.5.10f1 dengan scene MainMenu, YugenMura, dan YugenMuraXR. Cadangan sebelum revisi tersedia di `Backups/PrePresentation`.

| Pemeriksaan | Hasil | Bukti dan cakupan |
| --- | --- | --- |
| Kompilasi dan scene | PASS | Validasi Unity dan build Windows. Tujuh anchor, Terrain Collider, referensi skrip dan material, satu kamera, dan satu Audio Listener. |
| Regresi Windows | 21 PASS, 0 FAIL | Spawn, WASD, ray dan perpindahan posisi, penolakan tujuan yang tidak aman, tujuh anchor, interaksi shoji, lentera, lonceng dan perangkat teh, perubahan waktu, jeda dan lanjut. |
| Pemeriksaan presentasi otomatis | 50 PASS, 0 FAIL | Aksi menu dan tombol kembali, level kualitas, ketujuh kartu destinasi, pilihan waktu, pause, masuk dan keluar Photo Mode, menu utama, navigasi panel serta ukuran nama destinasi. Pengujian mengaktifkan rute aksi di IMGUI. |
| Klik Windows interaktif | PASS untuk sampel | Klik Panduan, Kembali, dan Mulai Eksplorasi pada build final berjendela 1280 × 720. Waktu dan Destinasi tercakup oleh verifikasi otomatis. |
| Prompt interaksi | PASS | Ray aktual dari depan rumah mengenai collider shoji. Frame runtime menampilkan keycap E. Hasil inspeksi perangkat teh menunjukkan judul dan deskripsi dalam baris terpisah. |
| XR Simulator | PASS | Unity Play Mode mendaftarkan headset dan pengendali virtual. Teleportation Provider memindahkan XR Origin ke tujuh anchor. |
| Dua iterasi visual | PASS | Render pertama menemukan judul destinasi terlalu lebar, ikon garis bergeser, serta teks sekunder terlalu tipis. Render rilis memakai ukuran kartu yang sudah diuji, ikon raster prosedural, dan bobot font Manrope statis. |
| Android fisik | BELUM DIUJI | ADB tidak menemukan perangkat. Profil Low tetap menjadi default Android. Input sentuh, instalasi, dan FPS pada perangkat Android belum diukur. |

Bukti gambar tersedia di `Documentation/Screenshots`. Perbandingan menu, destinasi, HUD, inspeksi, taman, dan Fuji tersedia di `Documentation/Presentation_Comparison`. Log revisi berada di `Logs/PresentationReleaseWindows.log`, `Logs/PresentationReleaseQA.log`, `Logs/PresentationXR.log`, dan `Logs/PresentationAndroid.log`.

