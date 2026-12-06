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
  Data/        EnemyDataSO, AbilitySO, WaveDataSO, LevelSO, QuestionBankSO
  Actor/       ActorMotor2D, HealthComponent, CombatStats, ActorAnimator
  Combat/      DamageInfo, IDamageable, Hitbox, HitStop
    Abilities/ AbilitySO, MeleeAbilitySO, ProjectileAbilitySO, AbilitySlot, AbilityRunner, AbilityContext
  Player/      PlayerInput, PlayerBrain, AimIndicator
  Enemy/       EnemyBrain, ChalkThrowerBrain, GuardBrain, OsisBrain, EnemySpawner
  Encounter/   BlockTrigger, GateBlocker, EncounterRunner, CameraFollow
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

Enemy memakai satu kerangka dengan tiga perilaku, dan detailnya ada di bagian 11. `EnemyBrain` (abstract) memegang wander random, cooldown serang, target player, dan pembacaan semua angka dari `EnemyDataSO`, sedangkan `ChalkThrowerBrain`, `GuardBrain`, dan `OsisBrain` masing-masing mengisi satu perilaku. `EnemySpawner` melakukan spawn dari `WaveDataSO` di titik spawn milik block, sekaligus menyuntik data ke brain yang baru muncul.

Encounter mengatur satu block. Batas block dihitung `BlockRunner` dari prefab, bukan dari collider, jadi `BlockTrigger` cukup menandai player sudah masuk block dan `GateBlocker` hanya menutup atau membuka jalan tanpa tahu alasannya. `EncounterRunner` melakukan spawn wave, menunggu semua musuh mati, membuka gate, dan mengabari EventBus, sementara `CameraFollow` mengikuti player dengan clamp sesuai batas block.

UI hanya mendengar event dan tidak pernah melakukan polling. `HUD` menjadi panel utama, `TriviaPanel` menjalankan minigame Scientia selama 10 detik dengan unscaled time, `NarrativePanel` menggambar dialog dari `NarrativeRunner`, `MainMenuController` memanggil `SceneFlow` saat tombol mulai ditekan, dan `ResultPanel` tampil setelah `RunController` memutuskan menang atau kalah.

## 5. Data (ScriptableObject)

- `AbilitySO`: nama, ikon, cooldown, cost, animTrigger, tipe eksekusi.
- `EnemyDataSO`: nama, prefab, max HP, kecepatan, damage, cooldown serang, jarak serang, heal, buff damage, durasi buff, orb drop.
- `WaveDataSO`: daftar grup berisi prefab, jumlah, dan titik spawn, ditambah jeda antar grup.
- `BlockSO`: id block, prefab isi block, dan `anchorOffset` kamera. Musuh tidak disimpan di sini, karena posisinya diatur lewat `EnemySpawnPoint` di dalam prefab block.
- `LevelSO`: array `BlockSO` berurutan untuk satu level.
- `QuestionBankSO`: daftar soal pengetahuan umum. Tiap soal berisi teks, 4 pilihan, dan indeks jawaban benar.

## 6. Alur runtime

1. Player masuk `BlockTrigger`.
2. `EncounterRunner` spawn wave dari `WaveDataSO`, lalu `GateBlocker` menutup jalan.
3. Player menekan tombol, `PlayerInput` mengirim indeks slot ke `AbilityRunner`.
4. `AbilityRunner` memeriksa cooldown dan cost, lalu memanggil `AbilitySO.Execute`.
5. Ability menghasilkan `DamageInfo` yang masuk ke `Hurtbox` target.
6. `HealthComponent` mengurangi HP dan mengirim `EventBus.OnDamaged`, yang dipakai HUD dan hit stop.
7. Kalau HP habis, `EventBus.OnDied` jalan dan orb jatuh ke `PlayerWallet`.
8. Setelah semua musuh mati, `EventBus.OnWaveCleared` membuka gate dan kamera boleh lanjut.
9. Block terakhir selesai, `SceneFlow` pindah ke scene berikutnya.

## 7. Konvensi

Sebagian besar masalah build muncul dari hal yang kelihatan sepele, jadi konvensi ini kita pegang sejak awal. Layer yang dipakai ada enam: `Player`, `Enemy`, `HitboxPlayer`, `HitboxEnemy`, `Ground`, dan `Gate`, dan hitbox hanya menabrak layer lawan. Tag tidak dipakai untuk logika karena mudah berubah tanpa ketahuan, jadi fungsinya cuma memudahkan debug di Hierarchy.

