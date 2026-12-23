# Latar Belakang Sawah — Import dari Blender ke Unity

Asset berasal dari:
`C:\TUGAS-TUGAS\TUGAS SEMESTER 5\tugas\Asset\Latar Belakang\Latar Background fiks - backup 2026-11-03 sebelum populasi.blend` (Blender 5.2).

File `.blend` **tidak diubah** sama sekali. Konversi dilakukan lewat export FBX
(Blender headless) lalu diimpor ke Unity 2021.3 (Built-in Render Pipeline).

> Versi ini menggantikan import sebelumnya (`Latar Background fiks.blend`).
> Isinya: environment sawah + **20 rumah kampung** (Grup 1–4) + langit/awan.
> **Tidak ada hewan, orangan, atau pekerja** — memang belum ada di file backup ini.
>
> **Update 24 Nov:** padi di `.blend` sudah diperbaiki (rumpun 3D + batang, menggantikan
> `Padi_Tegak`). Semua mesh lain diekspor ulang identik. Lihat bagian **Padi 3D**.

## Struktur folder

```
Assets/LatarBelakang/
├─ Models/                 ENV_ModulSawah.fbx, POP_RumahKampung.fbx, SKY_Awan.fbx
│  └─ Materials/           material hasil import (di-remap ke shader Standard)
├─ Textures/               26 tekstur PNG (hasil ekstrak dari packed .blend)
├─ Materials/              Sky_LatarBelakang.mat (skybox gradient)
├─ Prefabs/                ENV_ModulSawah, POP_RumahKampung, SKY_Awan
├─ Scripts/                CloudDrift.cs, WaterUVScroll.cs
├─ Shaders/                SkyGradient.shader, VertexColorLit.shader (padi 3D)
├─ Data/sceneinfo.json     dump material + transform kamera/matahari dari Blender
└─ Editor/                 LatarBelakangSetup.cs, Padi3DSetup.cs, ...
```

## Menu Editor

`Tools > Latar Belakang`

1. **Import Model & Material** — set import setting, patch material dari data Blender, buat skybox.
2. **Pasang Di Scene** — buat prefab, pasang ke scene aktif, static batching, atur kamera/cahaya/langit.
3. **Screenshot Preview** — render 4 sudut ke `<project>/../opencode-lb-shots/`.
4. **Pasang Collision & Play Area** — collision mesh tanah, safety net, pagar batas, trigger air, spawn point.
5. **Verifikasi Collision** — raycast grid 2.288 titik, log cakupan tanah.
6. **Buat Player VR** — prefab + rig pemain VR/desktop.
7. **Pasang Aset Tambahan** — petani, kerbau, ayam, orangan.
9. **Snap Aset Tambahan ke Tanah** — menempelkan ulang aktor ke permukaan tanah.
10. **Pasang Elang di Langit** — import `BUR_Elang`, buat prefab, pasang 12 elang yang berputar di langit.
11. **Pasang Hiasan Perumahan** — pagar, jemuran, warung, jerami, bangku, meja, pot, lampu, bendera, gerobak, plus ayam & pekerja.
12. **Pasang Traktor** — import FBX traktor, prefab, Animator, dan cangkul POV.
13. **Setup Area Beras** - satu zona per petak sawah (±86 zona, ring + icon) + HUD KARUNG.
14. **Pasang Main Menu** — overlay menu utama + panduan stik dan kamera VR.
15. **Pasang NPC Padi Minahasa** — NPC Pak Tani + balon dialog dan naskah dubbing.
16. **Material Padi 3D** — rapikan hasil ekspor ulang padi: shader vertex color, tekstur alas sawah, cast shadow/static batching off.

Tambahan: **Test Lighting** (uji variasi pencahayaan) dan **Diagnostik Object** (log object paling besar).

Aman dijalankan ulang: root `LatarBelakang` lama akan diganti.
Menu 1 sekarang juga memanggil menu 16, jadi padi 3D tetap benar setelah ekspor ulang.

