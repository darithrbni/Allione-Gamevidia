# Arsip perubahan dokumen

Ini gunanya untuk archive apa yang keubah/kereplaced ama updated documen. Ditaro disini buat transparansi.

## Cara pakai

Entri lama tidak dihapus, dan entri baru ditambahkan di bagian paling atas supaya yang terbaru langsung terbaca. Tiap entri menyebut apa yang berubah, isi lama, isi baru, dan alasannya. Kalau perubahannya besar, versi lama disimpan utuh di `Archive/` lalu dirujuk dari entri. Salah ketik dan perbaikan kalimat kecil tidak perlu masuk, karena yang dicatat adalah keputusan dan isi.

## 5 Desember 2026

### Ulti Scientia masuk ke scene uji

- `Tools > School the Teach > Setup Scientia` memasang `TriviaPanel`, `OrbRing`, dan `ScientiaAbility` ke scene yang terbuka, dengan angka dari scene Ulti milik Dzakir.
- Space dikunci untuk ulti. `BrainstormBarUI` juga memakai Space, jadi selama keduanya ada di satu scene, satu tekan memicu dua hal. Dicatat sebagai TODO sampai HUD itu dipasang.
- Pause ditolak selama minigame berjalan, karena `TriviaPanel` memakai unscaled time sehingga timernya tetap jalan saat `timeScale` 0.
- `GameUi` sekarang memakai `TimeDirector`, dan menyimpan skala sebelum pause supaya resume dari tengah slowmo kembali ke 0.1, bukan 1.

### Pesawat kertas jadi berbasis waktu

- Sebelum: projectile hilang setelah menempuh jarak `range` 6 unit, dan panah bidik selalu sepanjang 6 unit.
- Sesudah: projectile terbang tanpa batas jarak dan hilang setelah 3 detik atau saat mengenai target. Panah bidik memanjang mengikuti jarak kursor, 1.5 sampai 6 unit.
- Titik lempar dipindah dari kepala (y 0.8) ke tengah badan (y 0).
- Alasan: jarak tetap membuat lemparan terasa pendek setelah arena melebar, dan panah yang panjangnya tetap tidak memberi informasi apa pun.

### Level jadi 6 block dengan latar kelas

- Sebelum: 3 block, latar zebra satu gambar untuk seluruh level, lebar block 36 unit.
- Sesudah: 6 block, latar `Background_v4` dua potong per block, lebar block 38.4 unit.
- Susunan musuh mengikuti GDD: 3 Guru, 5 Guru, 2 Guru 2 Satpam, 4 Satpam, 3 Guru 2 Osis, dan 2 Guru 2 Osis 2 Satpam.
- Level baru `Level_6.asset` dipasang ke `BlockRunner`.
- Alasan: block sekarang punya latar sendiri, jadi satu level tidak perlu gambar latar terpisah di scene, dan jumlah musuh per block bisa mengikuti GDD.

### HUD Darith digabung ke scene uji

- Scene baru `Assets/Scenes/Vierza's Scene/UI Integrated.unity`, salinan `CameraTest`, dipakai untuk penggabungan.
- HUD health bar, skillset, bar brainstorm, dan cheatsheet disalin utuh dari `UI Gameplay` lewat menu, bukan disusun ulang.
- `TestHudCanvas` dimatikan karena HP jadi dobel di layar.
- Tiga jembatan baru menyambungkan HUD ke gameplay, dan `ScientiaAbility` dapat method `Trigger()` publik.
- Zebra diganti latar kelas di tiap prefab block, dua potong per block supaya rasionya tidak gepeng.
- Alasan: HUD sudah fleksibel di sisi tampilan, tapi tidak punya akses ke data game, jadi jembatan adalah bagian terkecil yang menyambungkannya tanpa mengubah file Darith.

### Ancang-ancang serangan dan angka dash

