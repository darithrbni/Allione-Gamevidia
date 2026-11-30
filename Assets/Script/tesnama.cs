using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class PlayerNameTextInjector : MonoBehaviour
{
    [Tooltip("Kata kunci di dalam teks yang akan otomatis diganti dengan nama pemain")]
    public string placeholderToken = "{PLAYER_NAME}";

    void Start()
    {
        TMP_Text textComponent = GetComponent<TMP_Text>();
        if (textComponent == null) return;

        // Ambil nama dari GameSessionData (otomatis default ke "Arizal" jika testing langsung dari scene ini)
        string playerName = GameSessionData.PlayerName;

        textComponent.text = textComponent.text.Replace(placeholderToken, playerName);
    }
}