Nama file sama dengan nama class, dan satu MonoBehaviour menempati satu file. Menggabung beberapa MonoBehaviour dalam satu file bisa membuat build WebGL gagal saat start, dan gejalanya menyesatkan karena di Editor semuanya tampak normal. Angka default tinggal di SO, bukan di field script, sedangkan field script hanya untuk referensi. Comment ditulis seperlunya dan hanya untuk hal yang tidak terbaca dari kode, isinya alasan, bukan pengulangan baris di bawahnya. Kalau ada keputusan di dokumen ini yang diganti, versi lamanya dicatat di `ARCHIVED.md` beserta alasannya.

## 8. Urutan implementasi

1. Core, EventBus, dan GameFlow, plus satu scene uji.
2. Actor: motor, health, combat stats, knockback. Diuji dengan kotak debug.
3. Ability layer: AbilitySO, satu ability melee, AbilityRunner, satu slot.
4. Player: input, brain, animasi, lalu tempel ability pertama.
5. Enemy: satu tipe dulu, lengkap dengan data dan spawner.
6. Encounter: block, gate, kamera, wave clear.
7. Projectile ability (pesawat kertas), pool, dan wallet Wonder Orb.
8. HUD, hit stop, dan juice.
9. Scene kedua dan ketiga, lalu isi datanya.

## 9. Yang belum diputuskan

- Struktur level final masih menunggu designer. Sementara dipakai satu scene panjang berisi block. Kalau nanti pilihannya per area, yang berubah hanya `SceneFlow` dan isi `LevelSO`, sedangkan block tetap sama.
- Kapan Wonder Orb ditembakkan: tiap jawaban benar, atau dikumpulkan lalu ditembakkan saat timer habis. Sementara diasumsikan dikumpulkan dulu, lalu beruntun di akhir.
- Durasi dan jarak dash belum ada di GDD, jadi dipakai 0.2 detik dengan kecepatan 15.
- Cooldown Scientia 8 detik lebih pendek dari durasi 10 detik, jadi timer cooldown mulai setelah minigame selesai.
- Angka musuh yang belum ada: cooldown lempar kapur Guru, jarak serang dan durasi mundur Satpam, durasi buff Osis, damage Osis, dan speed ketiganya.
- Kalimat "gerakan vertikal lebih banyak dan lebih sering" perlu angka. Sementara dipakai peluang 70 persen untuk sumbu vertikal, dan angkanya bisa diubah di Inspector.

## 10. Status implementasi

16 file skeleton dari percobaan pertama sudah dihapus dari `Assets/Script/`, jadi yang ada sekarang hanya kamera dan alat ujinya.

Sudah ada:
- Encounter: CameraFollow, BlockSO, LevelSO, BlockRunner
- Test: PlaceholderWalker, TestTarget, TestHud
- Editor: CameraTestBuilder, menunya di `Tools > School the Teach > Build Camera Test`

Belum ada, dan sengaja ditunda sampai kamera beres:
- Core, Actor, Combat, dan Abilities. `TestTarget` dipakai sementara sebagai pengganti `HealthComponent`, dan diganti begitu combat asli masuk.
- Player, Enemy, UI, dan Narrative.
- Scientia, WonderOrbAbilitySO, dan Hitbox.

## 11. Detail: Enemy

Tiga tipe musuh disusun dari komponen yang sama. Yang berbeda hanya kombinasi behaviour di prefab dan isi `EnemyDataSO`, jadi menambah musuh baru tidak menuntut kelas baru.

`EnemyBrain` tidak tahu cara menyerang. Tugasnya menyiapkan data, menyimpan target dan batas block, meneruskan tick ke semua behaviour, lalu mengirim gerakan pemenang ke `ActorMotor2D`. Gerakan diambil dari behaviour dengan `Priority` tertinggi yang mengembalikan arah, sehingga musuh yang sedang mundur tidak ditarik lagi oleh perilaku mengejar.

Behaviour yang tersedia:

- `WanderBehaviour` (prioritas 10): arah random 4 arah, vertikal lebih sering lewat `verticalBias` 0.7, dan berbalik kalau menyentuh tepi area roaming.
- `ChaseBehaviour` (20): berjalan ke player sampai masuk jarak serang.
- `RetreatBehaviour` (30): mundur selama `duration` setelah `LastAttackTime`.
- `ChalkThrowBehaviour`: melempar kapur, 50 persen ke kiri dan 50 persen ke arah player, damage dari `CombatStats`.
- `ArcMeleeBehaviour`: pukulan area 1/4 lingkaran, 45 derajat ke kiri dan ke kanan, dan tidak melukai sesama musuh.
- `SupportBehaviour`: tiap cooldown menyembuhkan dan memberi buff ke musuh terdekat, sekaligus menyimpan `HasAlly` yang dipakai behaviour lain.

