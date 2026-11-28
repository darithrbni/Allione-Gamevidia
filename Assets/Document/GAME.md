update 1 : 28 Nov 2026 07:42

# School the Teach: brief untuk AI

Dokumen ini untuk AI agent ([CC], Cursor, Copilot) yang ikut menulis di project ini. Isinya penjelasan game, aturan main, dan aturan teknis yang wajib diikuti. Struktur kode yang lebih detail ada di `Assets/Document/ARCHITECTURE.md`.

## Game ini apa

Judulnya School the Teach, temanya Back to Basics. Bentuknya 2D beat em up pixel art, dibuat di Unity 2022.3.62f3 dengan URP 2D, dan harus jalan di PC maupun WebGL.

Ceritanya tentang Arizal, siswa SMP yang gagal di pelajaran dasar. Saat teman seangkatannya wisuda, ia tertahan di kelas, lalu Kepala Sekolah memberinya satu kesempatan lewat Ujian Spesial. Ia harus menerobos koridor yang dijaga Guru, Satpam, dan OSIS sampai tiba di Gedung Wisuda, dengan pengetahuan dasar sebagai senjata.

## Core loop

Satu putaran permainan berjalan seperti ini. Arizal belajar di perpustakaan, lalu bertarung dengan karyawan sekolah yang menghadang. Di dalam pertarungan ia melempar pesawat kertas untuk memberi damage, dan saat keadaan mendesak ia melakukan brainstorming untuk mengumpulkan Wonder Orb. Setelah lawan di satu ruas koridor habis, map bergeser ke kanan, dan putaran yang sama berulang sampai ia masuk ke Gedung Wisuda.

## Angka yang sudah dikunci

Semua angka di bawah ini datang dari GDD, dan kalau ada yang perlu diubah, yang diubah adalah datanya, bukan script-nya.

Player:

- HP Arizal 1000, dan angka itu yang dipakai di semua perhitungan damage yang masuk.
- Movement 4 arah dengan WASD atau panah, dan ada kedalaman karena koridor bisa dinaiki dan dituruni.
- Dash ada di tombol Shift dengan cooldown 2 detik, immune selama dash, dan default durasinya 0.2 detik.
- Paper Airplane ada di klik kiri, damage 200, cooldown 1 detik, dan dilempar ke arah cursor.
- Scientia potentia est ada di tombol Q, melambatkan dunia selama 10 detik sementara player menjawab soal. Satu jawaban benar menghasilkan satu Wonder Orb, satu orb bernilai 150 damage, dan cooldown-nya 8 detik.

Musuh:

Musuh terdiri dari tiga tipe. Guru punya HP 400 dan damage 100, menyerang dari jarak jauh dengan melempar kapur, dan peluangnya 50 persen ke kiri serta 50 persen ke arah player. Satpam punya HP 500 dan damage 150, mengejar player lalu memukul dengan area 1/4 lingkaran sebelum mundur dan mengulang. Osis punya HP 600 dengan heal 100 dan buff damage +50, dan tiap 4 detik ia menyembuhkan serta memberi buff ke musuh terdekat. Ketiganya bergerak random ke 4 arah tanpa keluar border map, dan gerakan vertikalnya lebih sering daripada horizontal.

## Aturan main

Kemenangan ditentukan oleh posisi, bukan oleh jumlah musuh. Player menang kalau sampai di Gedung Wisuda, dan kalah kalau HP-nya habis, sehingga pertarungan di koridor berfungsi sebagai penghalang dan bukan syarat mutlak.

Damage hanya lewat satu jalur, yaitu `DamageInfo` ke `IDamageable.TakeDamage`, dan tidak ada pengurangan HP secara langsung. Kalau nanti ada efek yang perlu mengurangi HP tanpa melewati jalur itu, efek tersebut tetap harus membungkus dirinya sebagai DamageInfo supaya hit stop, audio, dan HUD ikut jalan tanpa pengecualian. Immunity dash menahan semua damage selama durasinya, jadi dash bisa dipakai untuk melewati serangan kapur atau pukulan Satpam.