## Isi scene

| Prefab | Isi | Object |
|---|---|---|
| `ENV_ModulSawah` | lahan, padi, air, 7 jalur, air terjun, aliran sungai | 323 |
| `POP_RumahKampung` | 20 rumah (Grup 1–4) + jalan tiap grup | 20 |
| `SKY_Awan` | 8 awan (CloudDrift) | 8 |

ENV ±**626k triangle** (padi 3D ±530k), total scene + karakter/rumah ±**700k triangle**,
54 material, skala **1 unit = 1 meter** (sama dengan Blender).

## Padi 3D

Padi di file `.blend` dibangun ulang (bukan lagi sistem kartu):

| Objek | Tri | Material | Catatan |
|---|---|---|---|
| `Padi_Hamparan` | 340 | `M_Padi_Tanah_Baked` | alas/pemukaan petak, diberi UV planar + tekstur bake aerial |
| `Padi_Rumpun_3D` | 303.779 | `M_Padi_Daun_3D`, `M_Padi_Bulir_3D` | rumpun + malai, **vertex color** |
| `Padi_Batang_3D` | 226.296 | `M_Padi_Batang_3D` | batang & rumput pendek, **vertex color** |

`Padi_Baris` dan `Padi_Rumpun` di file Blender masih di-*hide* (prototipe) dan **tidak**
diekspor. `Padi_Tegak` (kartu, 141k tri) dihapus dari scene bersama material lamanya
(`M_Padi_A..D`, `M_Padi_Tegak_1..4`).

**Ekspor ulang** (Blender headless, `.blend` tidak diubah):

```
blender -b "<blend>" --python "Asset\Latar Belakang\scripts\export_env_fbx.py" \
        -- --out "<...>/ENV_ModulSawah.fbx" --colors SRGB \
           --uv-source "Asset\Latar Belakang\Latar Background_padi3D (2).blend"
blender -b "<blend>" --python "Asset\Latar Belakang\scripts\update_sceneinfo_padi.py" \
        -- --json "<...>/Assets/LatarBelakang/Data/sceneinfo.json"
```

Script ekspor hanya mengambil 6 koleksi environment (`01_Lahan`, `02_Padi` yang
tampil, `03_Air`, `04_Jalur`, `AIR_TERJUN`, `ALIRAN_SUNGAI`) dengan setting yang
sudah divalidasi: 321 mesh non-padi identik dengan import sebelumnya (tri, bounds,
material). `Padi_Hamparan` di file target sudah kehilangan UV, jadi UV-nya diambil
dari file aset `Latar Background_padi3D (2).blend` (`--uv-source`); sudah dicek
selisihnya **0.0** dengan proyeksi atas planar (U dari X, V dari Y pada bounding box),
jadi `T_Tanah_Baked.png` (bake tampak atas petak sawah) tampil pas di Unity.

**Catatan teknis padi:**

- Material padi memakai *vertex color* sebagai Base Color. Shader Standard Unity
  mengabaikan vertex color, jadi dipakai `LatarBelakang/VertexColorLit` (Standard +
  vertex color, double-sided).
- Vertex color dari FBX masuk ke Unity **dalam sRGB**, jadi shader mengonversinya
  dengan `GammaToLinearSpace`. Ada properti `_VertexColorGamma` (default 1) untuk
  koreksi halus.
- Material alas tidak lagi membawa tekstur di FBX (kalau ikut, Unity menamai
  materialnya `tanah_bake2`); teksturnya dipasang lewat menu 16.
- `Padi_Rumpun_3D` + `Padi_Batang_3D`: cast shadow **off** dan **BatchingStatic off**
  (mesh 530k tri tidak untung di-static-batch, hanya menduplikasi vertex di memori).
