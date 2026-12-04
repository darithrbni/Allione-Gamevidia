# Titik pasang audio

Daftar lokasi di kode tempat SFX dan BGM seharusnya dipanggil. Semua pemanggilan lewat `SoundManager.Instance`, tidak perlu `AudioSource` baru di scene.

```csharp
SoundManager.Instance.PlaySFX(SfxID.NamaId);
SoundManager.Instance.PlayBGM(BgmID.NamaId);
SoundManager.Instance.StopBGM();
```

`SoundManager` ada di `Assets/Resources/Sound Manager.prefab`, hidup lintas scene, dan membaca clip dari `SoundLibrary`.

## Cara baca tabel

Nomor baris mengacu ke kondisi file saat dokumen ini ditulis (2 Desember 2026). Kalau file berubah, cari teks di kolom "Momen" untuk menemukan baris barunya.

Kolom "Pemilik" menandai file yang aman diedit. File bertanda nama anggota lain jangan diubah tanpa bilang ke yang punya, supaya tidak bentrok saat merge.

## Player

| File | Baris | Momen | SFX | Pemilik |
|---|---|---|---|---|
| `Script/Character/Combat/PlayerAttackInput.cs` | 50 | Pesawat kertas dilepas, `attack.TryAttack(...)` | `PlayerThrowPaper` | Dzakir |
| `Script/Character/Movement/CharacterDash2D.cs` | 72 | Dash mulai, `movement.StartForcedMove(...)` | `PlayerDash` | Dzakir |
| `Script/Character/Health/Health.cs` | 37 | Player kena damage, `HealthChanged?.Invoke()` | `Hurt` | Dzakir |
| `Script/Character/Health/Health.cs` | 40 | HP habis, `Died?.Invoke()` | `Died` | Dzakir |
| `Script/Character/Combat/Projectile.cs` | 72 | Pesawat kertas mengenai target, `target.TakeDamage(...)` | `ProjectileHit` | Dzakir |

Catatan: `CharacterDash2D` dan `Health` dipakai juga oleh NPC dan target latihan, jadi saring dulu kalau SFX-nya khusus player.

## Musuh

| File | Baris | Momen | SFX | Pemilik |
|---|---|---|---|---|
| `Script/Enemy/ChalkThrowBehaviour.cs` | 29 | Kapur lepas dari tangan, `shot.Launch(...)` | `EnemyThrowChalk` | Vierza |
| `Script/Enemy/ArcMeleeBehaviour.cs` | 49 | Tongkat diayun, setelah loop hit selesai | `EnemyBatonSwing` | Vierza |
| `Script/Enemy/SupportBehaviour.cs` | 35 | Osis selesai heal dan buff, sebelum `nextSupport` | `OsisSupport` | Vierza |
| `Script/Actor/HealthComponent.cs` | 47 | Musuh kena hit, `Damaged?.Invoke(info)` | `EnemyHurt` | Vierza |
| `Script/Actor/HealthComponent.cs` | 50 | Musuh mati, `Died?.Invoke()` | `EnemyDied` | Vierza |
| `Script/Combat/Projectile.cs` | 46 | Kapur atau proyektil mengenai target | `ProjectileHit` | Vierza |

`Combat/Projectile.cs` dan `Character/Combat/Projectile.cs` sama-sama punya momen "kena target". Pilih salah satu saja kalau mau satu suara untuk semua proyektil, karena dua-duanya bisa aktif di build yang sama.

## Alur dan UI

| File | Baris | Momen | SFX | Pemilik |
|---|---|---|---|---|
| `Script/Encounter/BlockRunner.cs` | 206 | Kalah, sebelum log `[Game] LOSE` | `GameLose` + `StopBGM()` | Vierza |
| `Script/Encounter/BlockRunner.cs` | 217 | Menang, sebelum log `[Game] WIN` | `GameWin` + `StopBGM()` | Vierza |
| `Script/Core/SceneTransitionManager.cs` | 52 | Tirai transisi mulai menutup | `UI_PaperSlide` | Darith |

BGM per scene sudah otomatis lewat `Script/Audio/SceneBGMStarter.cs` baris 11. Isinya cuma `sceneBGM` di Inspector, jadi tidak perlu kode tambahan untuk ganti lagu antar scene.

## Sudah terpasang

SFX UI berikut sudah memanggil `PlaySFX` sendiri, tidak perlu ditambah:

- `Script/UI/UIHoverEffect.cs` (hover dan klik)
- `Script/UI/MenuSlider.cs`, `NoteSlider.cs` (slide)
- `Script/UI/DodgeButton.cs`, `ExitConfirmation.cs` (slide)
- `Script/Narrative/ComicStrip.cs`, `VisualNovel.cs` (slide dan suara ketik)

## ID yang belum ada di enum

`SfxID` sekarang hanya berisi suara UI. ID berikut dipakai tabel di atas dan perlu ditambahkan dulu:

`PlayerThrowPaper`, `PlayerDash`, `Hurt`, `Died`, `EnemyThrowChalk`, `EnemyBatonSwing`, `OsisSupport`, `EnemyHurt`, `EnemyDied`, `ProjectileHit`, `GameWin`, `GameLose`

`BgmID` baru punya `MainMenu`. BGM koridor sekolah dan BGM layar hasil belum ada ID-nya.