Area roaming diatur di `EnemySpawnPoint`, jadi kotaknya bisa disetel sebelum musuhnya dipasang, dan tiap penempatan boleh punya ukuran sendiri. Kotak itu dipotong kalau melewati batas block, dan digambar di Scene view sebagai garis kuning dengan isian tipis.

Gerak musuh punya dua fase. Sebelum terlihat player, musuh hanya berkeliaran di dalam kotak roaming dan berbalik di tepinya. Begitu musuh masuk layar, `BlockRunner` menyalakan `Aware`, dan batas geraknya berubah jadi selebar block. Musuh masih memakai `WanderBehaviour` yang sama, jadi gerakan vertikal tetap lebih sering daripada horizontal sesuai GDD, hanya areanya yang lebih luas.

Sebagian musuh tidak pernah keluar dari kotak roamingnya. Batas tempur memakai kotak roaming, bukan selebar block. Setelannya ada di dua tempat: `holdRoamArea` di `EnemyDataSO` berlaku untuk semua musuh tipe itu, dan `holdRoamArea` di `EnemySpawnPoint` hanya untuk satu penempatan. Nilai marker menang, jadi satu Osis bisa diam di block tertentu sementara Osis lain tetap berkeliaran.

Guru memakai setelan di data, karena semua Guru memang diam. Osis hanya diam di block 3, jadi setelannya ada di marker block itu saja. Satpam tidak memakai keduanya, karena dia memang harus mengejar.

Osis juga diam total selama tidak ada musuh lain yang bisa di-buff. `SupportBehaviour` punya `DesiredMove` prioritas 40 yang mengembalikan arah nol dalam keadaan itu, jadi gerak dari behaviour lain tidak dipakai.

Collider musuh solid, bukan trigger, supaya player tidak bisa menembus badan musuh. Proyektil tetap bisa lewat karena proyektilnya sendiri yang trigger dan mendeteksi sentuhan, dan pukulan Satpam memakai `Physics2D.OverlapCircleAll` yang tidak peduli jenis collider.

Sebelum damage keluar, musuh diam dulu selama `windup`: 0.3 detik untuk pukulan dan 0.35 detik untuk lemparan kapur. Tanpa jeda itu serangan terasa datang tanpa peringatan, karena animasi belum ada. Setelah damage keluar, musuh masih diam selama `holdDuration`.

Saat menyerang, musuh berhenti di tempat selama `holdDuration`: 0.4 detik untuk lemparan kapur dan 0.5 detik untuk pukulan. Angka itu sementara, pengganti durasi animasi yang belum ada, dan bisa diubah di Inspector tiap behaviour.

Serangan juga menunggu `Aware`. Guru baru melempar kapur dan Satpam baru mengejar setelah musuh terlihat. Sebelum itu mereka cuma berkeliaran.

Susunan prefab:

- Guru: Brain, Wander, ChalkThrow. HP 400, damage 100, jarak serang 10, cooldown 2 detik, `holdRoamArea` aktif.
- Satpam: Brain, Chase, ArcMelee, Retreat. HP 500, damage 150, speed 2.4, cooldown 1.2 detik, mundur 0.8 detik.
- Osis: Brain, Wander, Support. HP 600, heal 100, buff +50 selama 6 detik, cooldown 4 detik, `holdRoamArea` aktif. `ArcMelee` dilepas dari prefab, jadi Osis murni support dan diam saat tidak ada yang bisa di-buff.

Angka yang tidak ada di GDD diisi default: speed Guru 2, Satpam 2.4, Osis 1.8, kecepatan kapur 11, cooldown kapur 2 detik, jarak serang Satpam 1.3, dan durasi buff 6 detik. Semuanya ada di `EnemyDataSO` dan bisa diubah tanpa buka prefab.

Damage mengalir lewat satu jalur untuk semua: `DamageInfo` ke `HealthComponent.TakeDamage`. Buff Osis mengubah `CombatStats.Damage`, dan setiap serangan membaca angka itu.

Satu kekurangan sementara: `Projectile` membedakan kawan dan lawan dengan mengecek `EnemyBrain`, bukan layer. Itu cukup untuk tiga musuh, tapi perlu diganti ke layer kalau jumlah musuh bertambah.