- Collision (`COL_Padi_Hamparan`) dan `RiceAreaSetup` memakai `ENV_ModulSawah/Padi_Hamparan`
  yang geometrinya tidak berubah, jadi zona panen tetap valid.


## Elang di Langit

Aset `BUR_Elang` diimpor dari `...\tugas\Asset\BUR_Elang` (FBX + atlas 512).
FBX tidak berisi animation clip, jadi gerak dibuat prosedural oleh `ElangFlight.cs`:

- Orbit melingkar dengan radius, ketinggian, kecepatan, arah putar, dan fase acak.
- Sayap mengepak lewat rotasi bone `wing_L/R_humerus`, `forearm`, dan `hand`.
- Badan miring (bank) saat berputar dan naik-turun halus.
- 12 elang diskalakan **2×** (wingspan ±2,5 m) di root `Elang_Langit`.
- Bone yang dipakai: `wing_L_humerus`, `wing_R_humerus`, `wing_L_forearm`,
  `wing_R_forearm`, `wing_L_hand`, `wing_R_hand`.

Menu **10. Pasang Elang di Langit** mengimpor FBX, membuat material
`M_Elang_Atlas_Unity`, prefab `BUR_Elang.prefab`, lalu memasang 12 elang.
`AutoSetupElangHiasan` menjalankan pemasangan ini **sekali otomatis** setelah
compile; menu 10 tetap bisa dipakai untuk memasang ulang.

Kalau arah kepakan terlihat terbalik (satu sayap naik, satu turun), centang
`Mirror Flap` pada komponen `ElangFlight`.

## Hiasan Perumahan

Menu **11. Pasang Hiasan Perumahan** menaruh properti di halaman 20 rumah
`Rumah_01..20` di bawah `POP_RumahKampung`, dalam root scene `Hiasan_Perumahan`:

- pagar kayu, bangku, meja, pot tanaman,
- jemuran dengan kain merah/biru/kuning,
- tumpukan jerami, karung, tumpukan kayu bakar,
- lampu hias, bendera, gerobak,
- 3 warung kecil di area kampung,
- 8 ayam dan 5 pekerja tambahan.

Semua properti dibuat dari primitive low-poly, berbagi material `M_Hiasan_*`,
tanpa collider, static batching, dan shadow dimatikan untuk objek kecil.
Menu bisa dijalankan ulang; root `Hiasan_Perumahan` lama akan diganti.
Pemasangan pertama juga dijalankan otomatis oleh `AutoSetupElangHiasan`
setelah compile.

## Guncangan Kamera

`DesktopPlayerFallback` dan `VRPlayerLocomotion` menggeser `CameraOffset`
memakai Perlin noise saat **sprint + bergerak + menyentuh tanah**:

- desktop: amplitudo ±0,035 m,
- VR: ±0,014 m (sangat halus),
- frekuensi ±10–11 Hz, blend 6–8×,
- bisa dimatikan lewat `enableRunShake` di Inspector.

## Catatan konversi

- **Kubah langit 6000 m tidak diimpor** (sesuai kesepakatan). Diganti skybox
  `LatarBelakang/SkyGradient` memakai tekstur `T_Langit_Gradient_512`.
- **Animasi**: awan dianimasikan dengan `CloudDrift` (lebih hemat daripada Animator
  dan tidak butuh animation clip). Material air/foam memakai `WaterUVScroll`
  karena animasi node shader Blender tidak ikut ke Unity.
- **Kerbau tidak ada**: satu-satunya instance di `06_Hewan` memakai linked library
  `D:\KULIAH\...\KRB_Kerbau.blend` yang sudah tidak ada, jadi dilewati.
- Mesh ber-armature (kalau ada) di-bake ke **rest pose**, karena deformasi armature
  di luar file aslinya rusak. Vertex liar (spike) juga dibuang saat export.
- Material bertekstur diberi nama sesuai file tekstur oleh Unity
  (`Atlas_Rumah_01`, `T_Foam_BaseColor`, dst.) — script import memetakannya balik
  ke data material Blender.