- Sebelum: damage keluar di frame yang sama saat musuh masuk jarak serang, dan dash memakai durasi 0.15 detik dengan cooldown 0.5 detik.
- Sesudah: ada `windup` 0.3 detik untuk pukulan dan 0.35 detik untuk kapur, dan dash disamakan dengan GDD yaitu durasi 0.2 detik dengan cooldown 2 detik.
- Lemparan kapur yang tadinya selalu ke kiri arah dunia sekarang lurus ke sisi player, supaya tetap masuk akal kalau posisinya terbalik.
- Alasan: tanpa ancang-ancang serangan tidak bisa dibaca, dan dash 0.5 detik membuat player bisa menghindar terus tanpa risiko.

### Area musuh jadi per penempatan

- Sebelum: `holdRoamArea` hanya ada di `EnemyDataSO`, jadi setelannya berlaku untuk semua musuh tipe itu.
- Sesudah: `EnemySpawnPoint` punya `holdRoamArea` sendiri, dan nilai marker menang atas data. Osis di block 3 diam, Osis di block 2 tetap berkeliaran.
- Alasan: tidak semua Osis harus diam, jadi setelannya dipindah ke tempat penempatan, bukan ke tipe musuh.

### Balancing dan aturan area musuh

- Satpam `moveSpeed` 3.2 menjadi 2.4, supaya masih lebih cepat dari player 4.0 tapi tidak terlalu jauh.
- Guru `attackRange` 6 menjadi 10, kapur 9 menjadi 11. Sebelumnya guru baru melempar saat player sudah dekat, jadi lemparan 50 persen ke kiri jarang terpakai.
- Field baru `holdRoamArea` di `EnemyDataSO`. Kalau aktif, batas tempur memakai kotak roaming, bukan selebar block. Guru dan Osis memakainya, Satpam tidak.
- `SupportBehaviour` sekarang punya `DesiredMove` prioritas 40 yang mengembalikan nol selama tidak ada ally, jadi Osis diam saat tidak ada yang bisa di-buff.
- Collider ketiga prefab musuh jadi solid (`isTrigger` 0), karena sebelumnya player bisa menembus musuh.
- `Health` dapat `SetInvulnerable`, dan `DashImmunity` mengisi kebal selama dash. Proyektil yang mengenai target kebal tidak hancur, jadi tembus seperti di GDD.
- Alasan: semua ini hasil playtest, dan angkanya harus bisa diubah di Inspector tanpa ubah kode.

## 2 Desember 2026

### Block dikunci sampai musuh habis

- Sebelum: block berikutnya terbuka begitu player menyentuh ujung block, lalu block lama dimatikan setelah jeda 0.5 detik. Musuh yang belum dibunuh ikut terhapus, jadi kelihatan mati sendiri.
- Sesudah: block baru hanya terbuka kalau tidak ada musuh hidup di block aktif. Block juga tidak dimatikan selama masih ada musuh hidup di dalamnya.
- Batas gerak player sekarang dipasang ke player asli lewat `PlayerBoundsGate`, bukan cuma ke `PlaceholderWalker`. Sebelumnya player hasil copy tidak punya batas sama sekali, jadi bisa jalan lewat encounter.
- Alasan: musuh tidak boleh mati tanpa dibunuh, dan player tidak boleh melewati encounter yang belum selesai.

## 28 November 2026

### ARCHITECTURE.md dipindah lalu ditulis ulang

- Lokasi berubah dari `Docs/ARCHITECTURE.md` menjadi `Assets/Document/ARCHITECTURE.md`. Isinya sama saat dipindah.
- Setelah pindah, seluruh kalimat ditulis ulang mengikuti gaya humanizer Indonesia dengan register semiformal. Keputusan dan angka tidak berubah, hanya cara menulisnya.
- Versi lama disimpan di `Archive/ARCHITECTURE-v1.md`.
- Alasan: dokumen ini dipakai tim dan AI agent, jadi bahasanya dirapikan dulu sebelum jadi acuan.

### GAME.md dibuat

- File baru `Assets/Document/GAME.md`, isinya penjelasan game, aturan main, dan aturan teknis untuk AI agent.
- Sebelumnya aturan-aturan itu hanya ada di percakapan, jadi tidak bisa dibaca ulang oleh orang lain di tim.