## 12. Narrative, menu, dan menang kalah

Kartu Kanban menyebut main menu flow, narrative system, dan win lose conditions, dan ketiganya bertemu di alur scene. Scene yang dipakai ada dua, yaitu `MainMenu` dan `Game` yang berisi block panjang, sementara `Result` dibuat sebagai panel di scene yang sama dan bukan scene baru.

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

Arizal juga punya klip dan state `TakeHit`, `Deadahh1`, dan `Deadahh2`. `TakeHit` kembali ke `Idle` setelah klip selesai; kedua klip kalah tidak loop dan menahan pose akhir tanpa transisi otomatis. Pemicu hit dan kalah tetap ditangani integrasi gameplay. Frame 44 pada sumber Arizal tidak bertag, jadi tidak masuk klip.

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
3. Hari 4 sampai 6: Scientia, Osis, block dan gate, UI, narrative, dan audio. Sprite asli masuk bertahap.
4. Hari 7 sampai 8: balancing, playtest, build WebGL, dan perbaikan.

Placeholder dipakai sampai art jadi, dan placeholder harus jelas terlihat placeholder (kotak putih, bukan art tiruan), supaya tidak ada yang mengira itu versi final.

## 16. Camera dan Block

Bagian ini belum diimplementasi. Isinya kesepakatan sebelum kode kamera ditulis, karena kamera yang salah bikin semua tuning gameplay di atasnya ikut salah.

### Kamera satu sumbu

Kamera hanya bergerak di sumbu X. Kedalaman player di sumbu Y sudah diurus programmer lain lewat scale, jadi kamera tidak perlu ikut naik turun dan `anchorY` dikunci ke satu nilai.

`CameraFollow` punya tiga keadaan:

1. **Follow dengan dead zone.** Dead zone dihitung sebagai persentase lebar layar, default 35 persen dari kiri dan 35 persen dari kanan, sehingga 30 persen di tengah adalah area bebas. Selama player di area itu kamera diam. Begitu player keluar dari field, kamera bergeser sampai player kembali ke tengah, lalu berhenti lagi. Jadi player tidak selalu menempel di tengah, hanya setelah keluar dari batas.
2. **Lock.** Saat encounter aktif, kamera berhenti di `anchorX` block dan mengabaikan dead zone. Player tetap bisa berjalan, tapi geraknya ditahan di dalam kotak pandang kamera supaya tidak keluar layar.
3. **Clamp.** Kamera tidak boleh melewati ujung block. Kalau block lebih sempit dari layar, kamera ditaruh di tengah block.

Perpindahan memakai `SmoothDamp` dengan `smoothTime` default 0.2 detik, jadi lock, unlock, dan follow memakai satu pengaturan yang sama.

### Block dan aktivasi

Level disusun dari block berurutan yang disimpan di `BlockSO` dan `LevelSO`, dan ukuran block bebas. Tiap `BlockSO` menunjuk satu prefab isi block, lalu `BlockRunner` menata semuanya mulai dari x 0: prefab di-instance, lebarnya diukur dari bounds renderer, dan tepi kirinya ditempel ke ujung block sebelumnya. Dari situ `minX`, `maxX`, dan `anchorX` dihitung sendiri, jadi tidak ada angka batas yang perlu diisi manual dan tidak ada array root yang harus diurutkan.

`anchorX` dihitung dari `maxX` dikurangi setengah lebar layar, ditambah `anchorOffset`. Dengan `anchorOffset` 0, kamera berhenti di ujung kanan block, tepat di area musuh muncul. Satu block di scene uji lebarnya dua layar, sekitar 36 unit pada camera size 5 dan rasio 16:9.

Musuh tidak ditaruh langsung di scene dan tidak juga diisi sebagai angka di SO. Posisinya ditaruh di dalam prefab block sebagai `EnemySpawnPoint`, satu marker untuk satu musuh, dan tiap marker menyimpan prefab musuh yang akan muncul di titik itu. Dengan begitu posisi diatur dengan menggeser marker di Scene view, bukan dengan menebak koordinat, dan satu block bisa berisi campuran Guru, Satpam, dan Osis.

