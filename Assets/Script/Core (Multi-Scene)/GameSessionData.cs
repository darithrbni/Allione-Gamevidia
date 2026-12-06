using UnityEngine;

public static class GameSessionData
{
    private const string PLAYER_NAME_KEY = "PlayerName";
    private const string DEFAULT_NAME = "Arizal";

    private static string cachedPlayerName;
    private static bool isLoaded = false;

    public static string PlayerName
    {
        get
        {
            if (!isLoaded)
            {
                cachedPlayerName = PlayerPrefs.GetString(PLAYER_NAME_KEY, DEFAULT_NAME);
                if (string.IsNullOrWhiteSpace(cachedPlayerName))
                {
                    cachedPlayerName = DEFAULT_NAME;
                }
                isLoaded = true;
            }
            return cachedPlayerName;
        }
        set
        {
            cachedPlayerName = string.IsNullOrWhiteSpace(value) ? DEFAULT_NAME : value.Trim();
            isLoaded = true;
            PlayerPrefs.SetString(PLAYER_NAME_KEY, cachedPlayerName);
            PlayerPrefs.Save();
        }
    }
}