- **Padi 3D**: material padi memakai vertex color, bukan tekstur. `sceneinfo.json`
  sekarang menandai material itu dengan `vertexColors: true` supaya menu 1 tidak
  me-remap-nya ke shader Standard. Tekstur alas sawah (`T_Tanah_Baked`) dipasang
  oleh menu 16, bukan dari FBX.

## Collision & Play Area (siap untuk karakter)

Dibuat lewat menu **`Tools > Latar Belakang > 4. Pasang Collision & Play Area`**.

| Objek | Isi | Layer |
|---|---|---|
| `LatarBelakang/Collision/COL_Terrain` | MeshCollider dari `Models/COL_Terrain.fbx` — 11.120 vert / **14.941 tri**, di-bake dari geometri tanah saja (tanpa tanaman, atap, pohon) | Ground |
| `SafetyNet` | BoxCollider besar di `y = -60` | Barrier |
| `Boundary_N/S/E/W` | 4 dinding tak terlihat di tepi area (x ±512, z ±436) | Barrier |
| `Water_AS_Water`, `Water_AT_Water_Tier_01..03`, `Water_AT_Water_Upper` | BoxCollider **isTrigger** + `WaterVolume` | Water |

Layer baru: **8 = Ground, 9 = Water, 10 = Barrier**.
`Boundary_W`/`Boundary_E` berada di x = −512 / +520, `Boundary_S`/`Boundary_N` di z = −436 / +440.

**Hasil verifikasi (menu 5):** raycast grid 2.288 titik → **2.288/2.288 (100%) ada tanah**, tinggi permukaan y −3,2 s/d 72,7.
Uji fisik: capsule Rigidbody dijatuhkan dari y = 60 → berhenti di y = 15,1 (tanah 14,1 + radius); sphere di luar area berhenti di `SafetyNet` y = −57,5.

**Script bantuan** (`Assets/LatarBelakang/Scripts`):
- `GroundCheck.cs` — `IsGrounded`, `GroundNormal`, `SnapToGround()` untuk spawn.
- `WaterVolume.cs` — event `WaterStateChanged(collider, masukAir)`.
- `FallRespawn.cs` — kalau karakter < `killY` (−40), kembalikan ke `SpawnPoint`.

`SpawnPoint` dibuat otomatis di (0, 14.12, −140) — di jalan depan kampung.

> Catatan: permukaan air `Sawah_Air_Petak` (saluran tipis antar petak) tidak dijadikan trigger karena mesh-nya menutupi seluruh petak sehingga bounds-nya terlalu besar; hanya badan air sungai & air terjun yang punya volume air.

## Optimasi VR yang sudah dipasang

- Static batching (`BatchingStatic`) untuk environment & rumah.
  **Padi 3D tidak** di-static-batch (±530k tri: hanya menduplikasi vertex di memori).
- Shadow casting dimatikan untuk objek kecil (<4 m environment) — 262 renderer,
  plus seluruh objek padi 3D.
- `Read/Write` mesh off, mesh compression off (kualitas), atlas rumah diturunkan 2048 → 1024.
- GPU instancing aktif pada material.
- Kamera: near 0.05, far 4000, FOV 28.3° (setara lensa 50 mm sesuai `Kamera_Utama`).

## Kontrol Player (gamepad / keyboard / XR)

Semua input lewat `PlayerInputReader.cs` (satu pintu):

| Aksi | Gamepad | Keyboard (uji PC) | Controller XR |
|---|---|---|---|
| Gerak | Stick kiri | WASD / panah | Stick kiri |
| Putar badan (snap 30°) | Stick kanan | - | Stick kanan |
| Lompat | A / Cross | Space | A kanan |
| Sprint | LB / LT / L3 | Shift | Grip / Trigger kiri |
| Recenter Cardboard | Select ditahan 0,8 s | R | Menu |
| Scan QR lensa | Select + Start ditahan 1,5 s | - | - |