`BlockRunner` membaca semua marker di dalam block saat block aktif, membuat instance musuhnya, lalu menghapusnya saat block ditinggalkan. Marker tidak digambar saat Play karena tidak punya renderer, tapi di Scene view muncul sebagai bulatan oranye, dan berubah merah kalau prefab musuhnya belum diisi. Block yang sudah clear ditandai dan tidak pernah spawn lagi. Di scene hanya tersisa ground, latar, dan player. `BlockRunner` memegang indeks block aktif, menyalakan block di jendela satu langkah ke depan dan ke belakang, lalu mematikan sisanya. Block yang sudah clear di belakang tetap mati dan tidak pernah dinyalakan lagi. Block yang keluar dari jendela aktivasi tidak langsung dimatikan. Ada dua syarat yang harus terpenuhi: jeda minimum `deactivateDelay` 0.5 detik, dan kamera sudah benar-benar berhenti. Status berhenti itu datang dari `CameraFollow.IsSettled`, yang mengecek kecepatan geser di bawah 0.05 dan posisi sudah sampai tujuan. Kalau kamera masih bergerak, block menunggu, dengan batas `deactivateTimeout` 2 detik supaya block tidak menggantung selamanya saat player terus berjalan. Musuh di block itu ikut dihapus saat block benar-benar dimatikan, jadi tidak ada yang hilang lebih dulu.

Yang dimatikan itu `SetActive(false)`, bukan `Destroy`. Hasil optimasinya sama untuk gameplay karena Update, physics, dan Animator berhenti, tapi objeknya masih bisa dipakai lagi saat debug atau restart. Kalau nanti memori masih berat karena texture dan audio, jalur berikutnya adalah additive scene per block dengan `UnloadSceneAsync`. Jalur itu tidak dipakai sekarang karena menambah kerumitan loading dan di WebGL rawan jeda.

### Blocker block

Block baru tidak terbuka hanya karena player menyentuh ujung block. Syaratnya dua: player sudah di ujung block, dan tidak ada musuh hidup di block itu. Block yang masih punya musuh hidup juga tidak dimatikan, supaya musuhnya tidak ikut terhapus sebelum dibunuh.

Batas gerak player punya dua sumbu, dan dua-duanya dikendalikan benda berbeda. Sumbu X dipegang `PlayerBoundsGate` dari batas block. Sumbu Y dipegang `DepthArea` lewat `CharacterMovement2D.stayInsideArea`, yang memotong kecepatan supaya posisi berikutnya tidak keluar dari kotak area. Kotak itu juga menentukan skala karakter, jadi mengubah tingginya sekaligus mengubah seberapa cepat karakter mengecil saat menjauh.

Nilai sekarang: `DepthArea (Copy)` berukuran 240 x 4 di posisi (4, 0), jadi player bisa bergerak di Y -2 sampai 2. Baris musuh sekarang mengikuti area itu: atas -1.9, tengah -2.92, bawah -3.94, jadi semua musuh berdiri di lantai yang sama dengan player.

`EnemyBrain` juga membaca `DepthArea` dan memotong kotak roaming serta batas tempurnya ke dalam area lantai. Jadi kalau `DepthArea` digeser lagi, musuh ikut menyesuaikan sendiri dan tidak ada yang jalan keluar lantai.

`PlayerBoundsGate` sekarang menggambar gizmo batas gerak: isian hijau tipis untuk kotak area, garis biru di batas atas, garis kuning di batas bawah, panah dari player ke kedua batas, dan garis putih untuk batas kiri kanan block saat Play. Gayanya mengikuti gizmo dead zone di `CameraFollow`.

Batas gerak dipasang ke player lewat `PlayerBoundsGate`, satu komponen kecil yang menggeser `Rigidbody2D` kembali ke dalam batas di `FixedUpdate`. Ini perlu karena `PlaceholderWalker` punya batas sendiri, sedangkan player asli memakai `CharacterMovement2D` yang tidak tahu soal block. Saat encounter aktif, batasnya mengikuti kotak pandang kamera, jadi player tidak bisa keluar layar. Setelah musuh habis, batasnya kembali selebar block.

### Animasi karakter

Clip animasi dari `AsepriteSetupBuilder` disambungkan lewat `Tools > School the Teach > Setup Character Animators`. Menu itu menambah parameter dan transisi ke keempat controller, memasang `Animator` dan `ActorAnimator` di prefab musuh, lalu mengubah player di scene jadi prefab `Assets/Prefabs/Character/Player_Arizal.prefab`.

Parameter yang dipakai: `Speed` (float) untuk memilih Idle atau Walk, dan trigger `Dash`, `Throw`, `Think`, `Attack`. Guru memakai trigger `Attack` dengan nilai `Throw`, karena state-nya bernama `ThrowChalk`.