### Kamera dan block disepakati

- Istilah Room diganti jadi Block di seluruh `ARCHITECTURE.md`, termasuk `RoomTrigger` menjadi `BlockTrigger` dan `LevelDataSO` menjadi `BlockSO` plus `LevelSO`.
- Kamera diputuskan bergerak di sumbu X saja dengan dead zone 35 persen kiri dan 35 persen kanan, `smoothTime` 0.2 detik, dan clamp per block. Sumbu Y dikunci karena kedalaman player diurus lewat scale oleh programmer lain.
- Optimasi block memakai jendela aktivasi `SetActive(false)`, bukan `Destroy`. Additive scene dicatat sebagai jalur upgrade kalau memori masih berat.
- Alat uji kamera ditambahkan ke rencana: placeholder kotak gerak X, tiga block, dan tombol kill untuk mencoba lock tanpa combat.
- Alasan: kamera dan block menentukan batas gerak, jadi keduanya harus disepakati sebelum kode kamera ditulis.

### Keputusan yang diganti

| Keputusan | Lama | Sekarang | Alasan |
|---|---|---|---|
| Pergerakan player | 2 jalur dengan lane tetap, hit kalau selisih Y kecil | Bebas pada X dan Y di dalam batas koridor | Slide Player Mechanic menyebut movement 4 arah dengan WASD atau panah |
| Penerima damage | Hurtbox dan KnockbackReceiver sebagai komponen terpisah | `IDamageable` di `HealthComponent`, knockback ditangani `ActorMotor2D` | Dua komponen itu tidak pernah dipakai sendiri, jadi digabung supaya tidak ada file tanpa isi |
| Ability pertama | `MeleeAbilitySO` | `DashAbilitySO` dan `ProjectileAbilitySO` | GDD tidak memuat serangan melee. Yang diminta dash dan paper airplane |
| Wallet | `PlayerWallet` di folder Player | `ResourceWallet` di folder Core | Ability butuh wallet, dan folder Abilities tidak boleh bergantung ke folder Player |
| Wonder Orb | Belum diputuskan, disimpan di wallet generik | Ammo, 150 damage per orb, hasil minigame Scientia | Slide Player Mechanic menyebut orb yang terkumpul ditembakkan ke musuh |
| Struktur level | 1 scene per area, pindah scene | 1 scene panjang berisi room, sementara | Belum diputuskan designer. Room tetap sama kalau nanti pilihannya berubah |
| Cooldown Scientia | 8 detik dihitung sejak tombol ditekan | 8 detik dihitung setelah minigame selesai | Durasi minigame 10 detik lebih panjang dari cooldown-nya |
| Input | Input System baru | Input Manager lama, dibungkus `PlayerInput` | Paket Input System belum terpasang, dan empat tombol tidak sepadan dengan satu package baru |
| Kamera | Cinemachine | Orthographic manual | Cinemachine belum terpasang di project |
| Dash | Belum ada angka | 0.2 detik, kecepatan 15, immune selama dash | GDD tidak menyebut durasi maupun jarak dash |

### Perilaku kamera diperbaiki setelah skenario block dijelaskan

- Dead zone berubah dari "kamera bergeser sebesar kelebihan player" menjadi "kamera membawa player balik ke tengah lalu berhenti". Alasannya, player memang harus berakhir di tengah setelah keluar field, bukan menempel di garis batas.
- Saat lock, player ditahan di dalam kotak pandang kamera, jadi tidak bisa keluar layar. Sebelumnya player bebas berjalan dan hanya kamera yang diam.
- Batas kiri setelah block clear sekarang memakai tepi kiri kamera saat lock dilepas, bukan batas kiri block. Jadi kamera dan player sama-sama tidak bisa balik ke area yang sudah lewat.
- Ukuran block ditetapkan dua layar (sekitar 36 unit pada camera size 5 dan rasio 16:9), dan musuh ditaruh di ujung block dengan `anchorX` di ujung kanan.
- Alasan: skenario asli menunjukkan player berhenti di tengah layar setelah melewati field, dan musuh muncul di akhir block.

