update 1 : 28 Nov 2026 07:42

# School the Teach: Arsitektur Kode

Dokumen ini acuan kerja tim programmer. Isinya keputusan yang sudah diambil, pembagian sistem, dan urutan pengerjaan. Kalau nanti ada yang bertentangan dengan isi dokumen ini, yang menang adalah hasil playtest, lalu dokumennya kita perbarui.

## 1. Keputusan yang sudah dikunci

- 2D beat em up pixel art, URP 2D, Unity 2022.3.62f3, target PC dan WebGL.
- Pergerakan punya kedalaman. Arizal bisa naik dan turun koridor, jadi hit hanya dihitung kalau selisih Y kedua aktor masih kecil.
- Serangan adalah ability. Tombol hanya memanggil slot, isi slot yang menentukan aksinya, sehingga tidak ada serangan yang ditulis langsung di script player.
- Movement 4 arah (WASD atau panah) di dalam koridor, jadi motor bergerak bebas pada sumbu X dan Y sejauh masih di dalam batas area.
- Aim mengikuti cursor mouse. Ability menerima vektor arah dari `AbilityContext`, bukan dari arah hadap sprite.
- Wonder Orb adalah ammo hasil minigame Scientia. Orb ditembakkan ke musuh, dan tiap orb memberi 150 damage.
- Angka dari GDD: HP player 1000, Paper Airplane 200 damage dengan cooldown 1 detik, Dash cooldown 2 detik dan immune selama dash, Scientia berlangsung 10 detik dengan cooldown 8 detik, satu jawaban benar menghasilkan satu orb.
- Input memakai Input Manager lama karena paket Input System belum terpasang, dan dibungkus class sendiri supaya bisa ditukar nanti.
- Key default bisa diubah di Inspector `PlayerInput`: klik kiri untuk paper airplane, Shift untuk dash, Q untuk Scientia. Dash default 0.2 detik dengan kecepatan 15.
- Kamera 2D orthographic manual, tanpa Cinemachine.
- Sorting memakai sumbu Y URP 2D, semua sprite mengikuti Transparency Sort Mode Custom Axis (0, 1, 0).

## 2. Tiga aturan modular

1. Angka gameplay tinggal di ScriptableObject atau field yang tampil di Inspector. Mengubah damage, HP, jumlah musuh, atau cooldown tidak boleh menuntut buka kode.
2. Aktor disusun dari komponen kecil. Musuh baru cukup prefab baru dan data baru, script-nya tetap.
3. Antar sistem bicara lewat event. Tidak ada `GetComponent` silang antar folder, dan tiap sistem punya satu pintu masuk publik.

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

Satu folder script untuk satu sistem, dan satu scene hanya punya satu pemilik. Scene anggota tim lain boleh dibaca untuk memastikan asetnya masih ada, tapi jangan dipakai sebagai sumber copy objek.

## 4. Tanggung jawab tiap bagian

Bagian Core tidak tahu apa pun soal gameplay, karena isinya alat yang dipakai semua sistem. `EventBus` menampung event statis untuk kejadian yang didengar banyak pihak, yaitu OnDamaged, OnDied, OnWaveCleared, OnOrbChanged, dan OnAbilityUsed, sehingga kita tidak perlu membuat singleton manager baru setiap kali ada sistem yang ingin ikut mendengar. `GameFlow` menyimpan state game (Playing, Paused, Minigame, Cutscene, GameOver), dan sistem lain cukup bertanya ke sana alih-alih menyimpan flag sendiri. `TimeDirector` adalah satu-satunya tempat yang boleh mengubah `Time.timeScale` untuk slowmo minigame, dan karena itu UI wajib memakai unscaled time supaya tombolnya tetap hidup saat waktu melambat. Sisanya soal uang, memori, dan pindah scene. `ResourceWallet` menyimpan jumlah Wonder Orb dan mengirim event OnOrbChanged, sedangkan `AbilitySO` menagih `orbCost` ke sana. `ObjectPool` menampung prefab projectile dan hit effect karena WebGL tidak suka Instantiate dan Destroy yang terus-menerus, lalu `SceneFlow` menangani perpindahan scene dengan fade dan dipanggil `EncounterRunner` saat satu area selesai.