- `VRPlayerLocomotion` aktif kalau HMD terdeteksi; `DesktopPlayerFallback` aktif kalau tidak.
- Keduanya membaca `PlayerInputReader`, jadi gamepad tetap jalan di VR maupun mode HP biasa.
- Overlay diagnosa `InputDebugHUD` tampil di kiri atas; tekan **F1** atau **R3** untuk sembunyikan.
  Overlay juga otomatis hilang setelah 20 detik.
- `PlayerInputReader` memakai controller XR kalau ada; gamepad yang sedang digerakkan menang atas
  controller XR yang diam. Kalau tidak ada keduanya, keyboard dipakai.

## Build Android + Cardboard

1. Install **Android Build Support + SDK/NDK + OpenJDK** untuk Unity 2021.3.45f2 lewat Unity Hub.
2. Jalankan menu **`Tools > Latar Belakang > 9. Setup Android Cardboard`**.
   Menu ini mengatur XR Android ke Cardboard, landscape, API 26/35, IL2CPP, ARM64, OpenGLES3,
   menambahkan `CardboardBridge`, dan memasukkan `SampleScene` ke build.
3. `File > Build Settings` → pilih **Android** → **Switch Platform**.
4. Build APK, copy ke HP, install, lalu pairing gamepad Bluetooth.
   Atau langsung pakai menu **`Tools > Latar Belakang > 10. Build APK Android`**
   (switch platform + build ke `Builds/RTRM.apk`).
5. Saat pertama jalan, izinkan kamera kalau mau scan QR box. Kalau box tidak punya QR,
   parameter lensa default tetap dipakai.
6. Untuk recenter: tahan **Select** 0,8 detik. Untuk scan ulang QR: tahan **Select + Start** 1,5 detik.

Dependency Gradle Cardboard (`appcompat`, `play-services-vision`, `material`, `protobuf`)
disuntik otomatis oleh `AndroidGradlePostProcessor.cs` saat build Android.

> Catatan: Google Cardboard XR Plugin **v1.30.1** adalah versi terakhir yang mendukung Unity 2021.3.
> Versi 1.31+ menghapus dukungan Unity 2021.3/2022.3.

> Jika Gradle menolak `compileSdk 35` / AGP terlalu lama, turunkan **Target API Level** ke 34
> di Player Settings, atau update Gradle/AGP proyek. Dependency Cardboard tetap sama.

## Traktor, Cangkul, dan Area Beras

Aset traktor berasal dari `tugas/Asset/KTR_Traktor` (GLB + BLEND). Karena Unity 2021.3
tidak mengimpor GLB langsung, model dikonversi ke **FBX** lewat Blender 5.2 dan disimpan di
`Assets/LatarBelakang/Models/Traktor/KTR_Traktor.fbx`. Animasi yang terbawa:
`KTR_Idle`, `KTR_Drive`, `KTR_Tilling`, `KTR_Pose_Rest`.

Menu baru:

- **`12. Pasang Traktor`** — import FBX, buat material + prefab `KTR_Traktor.prefab`,
  pasang `CharacterController`, `Animator`, titik operator, prompt, dan pasang cangkul POV
  ke kamera player.

Kontrol:

| Aksi | Kontrol |
|---|---|
| Dekati traktor | Berjalan seperti biasa |
| Naik / turun traktor | **X / Square** (gamepad), **E** (keyboard), atau tombol sekunder XR |
| Gas / mundur | Stick kiri sumbu Y |
| Belok traktor | Stick kiri sumbu X |
| Lihat sekitar | Stick kanan (yaw halus) |
| Lompat traktor | A / Cross (tinggi ±3 m) |
| Cangkul POV | Muncul otomatis saat jalan kaki; disembunyikan saat naik traktor |
| Karung | Masuk zona area collect dengan traktor (+1, cooldown 10 detik) |