### Musuh dipindah dari scene ke spawn runtime

- Sebelumnya enam musuh diletakkan langsung di scene oleh builder, lalu hanya dinyalakan dan dimatikan bersama block.
- Sekarang `BlockSO` menyimpan prefab musuh dan titik spawn, dan `BlockRunner` membuat instance saat block masuk jendela aktivasi, lalu menghapusnya saat block ditinggalkan.
- Alasan: objek yang tidak dipakai tidak perlu ada di scene sejak awal, dan jumlah serta posisi musuh jadi bisa diubah lewat data tanpa buka scene.

### Block ditata otomatis dari prefab

- `BlockSO` tidak lagi menyimpan `minX`, `maxX`, dan `anchorX`. Ketiganya sekarang dihitung saat runtime dari prefab block.
- Field baru `blockPrefab` berisi isi block, dan `anchorOffset` menggeser titik kamera saat lock kalau perlu.
- `BlockRunner` meng-instance prefab berurutan mulai x 0, mengukur lebar dari bounds renderer, lalu menempelkan tepi kiri block berikutnya ke ujung block sebelumnya.
- Array `blockRoots` di `BlockRunner` dihapus, karena root block dibuat sendiri oleh runner. Ini menghilangkan satu sumber bug, yaitu urutan array yang tidak cocok dengan `LevelSO`.
- Alasan: bikin block seharusnya cukup satu prefab dengan ukuran bebas, lalu dimasukkan ke daftar. Tidak perlu menghitung batas dan menata posisi manual.

### Kondisi menang kalah dan jeda matikan block

- Menang dan kalah ditambahkan sebagai `Debug.Log` dulu: `[Game] WIN` saat player menyentuh ujung block terakhir, `[Game] LOSE` saat HP player habis. Tombol H dipakai untuk mengurangi HP player 500 selama tahap uji.
- Block yang keluar dari jendela aktivasi menunggu dua syarat sebelum dimatikan: jeda minimum `deactivateDelay` 0.5 detik, dan kamera sudah berhenti menurut `CameraFollow.IsSettled`. Ada `deactivateTimeout` 2 detik sebagai batas kalau kamera tidak pernah berhenti.
- Awalnya hanya memakai timer tetap, dan hasilnya block kadang hilang saat kamera masih bergeser. Musuh di block itu ikut dihapus saat block dimatikan, bukan sebelumnya.
- Alasan: block yang hilang seketika terlihat jelas di layar, dan kondisi menang kalah perlu dibuktikan lebih dulu sebelum masuk UI.

### Spawn musuh jadi array per entri

- Sebelumnya satu `BlockSO` hanya punya satu `enemyPrefab` dan satu daftar `spawnPoints`, jadi semua musuh di block itu tipenya sama.
- Sekarang `BlockSO.spawns` berisi `EnemySpawn`, dan tiap entri punya prefab serta posisi sendiri.
- Alasan: satu block perlu bisa mencampur Guru, Satpam, dan Osis. Dengan satu prefab per block, tipe musuh tidak bisa divariasikan tanpa memecah block.

### Posisi musuh pindah dari SO ke marker di prefab block

- Sebelumnya posisi musuh diisi sebagai `Vector2` di `BlockSO`, dihitung dari tepi kiri block.
- Sekarang posisinya berupa `EnemySpawnPoint` di dalam prefab block. Tiap marker menyimpan prefab musuhnya sendiri.
- `BlockSO` tidak lagi punya daftar spawn, dan `EnemySpawn` dihapus.
- Alasan: menentukan posisi lewat angka di SO tidak praktis, karena tidak terlihat di layar. Dengan marker, posisi digeser langsung di Scene view, dan campuran tipe musuh dalam satu block tetap bisa.

### Sistem musuh dibangun ulang dengan komposisi behaviour

