# School the Teach: Arsitektur Kode

Acuan: GDD Figma (Overview + Core Loop). Dokumen ini yang dipakai saat menulis script, bukan ingatan.

## 1. Keputusan yang sudah dikunci

- 2D beat em up, pixel art, URP 2D, Unity 2022.3.62f3, target PC + WebGL.
- Pergerakan punya kedalaman: player bisa naik-turun koridor. Hit dihitung kalau selisih Y kecil.
- Serangan = ability. Tombol hanya memanggil slot, isi slot menentukan aksinya. Tidak ada serangan yang di-hardcode di player.
- Movement 4 arah (WASD/panah) dalam koridor, jadi motor bergerak bebas X/Y di dalam batas area, bukan lane tetap.
- Aim memakai cursor mouse. Ability menerima vektor arah dari AbilityContext, bukan dari hadap sprite.
- Wonder Orb = ammo hasil minigame Scientia, ditembakkan ke musuh, 150 damage per orb.
- Angka dari GDD: HP player 1000, Paper Airplane 200 damage cooldown 1 detik, Dash cooldown 2 detik dan immune selama dash, Scientia durasi 10 detik cooldown 8 detik, 1 jawaban benar = 1 orb.
- Input: Input Manager lama (paket Input System belum terpasang), dibungkus class sendiri.
- Key default, semua bisa diubah di Inspector `PlayerInput`: klik kiri paper airplane, Shift dash, Q Scientia. Dash default 0.2 detik kecepatan 15.
- Kamera: 2D orthographic manual, tanpa Cinemachine.
- Sorting: Y-axis URP 2D, semua sprite pakai Transparency Sort Mode Custom Axis (0, 1, 0).

## 2. Tiga aturan modular

1. Angka gameplay hidup di ScriptableObject. Ubah damage, HP, jumlah musuh, cooldown tanpa buka kode.
2. Aktor adalah tumpukan komponen kecil. Musuh baru = prefab baru + data baru, script tetap.
3. Antar-sistem lewat event, bukan GetComponent silang. Tiap sistem punya satu pintu masuk publik.

## 3. Struktur folder

```
Assets/Script/
  Core/        EventBus, GameFlow, ResourceWallet, AudioService, ObjectPool, SceneFlow
  Data/        EnemyDataSO, AbilitySO, WaveDataSO, LevelDataSO, QuestionBankSO
  Actor/       ActorMotor2D, HealthComponent, CombatStats, ActorAnimator
  Combat/      DamageInfo, IDamageable, Hitbox, HitStop
    Abilities/ AbilitySO, MeleeAbilitySO, ProjectileAbilitySO, AbilitySlot, AbilityRunner, AbilityContext
  Player/      PlayerInput, PlayerBrain, AimIndicator
  Enemy/       EnemyBrain, ChalkThrowerBrain, GuardBrain, OsisBrain, EnemySpawner
  Encounter/   RoomTrigger, GateBlocker, EncounterRunner, CameraFollow
  UI/          HUD, HealthBarView, OrbCounterView, TriviaPanel, NarrativePanel, MainMenuController, ResultPanel
  Narrative/   NarrativeSO, NarrativeRunner
Assets/Script/SOScript/   file .asset hasil SO
Assets/Editor/            builder tool (menu Tools > School the Teach)
```

Satu folder script per sistem, satu pemilik per scene. Scene orang lain boleh dibaca, tidak dipakai sebagai sumber copy objek.

## 4. Tanggung jawab

Core
- `EventBus`: static event (OnDamaged, OnDied, OnWaveCleared, OnOrbChanged, OnAbilityUsed). Satu tempat, tidak ada singleton manager per sistem.
- `GameFlow`: state game (Playing, Paused, Minigame, Cutscene, GameOver). Yang lain tanya GameFlow, bukan bikin flag sendiri.
- `TimeDirector`: satu-satunya yang mengubah `Time.timeScale` (slowmo minigame). UI wajib pakai unscaled time.
- `ResourceWallet`: jumlah Wonder Orb, event OnOrbChanged. AbilitySO menagih `orbCost` ke sini.
- `ObjectPool`: pool prefab projectile dan hit effect. WebGL tidak suka Instantiate/Destroy terus-menerus.
- `SceneFlow`: load scene dengan fade, dipanggil EncounterRunner saat area selesai.

