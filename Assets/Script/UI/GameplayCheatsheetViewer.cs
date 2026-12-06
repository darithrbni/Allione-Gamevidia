using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameplayCheatsheetViewer : MonoBehaviour
{
    [System.Serializable]
    public class GameplayPaperItem
    {
        public Button paperButton;
        public Image paperIconImage;
        public TMP_Text previewText; // Opsional: jika di ikon kertas kecil ada teks cuplikan
    }

    [Header("5 Kertas di HUD Gameplay (Urutan Index 0 - 4)")]
    public List<GameplayPaperItem> gameplayPapers = new List<GameplayPaperItem>();

    [Header("Sprite Kertas Kosong vs Terisi")]
    public Sprite emptyPaperSprite;
    public Sprite writtenPaperSprite;
    [Tooltip("Sembunyikan tombol kertas jika di Study Room kertas tersebut dibiarkan kosong")]
    public bool hideIfEmpty = false;

    [Header("Panel Popup Baca Catatan Saat Gameplay")]
    public GameObject readerPanel;
    public TMP_Text readerTitleText;
    public TMP_Text readerBodyText;
    public Button closeReaderButton;

    void Start()
    {
        if (readerPanel != null)
        {
            readerPanel.SetActive(false);
        }

        if (closeReaderButton != null)
        {
            closeReaderButton.onClick.AddListener(CloseReader);
        }

        RefreshPapersFromSession();
    }

    public void RefreshPapersFromSession()
    {
        for (int i = 0; i < gameplayPapers.Count; i++)
        {
            GameplayPaperItem item = gameplayPapers[i];
            if (item == null) continue;

            string noteContent = CheatsheetSessionData.GetNote(i);
            bool hasNote = CheatsheetSessionData.HasNote(i);

            if (item.paperButton != null)
            {
                if (hideIfEmpty && !hasNote)
                {
                    item.paperButton.gameObject.SetActive(false);
                    continue;
                }

                item.paperButton.gameObject.SetActive(true);
                int capturedIndex = i;
                item.paperButton.onClick.RemoveAllListeners();
                item.paperButton.onClick.AddListener(() => OpenPaperReader(capturedIndex));
            }

            if (item.paperIconImage != null)
            {
                Sprite targetSprite = hasNote ? writtenPaperSprite : emptyPaperSprite;
                if (targetSprite != null)
                {
                    item.paperIconImage.sprite = targetSprite;
                }
            }

            if (item.previewText != null)
            {
                item.previewText.text = noteContent;
            }
        }
    }

    public void OpenPaperReader(int index)
    {
        if (readerPanel == null) return;

        string noteContent = CheatsheetSessionData.GetNote(index);

        if (readerTitleText != null)
        {
            readerTitleText.text = $"Cheatsheet #{index + 1}";
        }

        if (readerBodyText != null)
        {
            readerBodyText.text = string.IsNullOrWhiteSpace(noteContent)
                ? "(Kertas kosong)"
                : noteContent;
        }

        readerPanel.SetActive(true);
    }

    public void CloseReader()
    {
        if (readerPanel != null)
        {
            readerPanel.SetActive(false);
        }
    }
}