# Handoff VFX gameplay: kapur dan buff

**Branch:** `Aditya's-Branch`. Klip Aseprite sudah diimpor dan diperiksa di Unity. **Pemasangan prefab, Animator Controller efek, dan trigger gameplay di bawah ini adalah panduan integrasi, belum diterapkan ke game.**

## Aset yang siap dipakai

| Tag sumber `Guru.aseprite` | Klip Unity | Frame | Durasi | Loop |
| --- | --- | ---: | ---: | --- |
| `Chalk Idle` | [`Guru_Chalk_Idle`](../Prefabs/AnimatedSprites/Clips/Guru_Chalk_Idle.anim) | 8 | 0,80 dtk | Ya |
| `Chalk Collide` | [`Guru_Chalk_Collide`](../Prefabs/AnimatedSprites/Clips/Guru_Chalk_Collide.anim) | 4 | 0,30 dtk | Tidak |
| `Buff` | [`Guru_Buff`](../Prefabs/AnimatedSprites/Clips/Guru_Buff.anim) | 6 | 0,90 dtk | Tidak |
| `Buff Idle` | [`Guru_Buff_Idle`](../Prefabs/AnimatedSprites/Clips/Guru_Buff_Idle.anim) | 2 | 0,30 dtk | Ya |

Keempat klip mengubah `SpriteRenderer.sprite` pada GameObject yang sama dengan Animator. Sprite memakai 32 PPU dan filter Point. Untuk ekstraksi ulang, pilih **Tools → School the Teach → Setup Guru Effects**. Menu itu tidak memasang efek ke prefab atau menambah state pada Animator badan Guru. Frame 36 sumber tidak bertag dan tidak diekstrak sebagai efek.

## Sebelum dan sesudah

![Empat perbandingan sebelum dan sesudah: kapur terbang, benturan, awal buff, dan buff aktif di Satpam](GuruEffects_BeforeAfter.png)

Kolom kiri memakai sprite placeholder kapur dari prefab dan Satpam tanpa overlay. Kolom kanan dirender di Unity dengan memilih frame dari klip impor yang sebenarnya. Ini contoh visual di scene uji terisolasi, bukan tangkapan gameplay atau bukti trigger sudah terhubung.

## Pasang di prefab dan hubungkan ke gameplay

### Kapur: terbang → bentur → hilang

1. Di [`Chalk.prefab`](../Asset/Placeholder/Chalk.prefab), pertahankan root proyektil dan logika hit. Ganti tampilan placeholder dengan child `Visual` berisi `SpriteRenderer` dan Animator; state default memakai `Guru_Chalk_Idle`. Jangan biarkan renderer placeholder ikut tampil. Pertahankan rotasi root yang sudah disetel `Projectile.Launch()`.
2. Pivot sumber masih mengacu ke kaki Guru. Untuk skala visual `1` dan 32 PPU, mulai dengan **`Visual.localPosition.y = -1.25`** supaya art kapur sejajar titik proyektil, lalu cek arah kiri/kanan dan diagonal. Koreksi child visual saja, bukan posisi root atau radius hit.
3. Di [`Combat/Projectile.cs`](../Script/Combat/Projectile.cs), jalur hit yang valid saat ini memanggil damage lalu langsung menghancurkan proyektil. Pada jalur tersebut, munculkan prefab efek bentur **terpisah** di posisi kontak, mainkan `Guru_Chalk_Collide` sekali, lalu lepaskan setelah selesai. Dengan begitu efek tidak ikut terhapus bersama proyektil. Jangan memicu impact juga saat umur proyektil habis kecuali memang diinginkan.

### Buff: muncul → bertahan → berhenti

1. Buat prefab visual buff dengan `SpriteRenderer` dan Animator sendiri. Pasang pada anchor kaki **sekutu penerima**, mengikuti transform-nya. Atur urutan render agar aura berada di belakang badan tanpa mengganggu Y-sorting antaraktor. Preview menggunakan Satpam sebagai contoh, bukan batasan target.
2. Di [`SupportBehaviour`](../Script/Enemy/SupportBehaviour.cs), picu visual ketika buff damage diterapkan pada target yang sama dengan `allyStats.AddDamageBuff(...)`. Mainkan `Buff` sekali, lalu gunakan exit time `1` dan durasi transisi `0` ke loop `Buff Idle`.
3. Saat buff diperbarui, perpanjang durasi visual yang sama, jangan spawn overlay bertumpuk. Hentikan visual saat buff berakhir atau penerima hilang. Ikuti masa aktif sebenarnya dari [`CombatStats`](../Script/Actor/CombatStats.cs), yang bisa memperpanjang waktu kedaluwarsa. Jika buff lebih pendek dari animasi masuk, matikan visual ketika gameplay buff berakhir.

**Keputusan visual terkait:** flash merah saat damage diterima dan efek musuh hilang dari bawah ke atas tetap bagian implementasi tim gameplay/render. Tidak ada sprite baru yang diperlukan untuk keduanya. Timing efek hilang perlu diselaraskan dengan kapan objek benar-benar dihapus.

## Checklist untuk playtest tim

- Kapur terlihat di arah kiri, kanan, dan diagonal tanpa posisi art meleset jauh dari titik hit.
- Satu hit valid memunculkan satu efek bentur, dan efek masih terlihat setelah proyektil terhapus.
- Buff muncul di penerima, mengikuti geraknya, tidak bertumpuk saat diperbarui, dan hilang saat buff habis atau penerima kalah.
- Animasi badan Guru `Idle`, `Walk`, dan `ThrowChalk` tetap memakai klip lama. Unity sudah memverifikasi bahwa referensi sprite ketiganya tetap valid setelah impor.