Cooldown ability dihitung mulai setelah ability selesai, bukan saat tombolnya ditekan. Ini penting untuk Scientia yang berlangsung 10 detik dengan cooldown 8 detik, karena kalau dihitung sejak tombol ditekan, cooldown-nya sudah habis sebelum minigame kelar.

Musuh yang mati menjatuhkan Wonder Orb ke wallet player, dan orb itu dipakai sebagai ammo, bukan sebagai currency upgrade.

## Aturan teknis untuk AI yang menulis kode di sini

Aturan berikut lahir dari dua masalah yang paling sering muncul di project Unity kecil, yaitu angka yang tersebar di banyak script dan kode yang saling memanggil langsung antar sistem.

1. Angka gameplay tidak boleh ditulis di dalam script. Taruh di ScriptableObject atau field `[SerializeField]` yang bisa diubah di Inspector.
2. Satu MonoBehaviour satu file, dan nama file sama dengan nama class.
3. Namespace mengikuti folder: `SchoolTheTeach.Core`, `.Combat`, `.Actor`, `.Abilities`, `.Player`, `.Enemy`, `.Encounter`, `.UI`, dan `.Narrative`.
4. Antar sistem bicara lewat `EventBus`, bukan `GetComponent` silang atau singleton baru. Satu sistem cukup punya satu pintu masuk publik.
5. Ability baru dibuat sebagai `AbilitySO` baru, bukan sebagai cabang `if` baru di `PlayerBrain`.
6. Musuh baru cukup prefab baru dan `EnemyDataSO` baru, selama perilakunya masih sama dengan salah satu brain yang ada.
7. Jangan menambah package UPM tanpa izin. Project ini 2022.3 dan harus tetap bisa build WebGL.
8. Jangan mengedit scene atau folder anggota tim lain. Boleh dibaca untuk memastikan asetnya ada, tapi tidak boleh dipakai sebagai sumber copy.
9. Placeholder harus kelihatan sebagai placeholder, misalnya kotak putih. Jangan dibuat mirip art final.
10. Nama state Animator wajib mengikuti daftar di `ARCHITECTURE.md` bagian 14.
11. Comment ditulis seperlunya dan hanya untuk hal yang tidak terbaca dari kode, isinya alasan, bukan pengulangan baris di bawahnya.
12. Sebelum menyatakan pekerjaan selesai, pastikan compile 0 error, Console 0 error, dan gameplay yang berubah sudah dicoba di Play Mode.
13. Setiap keputusan yang diganti dicatat di `Assets/Document/ARCHIVED.md`, lengkap dengan isi lama dan alasannya, supaya tim lain tahu kenapa angka atau aturannya berubah.

## Yang belum diputuskan, jangan dikarang

- Kapan Wonder Orb ditembakkan, apakah tiap jawaban benar atau dikumpulkan dulu lalu ditembakkan saat timer habis.
- Cooldown lempar kapur Guru, jarak serang dan durasi mundur Satpam, durasi buff Osis, damage Osis, dan speed ketiga musuh.
- Struktur level final. Sementara dipakai satu scene panjang dengan room di dalamnya.
- Fungsi Wonder Orb di luar ammo.

Kalau butuh angka yang tidak ada di daftar ini, tanya dulu ke designer. Jangan diisi sendiri lalu dianggap final. Kalau di tengah pengerjaan ada angka yang harus diubah, ubah datanya di ScriptableObject lalu catat perubahannya di dokumen ini supaya tim lain tidak memakai angka lama.

## Di mana apa

Kalau perlu mencari sesuatu, pakai urutan folder di bawah ini dan jangan membuat folder baru dengan nama sendiri.

- `Assets/Document/ARCHITECTURE.md`: struktur kode, alur, dan keputusan.
- `Assets/Script/<Sistem>/`: kode per sistem.
- `Assets/Script/SOScript/`: file `.asset` hasil ScriptableObject.
- `Assets/Editor/`: tool editor, menunya di `Tools > School the Teach`.
- `Assets/Scene/<Nama> Scene/`: scene per orang, satu pemilik per folder.
- `Assets/Asset/`: sprite, audio, dan UI.