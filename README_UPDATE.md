# VOID SWEEPER — Update v0.2

Isi: Main Menu, Prolog (storyboard mengetik), Tutorial di Bumi, Cerita Lanjutan, Pilih Planet (tata surya),
3 Heart, Dash (Shift). Semua aset dummy dibuat otomatis.

## Cara pasang

1. Backup project (atau commit git).
2. Copy folder `Assets/` dari zip ke project, pilih **Replace/Merge**. File lama yang tertimpa:
Mothership, GameManager, UIManager, LevelSpawner, CameraFollow, Asteroid, DebrisCluster, DroneController, PlayerInput,
dan Editor/VoidSweeperPrototypeBuilder.cs. Prefab dan model milikmu TIDAK disentuh.
3. Tunggu compile selesai. Pastikan TMP Essential Resources sudah ter-import.
4. Klik menu **Void Sweeper > Build ALL (rekomendasi)**.
5. Scene MainMenu terbuka otomatis. Tekan **Play**.

Scene yang dibuat (Assets/VoidSweeper/Scenes): MainMenu, Story, LevelSelect, Gameplay. Semuanya otomatis masuk Build Settings.
Scene lama (VoidSweeper\_Prototype) tidak dipakai lagi, boleh dihapus.

## Alur game

Main Menu -> Start Game -> Prolog (storyboard) -> Gameplay Bumi (tutorial) -> Cerita lanjutan (Proyek Langit Bersih)
-> Pilih Planet (tata surya) -> Gameplay planet pilihan.
Kalau tutorial sudah selesai, Start Game langsung ke Pilih Planet.
Tombol Reset Progress ada di Options (atau menu Void Sweeper > Reset Progress).

## Kontrol

WASD / Panah: gerak | SHIFT: dash | Klik kiri tumpukan sampah: kirim drone | ESC: pause
Storyboard: SPASI / Enter / klik = percepat ketikan atau lanjut, ESC = lewati.

## Mengganti aset dummy (tanpa ubah kode)

|Yang diganti|Lokasi|
|-|-|
|Model Bumi / Bulan / Mars (+ planet lain)|`Assets/Resources/Planets/earth.prefab`, `moon.prefab`, `mars.prefab`. Buka prefab, hapus child "Model", masukkan FBX-mu. Ukuran otomatis disesuaikan. Nama file harus huruf kecil.|
|Ilustrasi storyboard|Taruh sprite di `Assets/Resources/Story/` dengan nama `prologue\\\\\\\_1` ... `prologue\\\\\\\_6`, `expansion\\\\\\\_1` ... `expansion\\\\\\\_7` (Texture Type = Sprite).|
|Ikon heart, bintang, panah, gradasi|`Assets/VoidSweeper/UI/\\\\\\\*.png` (timpa file, builder tidak akan menimpa lagi).|
|Skybox galaksi|`Assets/VoidSweeper/Textures/Galaxy.png`|
|Kapal / drone / sampah / asteroid|Prefab di `Assets/VoidSweeper/Prefabs` (seperti sebelumnya).|
|UI (tombol, panel, font)|Semua UI dibuat sebagai objek biasa di scene, jadi bisa diganti sprite/font-nya langsung. Pastikan referensi di komponen controller tetap terisi.|

## Tuning

* Data level per planet: `Core/PlanetData.cs` (jumlah tumpukan, asteroid, kecepatan, target waktu).
* Teks cerita: `Story/StoryData.cs` (nama tokoh "Dorian Vale" fiksi, bebas diganti).
* Heart, dash, drone: pilih prefab `Mothership` di Inspector (Max Hearts, Dash Speed/Duration/Cooldown, Drone Loss Costs Heart).
* Kecepatan ketik: `StoryController > Chars Per Second` di scene Story.
* Posisi tata surya di kanan layar: `MainMenuController > Shift Fraction`.

## Catatan

* Planet dummy baru terlihat saat Play (dimuat saat runtime dari Resources).
* Urutan unlock: Bumi/Bulan setelah tutorial, Mars setelah Bulan dapat minimal 1 bintang. Planet lain "Segera hadir".
* Boss: belum dibuat. Jupiter disiapkan sebagai slot (terkunci).

