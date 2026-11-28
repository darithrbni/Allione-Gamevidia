# Arsip perubahan dokumen

Ini gunanya untuk archive apa yang keubah/kereplaced ama updated documen. Ditaro disini buat transparansi.

## Cara pakai

Entri lama tidak dihapus, dan entri baru ditambahkan di bagian paling atas supaya yang terbaru langsung terbaca. Tiap entri menyebut apa yang berubah, isi lama, isi baru, dan alasannya. Kalau perubahannya besar, versi lama disimpan utuh di `Archive/` lalu dirujuk dari entri. Salah ketik dan perbaikan kalimat kecil tidak perlu masuk, karena yang dicatat adalah keputusan dan isi.

## 28 November 2026

### ARCHITECTURE.md dipindah lalu ditulis ulang

- Lokasi berubah dari `Docs/ARCHITECTURE.md` menjadi `Assets/Document/ARCHITECTURE.md`. Isinya sama saat dipindah.
- Setelah pindah, seluruh kalimat ditulis ulang mengikuti gaya humanizer Indonesia dengan register semiformal. Keputusan dan angka tidak berubah, hanya cara menulisnya.
- Versi lama disimpan di `Archive/ARCHITECTURE-v1.md`.
- Alasan: dokumen ini dipakai tim dan AI agent, jadi bahasanya dirapikan dulu sebelum jadi acuan.

### GAME.md dibuat

- File baru `Assets/Document/GAME.md`, isinya penjelasan game, aturan main, dan aturan teknis untuk AI agent.
- Sebelumnya aturan-aturan itu hanya ada di percakapan, jadi tidak bisa dibaca ulang oleh orang lain di tim.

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

### Catatan terbuka

- 16 file script skeleton sudah ditulis sebelum arahan "arsitektur dulu". Statusnya masih menunggu keputusan, disimpan atau dihapus. Kalau dihapus, catat di sini juga.