- Percobaan pertama memakai inheritance: `EnemyBrain` plus tiga turunan per tipe. Itu dibatalkan sebelum dipakai.
- Sekarang `EnemyBrain` hanya mengurus data, target, batas block, dan memilih gerakan. Serangan dan gerak spesifik ada di behaviour terpisah yang ditempel di prefab.
- Guru: Wander dan ChalkThrow. Satpam: Chase, ArcMelee, Retreat. Osis: Wander, Support, dan ArcMelee yang dimatikan selama masih ada musuh untuk di-buff.
- Alasan: menambah musuh keempat cukup menyusun ulang behaviour di prefab, tanpa mengubah brain dan tanpa menduplikasi kode wander atau HP.

### Area roaming musuh dibatasi kotak

- Sebelumnya musuh bisa berjalan sepanjang block, jadi geraknya terasa terlalu acak dan sering keluar dari area yang masuk akal.
- Sekarang `EnemyBrain` punya `roamSize`, kotak di sekitar titik spawn yang jadi batas gerak musuh. Kotak itu dipotong kalau melewati batas block, dan digambar di Scene view sebagai gizmo kuning.
- Alasan: batas gerak perlu terlihat saat menata level, bukan angka tersembunyi.

### Kotak roaming jadi area lembut, bukan pagar keras

- Sebelumnya batas motor memakai kotak roaming, jadi musuh berhenti di tepi kotak saat mengejar player. Itu membuat musuh terasa pasif.
- Sekarang kotak roaming hanya mengatur gerak berkeliaran: musuh berbalik di tepi, dan kembali ke tengah kalau keluar. Batas motor saat mengejar memakai batas block.
- `roamSize` juga pindah dari `EnemyBrain` ke `EnemySpawnPoint`, supaya area bisa diatur di prefab block walau musuhnya belum dipasang, dan tiap penempatan bisa beda ukuran.

### Gerak musuh dibagi dua fase

- Sebelumnya musuh hanya punya satu batas, sehingga tidak ada beda antara berkeliaran dan setelah melihat player.
- Sekarang `EnemyBrain.Aware` diisi `BlockRunner` saat musuh masuk layar. Sebelum aware, musuh terkurung di kotak roaming. Setelah aware, batas geraknya selebar block, tapi tetap memakai `WanderBehaviour` dengan bias vertikal 0.7.
- Serangan juga menunggu aware, jadi musuh tidak menembak atau mengejar dari luar layar.

### Musuh berhenti saat menyerang, dan prefab lama diperbaiki

- `ChalkThrowBehaviour` dan `ArcMeleeBehaviour` sekarang punya `holdDuration`. Selama waktu itu `EnemyBrain` memaksa gerak jadi nol, jadi musuh diam di tempat saat menyerang.
- `BlockRunner` sebelumnya berhenti menghitung begitu menemukan satu musuh yang terlihat, sehingga musuh lain tidak pernah diperbarui status `Aware`-nya. Sekarang semua musuh di block dihitung.
- Builder sekarang memeriksa prefab yang sudah ada: kalau tidak punya `EnemyBrain` atau behaviour yang diperlukan, prefab itu dibuat ulang. Sebelumnya prefab lama dipakai apa adanya, dan musuh tanpa behaviour akan diam.
- Alasan: satu musuh terlihat diam karena prefab lamanya belum punya behaviour.

### Kondisi menang dan kalah diberi status yang bisa dibaca

- `BlockRunner` sekarang menyimpan `HasWon` dan `HasLost`, bukan cuma menulis log.
- Saat salah satunya terjadi, player dibekukan lewat `PlaceholderWalker.SetFrozen`, dan panel HUD menampilkan `WIN` atau `LOSE`.
- Alasan: log saja tidak cukup untuk memastikan kondisi bekerja saat playtest, dan status ini nanti dipakai layar hasil.

### Catatan terbuka

- 16 file script skeleton dari percobaan pertama sudah dihapus dari `Assets/Script/`. Yang tersisa hanya bagian kamera dan alat ujinya, dan statusnya sudah diperbarui di `ARCHITECTURE.md` bagian 10.
- Alat uji memakai `TestTarget` sebagai pengganti `HealthComponent` sementara, supaya alat ujinya tidak bergantung pada file yang sudah dihapus. Komponen ini dibuang begitu combat asli masuk.