Actor berisi bagian yang sama untuk player dan musuh. `ActorMotor2D` mengurus gerak X dan Y, clamp ke batas area, dash, dan knockback, tanpa tahu apa pun soal combat. `HealthComponent` menyimpan HP, mengirim event Damaged dan Died, membuka jendela invulnerable, dan menyediakan method Heal. `CombatStats` memisahkan base damage dari bonus sementara, dan angka itulah satu-satunya yang dibaca saat menyerang, sebab Osis bisa menambah damage musuh di tengah pertarungan. `ActorAnimator` menjadi satu-satunya komponen yang bicara ke Animator, jadi script lain cukup memanggil `PlayState(state)`.

Combat menjaga supaya damage hanya lewat satu jalur. `DamageInfo` berupa struct berisi amount, source, knockback, dan hitPoint, sementara `IDamageable` hanya punya `TakeDamage(DamageInfo)` dan `IsAlive` supaya player dan musuh diperlakukan sama. `Hitbox` melakukan OverlapBox saat aktif, membuang target yang sudah kena di ayunan yang sama, dan menolak target kalau selisih Y melewati batas. `HitStop` membekukan waktu sebentar saat hit, dan hanya dipakai kalau ability-nya memang meminta.

Ability adalah lapisan yang paling sering kita sentuh untuk menambah konten baru. `AbilitySO` (abstract) memegang `cooldown`, `cost`, `animTrigger`, `CanExecute(ctx)`, dan `Execute(ctx)`, sehingga semua pemeriksaan berkumpul di satu tempat. `DashAbilitySO` mendorong motor ke arah input selama durasi lalu menyalakan immunity di HealthComponent, dengan cooldown 2 detik. `ProjectileAbilitySO` mengeluarkan paper airplane dari pool dengan arah mengikuti cursor, 200 damage, dan cooldown 1 detik. `ScientiaAbilitySO` masuk ke state minigame, meminta TimeDirector melakukan slowmo, membuka TriviaPanel, lalu menambah satu orb untuk tiap jawaban benar, sedangkan `WonderOrbAbilitySO` memakai orb yang terkumpul dan menembakkannya ke musuh yang ada dengan 150 damage per orb. `AbilitySlot` menyatukan satu tombol, satu AbilitySO, dan satu timer cooldown, dan `AbilityRunner` memegang daftar slot, memperbarui cooldown, menerima indeks dari input, lalu memanggil Execute. `AbilityContext` membawa caster, aimDirection dalam koordinat world, motor, health, wallet, dan targetProvider, supaya ability tidak pernah menyentuh PlayerBrain langsung.

Player menyambung semuanya, tapi tidak berisi logika damage. `PlayerInput` membaca key dan mengeluarkan `OnMove` serta `OnAbilityPressed(index)`, dan hanya file ini yang tahu nama tombol. `PlayerBrain` merangkai motor, animator, dan ability runner, sekaligus menghitung aim dari posisi cursor. `AimIndicator` menggambar garis panah ke cursor, dan hanya muncul saat slot serangan siap.

Enemy memakai satu kerangka dengan tiga perilaku, dan detailnya ada di bagian 11. `EnemyBrain` (abstract) memegang wander random, cooldown serang, target player, dan pembacaan semua angka dari `EnemyDataSO`, sedangkan `ChalkThrowerBrain`, `GuardBrain`, dan `OsisBrain` masing-masing mengisi satu perilaku. `EnemySpawner` melakukan spawn dari `WaveDataSO` di titik spawn milik room, sekaligus menyuntik data ke brain yang baru muncul.

Encounter mengatur satu ruangan. `RoomTrigger` mendeteksi player masuk, mengunci gate, lalu memulai encounter, dan `GateBlocker` hanya menutup atau membuka jalan tanpa tahu alasannya. `EncounterRunner` melakukan spawn wave, menunggu semua musuh mati, membuka gate, dan mengabari EventBus, sementara `CameraFollow` mengikuti player dengan clamp sesuai batas room.

UI hanya mendengar event dan tidak pernah melakukan polling. `HUD` menjadi panel utama, `TriviaPanel` menjalankan minigame Scientia selama 10 detik dengan unscaled time, `NarrativePanel` menggambar dialog dari `NarrativeRunner`, `MainMenuController` memanggil `SceneFlow` saat tombol mulai ditekan, dan `ResultPanel` tampil setelah `RunController` memutuskan menang atau kalah.

## 5. Data (ScriptableObject)