Actor
- `ActorMotor2D`: gerak X/Y, clamp ke batas area, hadap kiri/kanan. Tidak tahu soal combat.
- `HealthComponent`: HP, event OnDamaged/OnDied, invulnerable window.
- `Hurtbox`: trigger yang menerima DamageInfo, teruskan ke HealthComponent.
- `KnockbackReceiver`: dorongan saat kena, dipanggil dari Hurtbox.
- `ActorAnimator`: satu-satunya yang bicara ke Animator. Script lain cukup panggil `PlayState(state)`.

Combat
- `DamageInfo` (struct): amount, source, knockback, hitPoint.
- `IDamageable`: `TakeDamage(DamageInfo)`. Player dan musuh lewat jalur yang sama.
- `Hitbox`: OverlapBox saat aktif, de-dupe per swing, tolak target kalau selisih Y lebih dari batas.
- `HitStop`: freeze singkat saat hit, opsional per ability.

Abilities
- `AbilitySO` (abstract): `cooldown`, `cost`, `animTrigger`, `CanExecute(ctx)`, `Execute(ctx)`.
- `DashAbilitySO`: dorong motor ke arah input selama durasi, nyalakan immunity di HealthComponent, cooldown 2 detik.
- `ProjectileAbilitySO`: paper airplane, spawn dari pool, arah = vektor cursor, 200 damage, cooldown 1 detik.
- `ScientiaAbilitySO`: masuk state minigame, minta TimeDirector slowmo, buka TriviaPanel, tiap jawaban benar tambah 1 orb.
- `WonderOrbAbilitySO`: pakai orb yang terkumpul, spawn proyektil orb ke musuh yang ada, 150 damage per orb.
- `AbilitySlot`: satu tombol + satu AbilitySO + timer cooldown.
- `AbilityRunner`: daftar slot, update cooldown, terima indeks dari input, panggil Execute.
- `AbilityContext`: caster, aimDirection (world), motor, health, wallet, targetProvider. Ability tidak pernah sentuh PlayerBrain langsung.

Player
- `PlayerInput`: baca key, keluarkan `OnMove`, `OnAbilityPressed(index)`. Satu-satunya file yang tahu nama tombol.
- `PlayerBrain`: rangkai motor, animator, ability runner, hitung aim dari cursor. Tidak berisi logika damage.
- `AimIndicator`: garis panah ke cursor, tampil hanya saat slot serangan siap.

Enemy
- `EnemyBrain` (abstract): wander random, cooldown serang, target player, baca semua angka dari EnemyDataSO. Detail di bagian 11.
- `ChalkThrowerBrain`, `GuardBrain`, `OsisBrain`: tiga perilaku musuh, satu file masing-masing.
- `EnemySpawner`: spawn dari WaveDataSO di titik spawn milik room, sekaligus suntik EnemyDataSO ke brain.

Encounter
- `RoomTrigger`: deteksi player masuk, kunci gate, mulai encounter.
- `GateBlocker`: tutup/buka jalan. Tidak tahu kenapa ditutup.
- `EncounterRunner`: orkestrasi satu room, spawn wave, tunggu semua mati, buka gate, kabari EventBus.
- `CameraFollow`: ikut player dengan clamp batas room.

UI
- `HUD`: panel yang mendengar event. Health bar dan orb counter tidak polling.
- `AimIndicator`: garis panah ke cursor, hanya tampil saat ability siap.
- `TriviaPanel`: minigame Scientia, timer 10 detik, soal dan pilihan, input unscaled.

## 5. Data (SO)