`ActorAnimator` membaca keadaan gameplay, bukan input. Untuk player sumbernya `CharacterMovement2D.MoveDirection`, `CharacterDash2D.IsDashing`, `ProjectileAttack.IsReady`, dan `ScientiaAbility.IsActive`. Untuk musuh, kecepatan dibaca dari `ActorMotor2D.MoveInput`, bukan velocity, karena badan musuh kinematic dan digerakkan lewat `MovePosition` sehingga velocity selalu nol.

Animator player menempel di child `Player` yang punya `SpriteRenderer`, bukan di root, karena semua clip memakai path kosong yang berarti object milik Animator itu sendiri.

Collider musuh berupa kotak 0.55 x 1.35 dengan titik tengah 0.72 unit di atas kaki, bukan lingkaran kecil di titik kaki. Lingkaran lama hanya 0.4 radius dan duduk di kaki, jadi lemparan mendatar sering lewat tanpa mengenai apa pun.

Pose membidik memakai state `Point` dan ditahan selama tombol serang masih ditekan. `Point` sengaja tidak punya transisi keluar, dan clip-nya di-set tidak loop lalu dipotong sampai detik 1.175, jadi animasinya berhenti di Frame_28 dan bertahan di situ. `Throw` baru dipicu saat tombol dilepas. Mengubah arah bidik hanya membalik sprite, animasinya tidak diulang.

Ulti menang atas pose bidik. Kalau tombol serang masih ditahan saat ulti dimulai, bidikannya dibatalkan lewat `PlayerAttackInput.CancelAim` sehingga tidak ada lemparan, lalu animasi langsung pindah ke `Think`. Karena itu `Point` dan `Walk` punya transisi ke `Think`.

`ThinkIdle` berulang selama ulti masih jalan dan baru lepas ke `Idle` saat parameter bool `Thinking` jadi false, jadi animasinya tidak kembali berdiri di tengah brainstorming.

Urutan prioritas animasi saat menahan bidik: `Point` dulu, lalu `Dash` kalau dash dimulai, dan setelah dash selesai kembali ke `Point` kalau tombol masih ditahan. Karena itu controller punya transisi `Point -> Dash`, `Dash -> Point`, dan `Point -> Throw`.

Selama menahan tombol serang, `SpriteRenderer.flipX` mengikuti arah bidik di `LateUpdate`, supaya tidak dilawan oleh `CharacterMovement2D` yang mengubah arah hadap saat berjalan. Sprite aslinya menghadap kanan, jadi bidik ke kanan berarti `flipX` mati.

Karena `Point` bertahan, berputar arah cukup membalik sprite. Transisi yang ada hanya `Point -> Dash`, `Dash -> Point`, dan `Point -> Throw`.

Trigger `Think` hanya dikirim sekali per aktivasi ulti, kalau dikirim tiap frame state-nya tertahan dan tidak kembali ke Idle.

Musuh memakai pola yang sama. Serangan (`ThrowChalk` untuk Guru, `Attack` untuk Satpam, `Support` untuk Osis) bisa dipicu dari Idle maupun Walk, lalu kembali sendiri setelah animasinya habis. Tanpa transisi keluar itu, musuh yang sekali menyerang akan diam di frame terakhir selamanya. Osis memakai rantai `Support -> SupportIdle -> Idle`, dan trigger `Support` didaftarkan terpisah karena controller musuh lain tidak punya state itu.

Siklus walk Satpam dua kali lebih lambat dari musuh lain di file aslinya, jadi state Walk-nya diberi speed 2 supaya seragam.

## Kena hit dan mati

Player punya tiga state tambahan dari aset Arizal: `TakeHit`, `Deadahh1`, dan `Deadahh2`. Ketiganya bisa dipicu dari Idle, Walk, maupun Point, karena player bisa kena pukulan saat diam, jalan, atau sedang membidik. `TakeHit` kembali sendiri ke Idle, sedangkan kedua state mati sengaja tidak punya transisi keluar supaya pose terakhirnya bertahan.

Varian mati dipilih dari arah datangnya pukulan, bukan acak. `Health.LastHitFrom` menyimpan posisi sumber damage terakhir, lalu `ActorAnimator` membandingkannya dengan arah hadap sprite: kena dari depan jatuh ke belakang (`Deadahh1`), kena dari belakang jatuh ke depan (`Deadahh2`).

Panel kalah di `GameUi` diberi jeda `loseDelay` 1.2 detik. Tanpa jeda itu, panel menutupi animasi mati player yang baru berjalan.