- `AbilitySO`: nama, ikon, cooldown, cost, animTrigger, tipe eksekusi.
- `EnemyDataSO`: nama, prefab, max HP, kecepatan, damage, cooldown serang, jarak serang, heal, buff damage, durasi buff, orb drop.
- `WaveDataSO`: daftar grup berisi prefab, jumlah, dan titik spawn, ditambah jeda antar grup.
- `LevelDataSO`: daftar room beserta urutannya dan scene tujuan berikutnya.
- `QuestionBankSO`: daftar soal pengetahuan umum. Tiap soal berisi teks, 4 pilihan, dan indeks jawaban benar.

## 6. Alur runtime

1. Player masuk `RoomTrigger`.
2. `EncounterRunner` spawn wave dari `WaveDataSO`, lalu `GateBlocker` menutup jalan.
3. Player menekan tombol, `PlayerInput` mengirim indeks slot ke `AbilityRunner`.
4. `AbilityRunner` memeriksa cooldown dan cost, lalu memanggil `AbilitySO.Execute`.
5. Ability menghasilkan `DamageInfo` yang masuk ke `Hurtbox` target.
6. `HealthComponent` mengurangi HP dan mengirim `EventBus.OnDamaged`, yang dipakai HUD dan hit stop.
7. Kalau HP habis, `EventBus.OnDied` jalan dan orb jatuh ke `PlayerWallet`.
8. Setelah semua musuh mati, `EventBus.OnWaveCleared` membuka gate dan kamera boleh lanjut.
9. Room terakhir selesai, `SceneFlow` pindah ke scene berikutnya.

## 7. Konvensi

Sebagian besar masalah build muncul dari hal yang kelihatan sepele, jadi konvensi ini kita pegang sejak awal. Layer yang dipakai ada enam: `Player`, `Enemy`, `HitboxPlayer`, `HitboxEnemy`, `Ground`, dan `Gate`, dan hitbox hanya menabrak layer lawan. Tag tidak dipakai untuk logika karena mudah berubah tanpa ketahuan, jadi fungsinya cuma memudahkan debug di Hierarchy.

Nama file sama dengan nama class, dan satu MonoBehaviour menempati satu file. Menggabung beberapa MonoBehaviour dalam satu file bisa membuat build WebGL gagal saat start, dan gejalanya menyesatkan karena di Editor semuanya tampak normal. Angka default tinggal di SO, bukan di field script, sedangkan field script hanya untuk referensi. Comment ditulis seperlunya dan hanya untuk hal yang tidak terbaca dari kode, isinya alasan, bukan pengulangan baris di bawahnya. Kalau ada keputusan di dokumen ini yang diganti, versi lamanya dicatat di `ARCHIVED.md` beserta alasannya.

## 8. Urutan implementasi

1. Core, EventBus, dan GameFlow, plus satu scene uji.
2. Actor: motor, health, combat stats, knockback. Diuji dengan kotak debug.
3. Ability layer: AbilitySO, satu ability melee, AbilityRunner, satu slot.
4. Player: input, brain, animasi, lalu tempel ability pertama.
5. Enemy: satu tipe dulu, lengkap dengan data dan spawner.
6. Encounter: room, gate, kamera, wave clear.
7. Projectile ability (pesawat kertas), pool, dan wallet Wonder Orb.
8. HUD, hit stop, dan juice.
9. Scene kedua dan ketiga, lalu isi datanya.

## 9. Yang belum diputuskan

- Struktur level final masih menunggu designer. Sementara dipakai satu scene panjang berisi room. Kalau nanti pilihannya per area, yang berubah hanya `SceneFlow` dan isi `LevelDataSO`, sedangkan room tetap sama.
- Kapan Wonder Orb ditembakkan: tiap jawaban benar, atau dikumpulkan lalu ditembakkan saat timer habis. Sementara diasumsikan dikumpulkan dulu, lalu beruntun di akhir.
- Durasi dan jarak dash belum ada di GDD, jadi dipakai 0.2 detik dengan kecepatan 15.
- Cooldown Scientia 8 detik lebih pendek dari durasi 10 detik, jadi timer cooldown mulai setelah minigame selesai.
- Angka musuh yang belum ada: cooldown lempar kapur Guru, jarak serang dan durasi mundur Satpam, durasi buff Osis, damage Osis, dan speed ketiganya.
- Kalimat "gerakan vertikal lebih banyak dan lebih sering" perlu angka. Sementara dipakai peluang 70 persen untuk sumbu vertikal, dan angkanya bisa diubah di Inspector.

