using UnityEngine;
using TMPro;

public class DiplomaCertificateUI : MonoBehaviour
{
    [Header("Referensi Teks Sertifikat")]
    [Tooltip("Tarik objek TMP_Text yang berisi teks sertifikat/diploma ke sini.")]
    public TMP_Text certificateText;

    [Header("Pengaturan Nama Player")]
    public string placeholder = "{PLAYER_NAME}";
    public string defaultPlayerName = "Arizal";

    [Tooltip("Key PlayerPrefs tempat nama pemain disimpan (jika menggunakan PlayerPrefs).")]
    public string playerPrefsKey = "PlayerName";

    // Opsional: bisa diisi langsung dari script input nama di awal game
    public static string SessionPlayerName = "";

    private string rawTemplate;
    private bool isTemplateCached = false;

    void Awake()
    {
        CacheTemplate();
    }

    void OnEnable()
    {
        CacheTemplate();
        RefreshCertificateText();
    }

    private void CacheTemplate()
    {
        if (isTemplateCached || certificateText == null) return;
        rawTemplate = certificateText.text;
        isTemplateCached = true;
    }

    public void RefreshCertificateText()
    {
        if (certificateText == null) return;

        string activeName = ResolvePlayerName();
        certificateText.text = rawTemplate.Replace(placeholder, activeName);
    }

    private string ResolvePlayerName()
    {
        // 1. Cek variabel static sesi terlebih dahulu
        if (!string.IsNullOrWhiteSpace(SessionPlayerName))
        {
            return SessionPlayerName.Trim();
        }

        // 2. Cek PlayerPrefs jika nama disimpan lewat PlayerPrefs
        if (!string.IsNullOrEmpty(playerPrefsKey) && PlayerPrefs.HasKey(playerPrefsKey))
        {
            string savedName = PlayerPrefs.GetString(playerPrefsKey);
            if (!string.IsNullOrWhiteSpace(savedName))
            {
                return savedName.Trim();
            }
        }

        // 3. Fallback ke "Arizal" jika langsung tes dari scene Gameplay
        return defaultPlayerName;
    }
}