- `AbilitySO`: nama, ikon, cooldown, cost, animTrigger, tipe eksekusi.
- `EnemyDataSO`: nama, prefab, max HP, kecepatan, damage, cooldown serang, jarak serang, heal, buff damage, durasi buff, orb drop.
- `WaveDataSO`: daftar grup (prefab + jumlah + titik spawn), delay antar grup.
- `LevelDataSO`: daftar room, urutan, scene tujuan berikutnya.
- `WalletConfigSO`: resource apa saja yang dilacak (Wonder Orb), batas maksimum.
- `QuestionBankSO`: daftar soal pengetahuan umum, tiap soal berisi teks, 4 pilihan, indeks jawaban benar.

## 6. Alur runtime

1. Player masuk `RoomTrigger`.
2. `EncounterRunner` spawn wave dari `WaveDataSO`, `GateBlocker` tutup.
3. Player tekan tombol, `PlayerInput` kirim indeks slot.
4. `AbilityRunner` cek cooldown dan cost, lalu `AbilitySO.Execute`.
5. Ability hasilkan `DamageInfo` ke `Hurtbox` target.
6. `HealthComponent` kurangi HP, `EventBus.OnDamaged` untuk HUD dan hit stop.
7. HP nol, `EventBus.OnDied`, drop Wonder Orb ke `PlayerWallet`.
8. Semua musuh mati, `EventBus.OnWaveCleared`, gate buka, kamera lanjut.
9. Room terakhir selesai, `SceneFlow` pindah ke scene berikutnya.

## 7. Konvensi

- Layer: `Player`, `Enemy`, `HitboxPlayer`, `HitboxEnemy`, `Ground`, `Gate`. Hitbox hanya menabrak layer lawan.
- Tag: tidak dipakai untuk logika, hanya untuk filter debug.
- Nama file = nama class. Satu MonoBehaviour satu file (WebGL build bisa gagal kalau digabung).
- Angka default di SO, bukan di field script. Field script hanya untuk referensi.
- Comment hanya untuk hal yang tidak terbaca dari kode (kenapa, bukan apa).

## 8. Urutan implementasi

1. Core + EventBus + GameFlow, plus satu scene uji.
2. Actor: motor, health, hurtbox, knockback. Uji dengan kotak debug.
3. Ability layer: AbilitySO, MeleeAbilitySO, AbilityRunner, satu slot. Uji satu tombol.
4. Player: input, brain, animasi. Tempel ability pertama.
5. Enemy: FSM + EnemyDataSO + spawner. Satu tipe dulu.
6. Encounter: room, gate, camera, wave clear.
7. Projectile ability (pesawat kertas) + pool + wallet Wonder Orb.
8. HUD, hit stop, juice.
9. Scene kedua dan ketiga, isi data.

## 9. Belum diputuskan

- Struktur level final: sementara 1 scene panjang dengan room. Kalau designer pilih per area, cukup ubah `SceneFlow` dan isi `LevelDataSO`, room tetap sama.
- Kapan orb ditembakkan: tiap jawaban benar langsung, atau dikumpulkan lalu ditembakkan saat timer habis. Sementara: dikumpulkan, lalu beruntun di akhir.
- Durasi dan jarak dash belum ada di GDD.
- Cooldown Scientia 8 detik lebih pendek dari durasi 10 detik, jadi timer cooldown mulai setelah minigame selesai.
- Angka musuh yang belum ada di GDD: cooldown lempar kapur Guru, jarak serang dan durasi mundur Satpam, durasi buff Osis, damage Osis (tidak tertulis), dan speed ketiga musuh.
- "Gerakan vertikal lebih banyak dan lebih sering" perlu angka: sementara 70% pilihan sumbu vertikal, bisa diubah di Inspector.
- Detail karakter, enemy, dan angka balancing: menunggu slide GDD berikutnya.


## 10. Status implementasi

Catatan: 16 file di bawah sudah ditulis sebelum arahan "arsitektur dulu". Tinggal dihapus kalau mau mulai dari dokumen saja.

