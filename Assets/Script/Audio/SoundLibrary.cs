using UnityEngine;

[CreateAssetMenu(fileName = "NewSoundLibrary", menuName = "Audio/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [System.Serializable]
    public class SfxEntry
    {
        public SfxID id;
        public AudioClip[] clips;
        [Range(0.1f, 1.5f)]
        public float volumeScale = 1f;
        public bool randomizePitch = false;
    }

    [System.Serializable]
    public class BgmEntry
    {
        public BgmID id;
        public AudioClip clip;
        [Range(0.1f, 1.5f)]
        public float volumeScale = 1f;
        public bool loop = true;
    }

    [Header("SFX Database")]
    public SfxEntry[] sfxList;

    [Header("BGM Database")]
    public BgmEntry[] bgmList;
}