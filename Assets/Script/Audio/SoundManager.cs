using UnityEngine;
using System.Collections.Generic;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Database Suara")]
    public SoundLibrary soundLibrary;

    [Header("Audio Sources")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;

    [Header("Volume Settings")]
    [Range(0f, 1f)] public float bgmVolume = 0.8f;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    private Dictionary<SfxID, SoundLibrary.SfxEntry> sfxDict;
    private Dictionary<BgmID, SoundLibrary.BgmEntry> bgmDict;
    private float currentBgmScale = 1f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        sfxDict = new Dictionary<SfxID, SoundLibrary.SfxEntry>();
        bgmDict = new Dictionary<BgmID, SoundLibrary.BgmEntry>();

        if (soundLibrary != null)
        {
            foreach (var entry in soundLibrary.sfxList)
            {
                if (!sfxDict.ContainsKey(entry.id))
                    sfxDict.Add(entry.id, entry);
            }

            foreach (var entry in soundLibrary.bgmList)
            {
                if (!bgmDict.ContainsKey(entry.id))
                    bgmDict.Add(entry.id, entry);
            }
        }

        bgmVolume = PlayerPrefs.GetFloat("BGMVolume", 0.8f);
        sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 1f);
        ApplyVolumes();
    }

    // Pemanggilan singkat dari script lain, aman walau SoundManager belum ada di scene.
    public static void Play(SfxID id)
    {
        if (Instance != null) Instance.PlaySFX(id);
    }

    // --- FUNGSI SFX ---
    public void PlaySFX(SfxID id)
    {
        if (sfxSource == null || soundDictCheck(sfxDict)) return;

        if (sfxDict.TryGetValue(id, out SoundLibrary.SfxEntry entry))
        {
            if (entry.clips == null || entry.clips.Length == 0) return;

            AudioClip clipToPlay = entry.clips[Random.Range(0, entry.clips.Length)];
            sfxSource.pitch = entry.randomizePitch ? Random.Range(0.92f, 1.08f) : 1f;
            sfxSource.PlayOneShot(clipToPlay, sfxVolume * entry.volumeScale);
        }
        else
        {
            Debug.LogWarning($"SfxID {id} belum didaftarkan di GameSoundLibrary!");
        }
    }

    // --- FUNGSI BGM (Langsung / Seamless) ---
    public void PlayBGM(BgmID id)
    {
        if (bgmSource == null || bgmDict == null) return;

        if (bgmDict.TryGetValue(id, out SoundLibrary.BgmEntry entry))
        {
            if (entry.clip == null) return;

            // Jika lagu yang sama sudah diputar, biarkan terus berjalan tanpa mengulang
            if (bgmSource.clip == entry.clip && bgmSource.isPlaying) return;

            currentBgmScale = entry.volumeScale;
            bgmSource.clip = entry.clip;
            bgmSource.loop = entry.loop;
            bgmSource.volume = bgmVolume * currentBgmScale;
            bgmSource.Play();
        }
        else
        {
            Debug.LogWarning($"BgmID {id} belum didaftarkan di GameSoundLibrary!");
        }
    }

    public void StopBGM()
    {
        if (bgmSource != null && bgmSource.isPlaying)
        {
            bgmSource.Stop();
        }
    }

    // --- PENGATUR VOLUME SETTINGS ---
    public void SetBGMVolume(float value)
    {
        bgmVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("BGMVolume", bgmVolume);
        ApplyVolumes();
    }

    public void SetSFXVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (bgmSource != null) bgmSource.volume = bgmVolume * currentBgmScale;
        if (sfxSource != null) sfxSource.volume = sfxVolume;
    }

    private bool soundDictCheck<TKey, TValue>(Dictionary<TKey, TValue> dict)
    {
        return dict == null;
    }
}