Sudah ada (16 file, folder sesuai pohon di atas):
- Core: EventBus, GameFlow, ResourceWallet
- Combat: DamageInfo, IDamageable, Projectile
- Actor: ActorMotor2D, HealthComponent
- Abilities: AbilityContext, AbilitySO, AbilityRunner (plus AbilitySlot), DashAbilitySO, ProjectileAbilitySO
- Player: PlayerInput, PlayerBrain, AimIndicator

Belum ada:
- Scientia: butuh TriviaPanel, QuestionBankSO, TimeDirector. Logikanya menyusul setelah UI ada.
- WonderOrbAbilitySO: menunggu keputusan kapan orb ditembakkan.
- Hitbox: belum perlu karena belum ada serangan melee.
- Prefab, SO asset, scene, HUD: kerja Editor.


## 11. Detail: Enemy (slide Enemy Mechanic)

Tiga tipe musuh, satu kerangka. Yang berbeda cuma brain dan isi data.

Aturan bersama (di `EnemyBrain`, abstract):
- Wander random 4 arah, tapi tidak pernah keluar border map. Border sudah dipegang `ActorMotor2D` (boundsMin, boundsMax), jadi brain cuma memberi arah.
- Gerakan vertikal lebih sering: tiap interval, brain pilih sumbu Y dengan peluang `verticalBias` (default 0.7), sisanya sumbu X.
- Semua angka (HP, speed, damage, cooldown, jarak) dibaca dari `EnemyDataSO` saat spawn, bukan dari field prefab. Prefab hanya bentuk dan sprite.
- Serangan memakai `CombatStats.Damage`, bukan angka tetap, karena Osis bisa menambah damage musuh.

Guru / Teacher (`ChalkThrowerBrain`)
- HP 400, damage 100, ranged.
- Tiap cooldown: lempar kapur. 50% ke arah kiri, 50% ke arah player. Arah kiri relatif ke hadap Guru.
- Kapur memakai class `Projectile` yang sama dengan paper airplane, cuma beda prefab, sprite, dan layer target.
- Tidak mengejar. Wander saja sambil melempar.

Satpam / Security Guard (`GuardBrain`)
- HP 500, damage 150, melee, speed lebih tinggi dari musuh lain.
- Alur: kejar player, kalau masuk jarak serang lakukan pukulan area 1/4 lingkaran (radius + filter sudut 45 derajat ke kiri dan kanan dari arah hadap), lalu mundur menjauh selama `retreatDuration`, lalu ulang.
- Area 1/4 lingkaran dihitung dengan `Physics2D.OverlapCircleAll` lalu dibuang yang sudutnya di luar 90 derajat.

Osis / Student Council (`OsisBrain`)
- HP 600, heal 100, buff damage +50, support. Tidak punya damage sendiri.
- Tiap 4 detik: cari musuh hidup terdekat selain dirinya, `HealthComponent.Heal(100)`, lalu `CombatStats.AddDamageBuff(50, durasi)`.
- Kalau tidak ada musuh lain yang hidup, diam dan wander.

Yang perlu ditambah ke komponen yang sudah ada:
- `HealthComponent`: method `Heal(amount)` dan `SetMax(value)` supaya angka HP datang dari data.
- `CombatStats`: base damage + bonus sementara, dengan `Damage` sebagai satu-satunya angka yang dibaca saat menyerang.
- `ActorMotor2D`: `SetMoveSpeed(value)` supaya Satpam bisa lebih cepat tanpa prefab baru.
- `Projectile`: `Launch` menerima damage dari pemanggil, supaya kapur memakai damage Guru dan bukan angka di prefab.


## 12. Narrative, menu, dan menang kalah

Dari kartu Kanban: main menu flow, narrative system, win/lose conditions.

Scene: `MainMenu`, `Game` (satu scene panjang berisi room), `Result` sebagai panel di scene yang sama, bukan scene baru.