## 10. Status implementasi

Catatan: 16 file di bawah sudah ditulis sebelum arahan "arsitektur dulu". Tinggal dihapus kalau mau mulai dari dokumen saja.

Sudah ada, dan compile bersih:
- Core: EventBus, GameFlow, ResourceWallet
- Combat: DamageInfo, IDamageable, Projectile
- Actor: ActorMotor2D, HealthComponent
- Abilities: AbilityContext, AbilitySO, AbilityRunner (plus AbilitySlot), DashAbilitySO, ProjectileAbilitySO
- Player: PlayerInput, PlayerBrain, AimIndicator

Belum ada:
- Scientia, karena butuh TriviaPanel, QuestionBankSO, dan TimeDirector. Logikanya menyusul setelah UI ada.
- WonderOrbAbilitySO, menunggu keputusan kapan orb ditembakkan.
- Hitbox, belum perlu karena belum ada serangan melee.
- Prefab, SO asset, scene, dan HUD, semuanya kerja Editor.

## 11. Detail: Enemy

Tiga tipe musuh memakai satu kerangka, dan yang berbeda hanya brain serta isi datanya. Aturan bersama ditaruh di `EnemyBrain`. Semua musuh wander random ke 4 arah tapi tidak pernah keluar border map, karena border dipegang `ActorMotor2D` lewat boundsMin dan boundsMax sehingga brain cukup memberi arah. Gerakan vertikal dibuat lebih sering dengan memilih sumbu Y berdasarkan peluang `verticalBias` (default 0.7) setiap interval, dan sisanya jatuh ke sumbu X. Angka seperti HP, kecepatan, dan damage dibaca dari `EnemyDataSO` saat spawn, bukan dari field prefab, sehingga prefab hanya menyimpan bentuk dan sprite. Serangan memakai `CombatStats.Damage` karena Osis bisa menambah damage musuh di tengah pertarungan.

Guru memakai `ChalkThrowerBrain`. HP-nya 400 dengan damage 100 dan menyerang dari jarak jauh. Tiap cooldown ia melempar kapur dengan peluang 50 persen ke arah kiri dan 50 persen ke arah player, dan arah kiri itu dihitung relatif terhadap hadap Guru. Kapur memakai class `Projectile` yang sama dengan paper airplane, bedanya hanya prefab, sprite, dan layer target. Guru tidak mengejar player, jadi ia hanya wander sambil melempar.

Satpam memakai `GuardBrain`. HP-nya 500 dengan damage 150, melee, dan speed-nya lebih tinggi dari dua musuh lain. Alurnya berulang: kejar player, lalu kalau sudah masuk jarak serang lakukan pukulan area 1/4 lingkaran, lalu mundur menjauh selama `retreatDuration`, lalu ulangi. Area 1/4 lingkaran dihitung dengan `Physics2D.OverlapCircleAll`, lalu hasilnya dibuang kalau sudutnya di luar 45 derajat ke kiri atau ke kanan dari arah hadap.

Osis memakai `OsisBrain`. HP-nya 600 dengan heal 100 dan buff damage +50, dan ia tidak punya damage sendiri. Tiap 4 detik ia mencari musuh hidup terdekat selain dirinya, memanggil `HealthComponent.Heal(100)`, lalu `CombatStats.AddDamageBuff(50, durasi)`. Kalau tidak ada musuh lain yang hidup, ia diam dan wander.

Beberapa komponen lama perlu ditambah supaya angka-angka itu benar-benar datang dari data. `HealthComponent` butuh `Heal(amount)` dan `SetMax(value)`. `CombatStats` menyimpan base damage plus bonus sementara, dan `Damage` menjadi satu-satunya angka yang dibaca saat menyerang. `ActorMotor2D` butuh `SetMoveSpeed(value)` supaya Satpam bisa lebih cepat tanpa prefab baru, dan `Projectile.Launch` perlu menerima damage dari pemanggil supaya kapur memakai damage Guru dan bukan angka yang tertulis di prefab.

## 12. Narrative, menu, dan menang kalah