Darah awal dibaca di `Start`, bukan `OnEnable`, karena `OnEnable` bisa jalan sebelum `Health.Awake` mengisi nilai awalnya. Kalau dibaca terlalu awal, nilai awalnya nol dan setiap damage dianggap heal sehingga animasi kena hit tidak pernah muncul.

## Animasi efek: kapur dan buff

Empat clip efek dari aset Guru dipakai lewat dua controller terpisah, bukan di controller karakter.

`Chalk_Animator` punya dua state: `Idle` (loop, kapur terbang) dan `Collide` (sekali, kapur pecah). Prefab `Chalk` memakainya lewat `Combat.Projectile`. Saat mengenai sasaran, projectile memicu `Collide` lalu menghapus dirinya setelah `collideDelay` 0.3 detik. Kalau controller tidak punya state `Collide` (misalnya pesawat kertas milik player), projectile langsung hilang seperti sebelumnya.

Pengecekan state itu lewat daftar parameter Animator, bukan `Animator.HasState`. `HasState` butuh Animator yang sudah ter-bind ke controller, dan di frame pertama projectile belum ter-bind sehingga hasilnya selalu false.

Clip `Buff` dipakai sebagai animasi mati Guru. Isinya bukan aura lepas, tapi badan Guru beserta efek biru di sekitarnya, jadi tidak bisa ditempel sebagai anak ke musuh lain. Karena itu `Buff` jadi state di `Guru_Animator`, bukan prefab efek terpisah.

Alurnya: `ActorAnimator` mendengarkan `EnemyBrain.Health.Died`, lalu mengirim trigger `deathTrigger` (diisi `Buff` hanya untuk Guru). `deathDelay` di prefab Guru dinaikkan ke 1 detik supaya animasinya sempat tampil sebelum object-nya dihapus. Clip `Buff_Idle` belum dipakai karena sifatnya berulang.

Animasi Hit dan Dead belum ada di file aseprite mana pun. Total frame per karakter: Arizal 32, Guru 16, Satpam 16, Osis 25, dan semuanya sudah terpakai oleh clip yang ada.

### Serangan player

Pesawat kertas tidak lagi dibatasi jarak. Projectile terbang lurus sampai mengenai target, dan kalau tidak mengenai apa pun hilang setelah `lifetime` 3 detik (36 unit pada kecepatan 12). Batas waktu dipakai, bukan batas jarak, supaya lemparan tetap terasa "dilempar" dan tidak menggantung selamanya.

Panah bidik memanjang mengikuti jarak kursor, dari `minAimLength` 1.5 sampai `ProjectileAttack.Range` 6. Jadi panjang panah menunjukkan seberapa jauh bidikan saat ini, bukan jarak serang.

Titik lempar (`ThrowPoint`) ada di tengah badan player, bukan di kepala. Offset-nya 0 pada sumbu Y, dan `ProjectileAttack.ThrowOrigin` membaca titik itu.

### HUD gameplay

HUD dari Darith disalin utuh ke scene lewat `Tools > School the Teach > Integrate HUD`, dijalankan di scene yang sedang terbuka. Canvas-nya jadi `GameplayHudCanvas` dengan sortingOrder 10, jadi panel pause (100) dan trivia (50) tetap di atasnya. Scene sumber dibuka additive lalu ditutup tanpa disimpan.

Isinya: health bar, skillset, bar brainstorm, dan cheatsheet. Grup uji milik Darith dibuang, `TestHudCanvas` lama dimatikan.

Keempat widget itu tidak membaca data game, jadi ada tiga jembatan kecil di `Script/Test/`:

- `PlayerHealthLink` menyamakan HP bar dengan `Health` player. Angka di bar tetap dipakai untuk animasi, tapi sumbernya `Health`.
- `SkillsetLink` memicu cooldown ikon dari `CharacterDash2D.IsDashing` dan `ProjectileAttack.IsReady`, dan mematikan input tes di UI supaya ikon tidak menghitung sendiri.
- `ScientiaBarLink` menjadikan bar brainstorm sebagai tampilan dari `ScientiaAbility`. Tombol di bar dimatikan, `chargeDuration` mengikuti cooldown ulti, `activeDuration` mengikuti durasi minigame.

Escape dipakai dua tempat: menutup cheatsheet dan membuka pause. `GameUi` mengecek dulu apakah overlay catatan sedang terbuka.

### Susunan 6 block

Level sekarang `Level_6.asset` dengan 6 block, disusun lewat `Tools > School the Teach > Setup Blocks`. Lebar tiap block 38.4 unit: dua potong latar `Background_v4` (19.2 unit per gambar pada 100 piksel per unit) ditempel bersebelahan, jadi tidak ada lagi sprite zebra.