- `NarrativeSO`: daftar baris, tiap baris berisi speaker, teks, id portrait, dan aksi opsional (mulai encounter, buka gate).
- `NarrativeRunner`: memainkan baris berurutan, set `GameFlow.SetState(Cutscene)` selama jalan, selesai kembalikan ke `Playing`.
- `NarrativePanel`: satu-satunya yang menggambar dialog, mendengar event dari runner. Tidak tahu isi cerita.
- `RunController`: satu tempat yang menentukan menang atau kalah. Menang kalau player menyentuh trigger Gedung Wisuda, kalah kalau `HealthComponent` player mati. Hasilnya `GameFlow.SetState(GameOver)` lalu `ResultPanel` tampil.
- `MainMenuController`: tombol mulai memanggil `SceneFlow.LoadGame()`. Tidak ada logika game di scene menu.

Kenapa dipisah: narrative dan objective sama-sama "mengubah alur", tapi hanya `RunController` yang boleh menyatakan game selesai. Dua sistem yang berbeda, satu pemilik keputusan.

## 13. Audio dan VFX

Dari Kanban: SFX/BGM dan Visual Effects pixel art.

- `AudioService` (Core, satu instance per scene): `PlaySfx(AudioCueSO)`, `PlayBgm(AudioCueSO)`. Cue adalah SO berisi clip, volume, dan rentang pitch, jadi menambah suara baru tidak perlu script.
- Pemicu audio lewat `EventBus`, bukan panggilan langsung: `OnDamaged` memutar hit, `OnDied` memutar mati, `OnOrbChanged` memutar orb. Script gameplay tidak tahu audio ada.
- `HitVfxSpawner`: dengar `EventBus.OnDamaged`, spawn prefab debu atau impact dari pool.
- Semua VFX dan projectile lewat `ObjectPool`, karena WebGL tidak suka Instantiate/Destroy tiap hit.

## 14. Kontrak animasi untuk artist (Adit)

Nama state di Animator harus sama persis dengan daftar ini, karena kode memanggil state berdasarkan nama. Kalau art memakai nama lain, animasinya tidak akan pernah jalan dan tidak ada error.

- Player: `Idle`, `Walk`, `Dash`, `Throw`, `Think`, `Point`
- Guru: `Idle`, `Walk`, `ThrowChalk`
- Satpam: `Idle`, `Walk`, `Attack`
- Osis: `Idle`, `Walk`, `Support`
- Sprite projectile: `PaperPlane`, `Chalk`, `Orb`
- Aturan teknis: pivot di kaki, satu sprite sheet per state, 12 fps, frame 1 menghadap kanan (kiri dicerminkan lewat scale), ukuran tile map 16x16 supaya tileset seamless tetap nyambung.

## 15. Pembagian kerja dan urutan 8 hari

Deadline 6 Desember 2026, hari ini 28 November. Timeline GDD menaruh mekanik utama di hari 2 sampai 3, playtest dan WebGL di hari 9 sampai 10.

- Adit: pixel art player, tiga musuh, projectile, tileset map.
- Talita: half body Arizal dan Kepala Sekolah, UI Main Menu, Narrative, In Game, splash art.
- Darth: UI/UX dan narrative design.
- Ezra: player movement dan dash (sudah In Progress di Kanban).

Urutan kerja yang mengikuti itu:
1. Hari ini: dokumen arsitektur ini disetujui, kontrak animasi dikirim ke Adit.
2. Hari 2 sampai 3: mekanik inti (movement, dash, paper airplane, satu musuh) memakai sprite placeholder.
3. Hari 4 sampai 6: Scientia, Osis, room dan gate, UI, narrative, audio. Sprite asli masuk bertahap.
4. Hari 7 sampai 8: balancing, playtest, WebGL build, perbaikan.

Placeholder dipakai sampai art jadi, dan placeholder harus jelas terlihat placeholder (kotak putih, bukan art tiruan), supaya tidak ada yang mengira itu final.