Kartu Kanban menyebut main menu flow, narrative system, dan win lose conditions, dan ketiganya bertemu di alur scene. Scene yang dipakai ada dua, yaitu `MainMenu` dan `Game` yang berisi room panjang, sementara `Result` dibuat sebagai panel di scene yang sama dan bukan scene baru.

`NarrativeSO` menyimpan daftar baris, dan tiap baris berisi speaker, teks, id portrait, serta aksi opsional untuk memulai encounter atau membuka gate. `NarrativeRunner` memainkan baris berurutan, memanggil `GameFlow.SetState(Cutscene)` selama jalan, lalu mengembalikan state ke Playing. `NarrativePanel` menjadi satu-satunya yang menggambar dialog, dan ia hanya mendengar event dari runner.

`RunController` adalah satu tempat yang menentukan menang atau kalah. Menang kalau player menyentuh trigger Gedung Wisuda, kalah kalau `HealthComponent` player mati, lalu `GameFlow.SetState(GameOver)` dan `ResultPanel` tampil. `MainMenuController` cukup memanggil `SceneFlow.LoadGame()` saat tombol mulai ditekan, dan scene menu tidak berisi logika game.

Narrative dan objective sama-sama mengubah alur permainan, tapi hanya `RunController` yang boleh menyatakan game selesai. Dua sistem berbeda, satu pemilik keputusan.

## 13. Audio dan VFX

Kanban juga meminta SFX, BGM, dan visual effect pixel art, dan ketiganya kita tempel ke event yang sudah ada supaya script gameplay tidak perlu berubah. `AudioService` ada di Core dan cukup satu instance per scene. Ia punya `PlaySfx(AudioCueSO)` dan `PlayBgm(AudioCueSO)`, dan karena cue berupa SO berisi clip, volume, serta rentang pitch, menambah suara baru tidak menuntut script baru.

Pemicunya lewat `EventBus`. `OnDamaged` memutar suara hit, `OnDied` memutar suara mati, dan `OnOrbChanged` memutar suara orb, sehingga script gameplay tetap tidak tahu audio ada. `HitVfxSpawner` mendengar `EventBus.OnDamaged` lalu mengeluarkan prefab debu atau impact dari pool. Semua VFX dan projectile lewat `ObjectPool`, karena WebGL tidak suka Instantiate dan Destroy tiap hit.

## 14. Kontrak animasi untuk artist

Nama state di Animator harus sama persis dengan daftar ini, karena kode memanggil state berdasarkan nama. Kalau art memakai nama lain, animasinya tidak akan jalan dan tidak muncul error apa pun.

- Player: `Idle`, `Walk`, `Dash`, `Throw`, `Think`, `Point`
- Guru: `Idle`, `Walk`, `ThrowChalk`
- Satpam: `Idle`, `Walk`, `Attack`
- Osis: `Idle`, `Walk`, `Support`
- Sprite projectile: `PaperPlane`, `Chalk`, `Orb`

Aturan teknisnya: pivot di kaki, satu sprite sheet untuk satu state, 12 fps, frame pertama menghadap kanan karena arah kiri dicerminkan lewat scale, dan ukuran tile map 16x16 supaya tileset seamless tetap menyambung.

## 15. Pembagian kerja dan urutan 8 hari

Deadline 6 Desember 2026, hari ini 28 November. Timeline GDD menaruh mekanik utama di hari 2 sampai 3, lalu playtest dan WebGL di hari 9 sampai 10.

- Adit: pixel art player, tiga musuh, projectile, dan tileset map.
- Talita: half body Arizal dan Kepala Sekolah, UI Main Menu, Narrative, In Game, dan splash art.
- Darth: UI/UX dan narrative design.
- Ezra: player movement dan dash, sudah In Progress di Kanban.

Urutan kerja yang mengikuti pembagian itu:

1. Hari ini: dokumen arsitektur ini disetujui, dan kontrak animasi dikirim ke Adit.
2. Hari 2 sampai 3: mekanik inti (movement, dash, paper airplane, satu musuh) memakai sprite placeholder.
3. Hari 4 sampai 6: Scientia, Osis, room dan gate, UI, narrative, dan audio. Sprite asli masuk bertahap.
4. Hari 7 sampai 8: balancing, playtest, build WebGL, dan perbaikan.

Placeholder dipakai sampai art jadi, dan placeholder harus jelas terlihat placeholder (kotak putih, bukan art tiruan), supaya tidak ada yang mengira itu versi final.