Isi tiap block, koordinat x dihitung dari tepi kiri block, y 1.2 atas, 0 tengah, -1.2 bawah:

- Block 1: 3 Guru di satu kolom, atas tengah bawah.
- Block 2: 3 Guru di belakang, 2 Guru di depannya pada baris atas dan bawah.
- Block 3: 2 Guru di belakang, 2 Satpam di depannya.
- Block 4: 4 Satpam, dua kolom atas bawah.
- Block 5: 2 Osis di belakang atas dan bawah, 3 Guru di depannya.
- Block 6: baris belakang atas 1 Osis dan 1 Guru, baris bawah 1 Osis dan 1 Guru, 2 Satpam di depan.

Builder lama `Build Camera Test` masih membuat 3 block dengan latar zebra, jadi sekarang diberi peringatan sebelum jalan. Sumber kebenaran susunan level adalah `Setup Blocks`.

### Latar block

Zebra yang dulu satu gambar untuk seluruh level sudah diganti. Tiap prefab block sekarang punya `Background` berisi dua potong sprite latar kelas, masing-masing selebar setengah block dan setinggi layar. Dua potong dipakai supaya rasio gambar tidak gepeng saat menutupi 36 unit.

### Ulti Scientia

Space memicu `ScientiaAbility` di root player. Urutannya: `TimeDirector.SetTimeScale(0.1)`, input player dimatikan, `TriviaPanel` dibuka selama 10 detik, tiap jawaban benar menambah satu orb ke `WonderOrbRing`, lalu setelah waktu habis orb ditembakkan beruntun dan cooldown 8 detik mulai dihitung.

`TriviaPanel` memakai unscaled time, jadi timer dan animasinya tetap jalan saat dunia melambat. Konsekuensinya pause tidak boleh dibuka selama minigame, karena timernya akan terus turun walau `timeScale` 0. `GameUi` menolak pause dalam keadaan itu.

`WonderOrbRing` harus jadi anak player karena mencari pemilik lewat `GetComponentInParent<IDamageable>`. Target dipilih dari `Physics2D.OverlapCircleAll` radius 10 dan diurutkan dari yang terdekat.

Pemasangan di scene lewat `Tools > School the Teach > Setup Scientia`, dan aman dijalankan ulang.

### Musuh terlihat

Lock dipicu oleh dua hal: player sudah masuk block, dan ada musuh hidup di dalam kotak pandang kamera. Kotak pandang diambil dengan mengubah viewport kamera ke koordinat world, jadi patokannya benar-benar layar. Pengecekan tidak dilakukan tiap frame, cukup saat player masuk block baru dan saat jumlah musuh berubah.

### Player tidak bisa balik

Setelah block clear, batas kiri ikut naik ke tepi kiri kamera saat lock dilepas, dan batas itu tidak pernah turun lagi. Player jadi tidak bisa balik ke area yang sudah dilewati, dan kamera juga tidak bisa ke kiri dari titik itu, jadi tidak ada layar kosong yang perlu digambar.

### Alat uji kamera

Sebelum art dan combat masuk, kamera diuji dengan rangkaian kecil:

- Placeholder player berupa kotak, hanya bergerak di sumbu X, tanpa animasi.
- Tiga block berurutan, masing-masing dengan dua musuh di ujung block.
- Satu tombol di layar untuk membunuh semua musuh di block aktif, supaya lock dan unlock bisa dicoba tanpa menunggu combat jadi.
- Latar bergaris zebra di belakang semua objek, supaya pergeseran kamera langsung kelihatan tanpa harus menebak dari posisi player.
- Menang dan kalah masih sementara, tapi sudah bisa dilihat: `[Game] WIN` dan `[Game] LOSE` masuk Console, panel HUD berubah jadi `WIN` atau `LOSE`, dan player berhenti bisa bergerak supaya hasilnya jelas. `BlockRunner` menyimpan `HasWon` dan `HasLost` yang nanti dipakai layar hasil.
- Tombol H mengurangi HP player 500, dipakai untuk mencoba kondisi kalah tanpa menunggu combat jadi.
- Tombol itu hanya untuk uji dan dihapus sebelum build.

`CameraFollow` menggambar dead zone langsung di Scene view lewat Gizmos: dua garis merah, area bebas di antaranya, dan dua panah ke dalam seperti ilustrasi. Warnanya bisa diubah, dan gambarannya bisa dimatikan lewat centang `drawGizmos` kalau Scene view mulai penuh.