Prompt `X / Square : Kendarai` muncul saat player dekat traktor.

## Smooth Look, Lompat Traktor, dan Beras

- **Stick kanan** memutar pandangan secara halus (yaw) di jalan kaki maupun saat naik traktor.
  Tidak ada lagi snap 30°. Kemudi traktor hanya memakai **stick kiri X**.
- **A / Cross** saat naik traktor membuat traktor melompat setinggi **±3 m**
  (dengan cooldown, tidak bisa double jump).
- **HUD karung** di kanan atas: icon beras + jumlah `0 / 199`.
- Karung didapat dari **86 zona area collect** — satu zona untuk setiap petak sawah
  (ring + icon melayang). Zona dibuat otomatis dari pulau mesh `Sawah_Air_Petak`,
  termasuk petak air. Radius zona menyesuaikan ukuran petak (±4–9 m).
  Traktor masuk zona → **+1 karung**, lalu zona cooldown 10 detik.
- `RiceAreaVisibility` menyembunyikan ring di luar 90 m dan icon di luar 55 m
  agar draw call tetap rendah di Android/VR.
- Pemain harus keluar lalu masuk lagi untuk mendapat karung berikutnya dari zona yang sama.
- Jalan kaki tidak menambah karung; hanya saat mengendarai traktor.
- Jika mencapai 199, HUD menampilkan `PENUH` dan zona tidak menambah lagi.
- Menu editor: **`13. Setup Area Beras`** membuat satu zona per petak, ring, icon, HUD,
  dan memasang `SmoothLookController` + `RiceCollector`.

## Menu Utama & Panduan

Menu utama tampil otomatis saat `SampleScene` dimulai dengan gaya sinematik:
background **POV kamera atas** dari scene, teks rata kiri, aksen lime, dan
judul dua baris **Jelajah / Persawahan**. Pemain tidak bisa bergerak sampai
menekan **MULAI JELAJAH**.

- **MULAI JELAJAH** — menutup menu dan membuka kontrol pemain.
- **PANDUAN** — dua halaman: Stik & Tombol, lalu Kamera VR
  (head tracking, stick kanan, recenter, dan scan QR Cardboard).
- Ilustrasi panduan:
  - `Gamepad_Guide.png` — model 3D gamepad black/blue dengan badge 1–6.
  - `VRHeadset_Guide.png` — model 3D VR BOX, dipakai hanya sebagai visualisasi.
- Background: `Menu_Background.png`, render 2560×1440 POV kamera atas dari
  scene sawah. Overlay gradient gelap menjaga teks tetap terbaca.
- Aset UI: `Assets/LatarBelakang/Textures/UI/Menu/`.
- Navigasi: stick/W-S/panah, **A / Cross / Enter / Space** untuk memilih,
  **B / Backspace / Esc** untuk kembali. Tombol juga bisa diklik atau di-tap.
- Trigger viewer Cardboard bisa dipakai untuk konfirmasi.
- Setelah mulai, **Esc** membuka menu lagi dengan tombol **LANJUTKAN**.
- HUD karung, cangkul POV, dan input pemain dikunci selama menu terbuka.
- Menu editor: **`14. Pasang Main Menu`** (objek `MainMenu`).

## NPC Pak Tani & Dialog Padi Minahasa

- NPC berada di pinggir jalur sawah dekat spawn (`NPC_PadiMinahasa`).
- Mendekat → prompt `X / Square : Bicara`.
- **X / Square / E / trigger XR** untuk mulai dan lanjut halaman.
- **B / Esc** untuk menutup dialog.
- Balon percakapan world-space mengikuti NPC dan menghadap kamera, jadi terbaca di desktop dan VR.
- Selama dialog, gerak pemain dikunci; Esc tidak membuka menu utama.
- Naskah lengkap: `Assets/LatarBelakang/Dialog/Dialog_PadiMinahasa.txt`
  (10 halaman, dipisah `---`).
