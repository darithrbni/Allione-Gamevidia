using UnityEngine;
using UnityEngine.Events;
using System.Text.RegularExpressions;
using TMPro;

public class NameInput : MonoBehaviour
{
    [Header("Referensi UI")]
    public TMP_InputField nameInputField;
    public TMP_Text warningText; // Teks merah peringatan di bawah kotak input

    [Header("Pengaturan Input")]
    public string defaultName = "Arizal";
    public int maxCharacters = 25;
    [Tooltip("Centang jika spasi antar kata diperbolehkan (misal: Arizal Pratama)")]
    public bool allowSpaces = true;

    [Header("Pesan Peringatan (Warning)")]
    public string warningMaxLength = "*Max character limit reached!";
    public string warningEmptyName = "*Please enter your name!";
    public string warningInvalidChar = "*No punctuation or symbols allowed!";

    [Header("Aksi Jika Nama Valid")]
    public UnityEvent onNameConfirmed;

    private int lastSelStart = -1;
    private int lastSelEnd = -1;

    void Start()
    {
        if (nameInputField != null)
        {
            nameInputField.characterLimit = maxCharacters;

            if (!allowSpaces)
            {
                nameInputField.contentType = TMP_InputField.ContentType.Alphanumeric;
            }
            else
            {
                nameInputField.contentType = TMP_InputField.ContentType.Custom;
                nameInputField.characterValidation = TMP_InputField.CharacterValidation.CustomValidator;
                nameInputField.onValidateInput += ValidateAlphanumericWithSpace;
            }

            // Isi teks sungguhan "Arizal" (bukan placeholder)
            nameInputField.text = defaultName;

            if (nameInputField.placeholder is TMP_Text placeholderText)
            {
                placeholderText.text = "";
            }

            nameInputField.onValueChanged.AddListener(OnNameTextChanged);
            nameInputField.onSubmit.AddListener(_ => SubmitName());
        }

        HideWarning();
    }

    // Validasi setiap tombol yang diketik di keyboard
    private char ValidateAlphanumericWithSpace(string text, int charIndex, char addedChar)
    {
        // Abaikan tombol Enter/Return agar tidak memicu warning invalid character
        if (addedChar == '\n' || addedChar == '\r')
        {
            return '\0';
        }

        if (char.IsLetterOrDigit(addedChar) || (allowSpaces && addedChar == ' '))
        {
            // Jika sebelumnya ada warning tanda baca, bersihkan saat mengetik karakter valid
            if (warningText != null && warningText.gameObject.activeSelf && warningText.text == warningInvalidChar)
            {
                HideWarning();
            }
            return addedChar;
        }

        // Tampilkan peringatan jika pemain menekan tanda baca atau simbol
        ShowWarning(warningInvalidChar);
        return '\0';
    }

    private void OnNameTextChanged(string currentText)
    {
        // Filter tambahan jika pemain melakukan Paste (Ctrl+V) teks bertanda baca
        string pattern = allowSpaces ? @"[^a-zA-Z0-9 ]" : @"[^a-zA-Z0-9]";
        string sanitized = Regex.Replace(currentText, pattern, "");

        bool hadInvalidChars = sanitized != currentText;
        if (hadInvalidChars)
        {
            nameInputField.SetTextWithoutNotify(sanitized);
            currentText = sanitized;
        }

        if (string.IsNullOrWhiteSpace(currentText))
        {
            ShowWarning(warningEmptyName);
        }
        else if (currentText.Length >= maxCharacters)
        {
            ShowWarning(warningMaxLength);
        }
        else if (hadInvalidChars)
        {
            ShowWarning(warningInvalidChar);
        }
        else
        {
            HideWarning();
        }
    }

    // Mengatur tampilan blok seleksi hitam pekat dengan teks putih kontras
    void LateUpdate()
    {
        if (nameInputField == null || nameInputField.textComponent == null) return;

        if (!nameInputField.isFocused)
        {
            if (lastSelStart != -1 || lastSelEnd != -1)
            {
                lastSelStart = -1;
                lastSelEnd = -1;
                nameInputField.textComponent.text = nameInputField.text;
            }
            return;
        }

        int start = Mathf.Min(nameInputField.selectionStringAnchorPosition, nameInputField.selectionStringFocusPosition);
        int end = Mathf.Max(nameInputField.selectionStringAnchorPosition, nameInputField.selectionStringFocusPosition);

        if (start != lastSelStart || end != lastSelEnd)
        {
            lastSelStart = start;
            lastSelEnd = end;

            string raw = nameInputField.text;
            start = Mathf.Clamp(start, 0, raw.Length);
            end = Mathf.Clamp(end, 0, raw.Length);

            if (start != end)
            {
                string before = raw.Substring(0, start);
                string selected = raw.Substring(start, end - start);
                string after = raw.Substring(end);

                nameInputField.textComponent.text = $"{before}<color=#FFFFFF>{selected}</color>{after}";
            }
            else
            {
                nameInputField.textComponent.text = raw;
            }
        }
    }

    // Hubungkan ke On Crumble Complete milik Btn_OK
    public void SubmitName()
    {
        if (nameInputField == null) return;

        string finalName = nameInputField.text.Trim();

        if (string.IsNullOrEmpty(finalName))
        {
            UIHoverEffect.IsGlobalUIActionLocked = false;
            ShowWarning(warningEmptyName);
            nameInputField.ActivateInputField();
            return;
        }

        // Simpan ke variabel global lintas scene
        GameSessionData.PlayerName = finalName;
        HideWarning();

        onNameConfirmed?.Invoke();
    }

    private void ShowWarning(string message)
    {
        if (warningText == null) return;
        warningText.text = message;
        warningText.gameObject.SetActive(true);
    }

    private void HideWarning()
    {
        if (warningText == null) return;
        warningText.gameObject.SetActive(false);
    }

    public void ConfirmAndLoadScene(string targetSceneName)
    {
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadSceneWithTransition(targetSceneName);
        }
    }
}