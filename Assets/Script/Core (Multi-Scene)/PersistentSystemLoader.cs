using UnityEngine;

public static class PersistentSystemsLoader
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void InitSystems()
    {
        // 1. Muat otomatis SoundManager jika belum ada
        if (SoundManager.Instance == null)
        {
            GameObject soundPrefab = Resources.Load<GameObject>("Sound Manager");
            if (soundPrefab != null)
            {
                Object.Instantiate(soundPrefab);
            }
            else
            {
                Debug.LogWarning("[PersistentSystemsLoader] Prefab 'Sound Manager' tidak ditemukan di folder Resources!");
            }
        }

        // 2. Muat otomatis LoadingCanvas (SceneTransitionManager) jika belum ada
        if (SceneTransitionManager.Instance == null)
        {
            GameObject loadingPrefab = Resources.Load<GameObject>("Loading Canvas");
            if (loadingPrefab != null)
            {
                Object.Instantiate(loadingPrefab);
            }
            else
            {
                Debug.LogWarning("[PersistentSystemsLoader] Prefab 'Loading Canvas' tidak ditemukan di folder Resources!");
            }
        }
    }
}