- Dubbing: masukkan `NPC_Padi_01.wav` … `NPC_Padi_10.wav` ke array
  `voiceClips` pada komponen `NpcDialogue`, urut sesuai halaman.
  Aktifkan `autoAdvanceWithVoice` jika ingin halaman maju otomatis setelah audio selesai.
- Menu editor: **`15. Pasang NPC Padi Minahasa`**.

## Backsound & SFX

- Musik latar: `Assets/Backsound/soundtrack/Oh Minahasa ... .mp3`, di-loop **2D**
  (`spatialBlend = 0`), volume **0.32**, fade-in **1,5 detik**.
- Objek `Backsound` memakai `BacksoundController` dan sudah berbunyi saat menu utama
  tampil. Satu scene tanpa reload, jadi musik **tidak restart** saat menu dibuka/ditutup
  atau saat masuk gameplay.
- **Ducking dialog:** `SetDucked(true)` menurunkan volume ke **40%** (0.32 → 0.128).
  `NpcDialogue` memanggilnya saat dialog mulai dan mengembalikannya saat selesai/batal.
- Objek `Audio_Ambient` memakai `AmbientSfxController` dengan **pool 4 AudioSource 3D**
  (logaritmik, doppler 0):
  - ayam `AYM_Ayam` — jeda acak 4–9 detik, volume 0.28, jarak 2–20 m;
  - kerbau `KRB_Kerbau` — `Cow_idle1/3.ogg`, volume 0.30, jarak 2–26 m;
  - elang `Elang_01..12` — volume 0.18, jarak 12–180 m (paling pelan karena jauh);
  - warga `Pekerja_*` — volume 0.22, jarak 2–18 m.
- Traktor memakai `TractorAudio`:
  - `idle.mp3` loop saat diam (tetap terdengar pelan walau tidak dikendarai),
  - `Gas.mp3` loop saat bergerak (idle berhenti),
  - `start_engine.mp3` one-shot maksimal 3 detik saat pertama kali naik,
  - 3D audio, volume 0.22/0.32/0.45, jarak 3–42 m.
- Import otomatis:
  - musik — **Streaming**, Vorbis quality 0.70, load in background, preload off, stereo;
  - SFX pendek — **Decompress On Load**, Vorbis 0.70, **Force To Mono** untuk 3D;
  - `start_engine` — **Compressed In Memory**.
- Menu editor: **`16. Pasang Backsound & SFX`** (import ulang, buat `Backsound` +
  `Audio_Ambient`, pasang `TractorAudio` di prefab `KTR_Traktor`, simpan scene).
  `AutoSetupAudio` menjalankannya sekali otomatis setelah compile.

### Verifikasi

- Play Mode: `Backsound` → `AudioSource.isPlaying = true`, `loop = true`,
  waktu berjalan (274 detik, loop), `spatialBlend = 0`.
- Hanya **satu** `AudioListener` (di `Main Camera` milik `Player_VR`).
- Musik tetap berjalan saat menu utama dibuka/ditutup (waktu audio terus maju).
- Ducking terukur: 0.320 → **0.128**, kembali ke 0.320 setelah dialog selesai.
- Ambient menemukan semua kategori aktor (ayam, kerbau, 12 elang orbit, warga);
  pool 4 AudioSource terbentuk dan SFX terpicu berkala.
- Traktor: `Audio_Idle` langsung `isPlaying`, `Audio_Gas` menunggu traktor bergerak,
  `Audio_Start` one-shot.
- Console bersih (0 error/warning) setelah setup dan saat Play Mode.
- Build Android (IL2CPP, `Builds/RTRM.apk`, development) **berhasil** —
  include audio Streaming/Vorbis ikut terbawa. Putar APK di perangkat untuk
  konfirmasi akhir pemutaran musik.


