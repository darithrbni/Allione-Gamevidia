using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class CheatsheetUI : MonoBehaviour
{
    [System.Serializable]
    public class CheatsheetSlot
    {
        public string slotLabel = "Catatan 1";
        public RectTransform paperRect;         // Objek Image kertas kecil (langsung untuk hover, klik, dan gerak turun-naik)

        [HideInInspector] public Vector2 defaultPos;
        [HideInInspector] public bool isHovered;
    }

    [Header("5 Slot Kertas Kecil di Kanan Atas")]
    public CheatsheetSlot[] paperSlots = new CheatsheetSlot[5];
    [Tooltip("Jika dicentang, kertas kecil yang tidak diisi di Study Room akan disembunyikan saat Gameplay.")]
    public bool hideEmptySlots = false;

    [Header("Animasi Hover Kertas Kecil")]
    [Tooltip("Jarak pergeseran kertas ke bawah saat di-hover (piksel)")]
    public float hoverDropOffset = 18f;
    [Tooltip("Kecepatan gerakan turun-naik saat hover")]
    public float hoverMoveSpeed = 16f;

    [Header("Popup Overlay & Kertas Besar")]
    public GameObject overlayContainer;         // Objek Overlay_CheatsheetViewer
    public Button backdropCloseButton;          // Button pada layar hitam semi-transparan untuk menutup popup
    public Button closeButton;                  // Opsional: Tombol tutup tambahan jika ada
    public RectTransform largePaperRect;        // Objek kertas besar di tengah layar
    public TMP_Text txtLargeContent;            // Teks isi catatan di kertas besar

    [Header("Pengaturan Teks Press Anywhere Hint")]
    public TMP_Text txtPressAnywhereHint;       // Teks "Press anywhere to close" di bawah kertas besar
    public string pressAnywhereMessage = "Press anywhere to close";
    [Tooltip("Waktu tunggu (detik) setelah popup dibuka sebelum teks mulai muncul")]
    public float hintShowDelay = 0.5f;
    [Tooltip("Durasi fade-in awal saat teks pertama kali muncul (detik)")]
    public float hintFadeInDuration = 0.4f;
    public float hintFadeSpeed = 3.0f;
    [Range(0f, 1f)] public float hintMinAlpha = 0.2f;
    [Range(0f, 1f)] public float hintMaxAlpha = 1.0f;

    [Header("Animasi Muncul Kertas Besar")]
    public float popupAnimSpeed = 18f;
    public float popupStartScale = 0.9f;

    [Header("Data Contoh (Dipakai Jika Langsung Play di Gameplay Tanpa Study Room)")]
    public bool populateDummyNotesIfEmpty = true;
    [TextArea(3, 8)]
    public List<string> fallbackDummyNotes = new List<string>()
    {
        "Gaya gesek udara berbanding lurus dengan luas permukaan lipatan pesawat kertas.\n\nLipatan ujung yang simetris meningkatkan kecepatan luncur.",
        "Perhatikan pola langkah Satpam dan Guru sebelum melakukan Dash.\n\nGunakan momentum singkat untuk melewati celah sempit.",
        "Saat pikiran penuh, tekan dan tahan Spasi untuk memperlambat waktu sejenak dan memetakan arah serangan.",
        "Jangan berlari di lorong rak buku kecuali sedang dikejar jadwal ujian kelulusan.",
        "Kumpulkan seluruh potongan catatan dari setiap ruangan untuk menghadapi ujian akhir di Gedung Wisuda."
    };

    private readonly string[] activeNotes = new string[CheatsheetSessionData.TotalPapers];
    private bool isViewerOpen = false;
    private float viewerElapsedTime = 0f;
    private Vector3 defaultLargePaperScale = Vector3.one;

    void Awake()
    {
        if (largePaperRect != null)
        {
            defaultLargePaperScale = largePaperRect.localScale;
        }
        if (txtPressAnywhereHint != null)
        {
            txtPressAnywhereHint.text = pressAnywhereMessage;
        }

        LoadNotesFromSession();
        SetupSlots();

        if (backdropCloseButton != null)
        {
            backdropCloseButton.onClick.AddListener(CloseNoteViewer);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseNoteViewer);
        }
    }

    void Start()
    {
        HidePressAnywhereHint();
        if (overlayContainer != null)
        {
            overlayContainer.SetActive(false);
        }
        isViewerOpen = false;
    }

    private void LoadNotesFromSession()
    {
        bool hasAnySessionNote = false;

        for (int i = 0; i < CheatsheetSessionData.TotalPapers; i++)
        {
            string note = CheatsheetSessionData.GetNote(i);
            activeNotes[i] = note;
            if (!string.IsNullOrWhiteSpace(note))
            {
                hasAnySessionNote = true;
            }
        }

        // Jika belum ada catatan sama sekali (misal langsung tes scene Gameplay), pakai dummy notes
        if (!hasAnySessionNote && populateDummyNotesIfEmpty)
        {
            for (int i = 0; i < CheatsheetSessionData.TotalPapers; i++)
            {
                activeNotes[i] = i < fallbackDummyNotes.Count ? fallbackDummyNotes[i] : string.Empty;
            }
        }
    }

    private void SetupSlots()
    {
        for (int i = 0; i < paperSlots.Length; i++)
        {
            CheatsheetSlot slot = paperSlots[i];
            if (slot == null || slot.paperRect == null) continue;

            slot.defaultPos = slot.paperRect.anchoredPosition;

            bool hasContent = i < activeNotes.Length && !string.IsNullOrWhiteSpace(activeNotes[i]);
            if (hideEmptySlots && !hasContent)
            {
                slot.paperRect.gameObject.SetActive(false);
                continue;
            }

            slot.paperRect.gameObject.SetActive(true);

            Graphic graphic = slot.paperRect.GetComponent<Graphic>();
            if (graphic != null)
            {
                graphic.raycastTarget = true;
            }

            CheatsheetSlotTrigger trigger = slot.paperRect.GetComponent<CheatsheetSlotTrigger>();
            if (trigger == null)
            {
                trigger = slot.paperRect.gameObject.AddComponent<CheatsheetSlotTrigger>();
            }
            trigger.Initialize(this, i);
        }
    }

    void Update()
    {
        UpdateSlotHoverPositions();
        UpdateLargePaperAnimation();
        UpdatePressAnywhereHintLifecycle();

        if (isViewerOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseNoteViewer();
        }
    }

    private void UpdateSlotHoverPositions()
    {
        for (int i = 0; i < paperSlots.Length; i++)
        {
            CheatsheetSlot slot = paperSlots[i];
            if (slot == null || slot.paperRect == null || !slot.paperRect.gameObject.activeSelf) continue;

            Vector2 targetPos = slot.isHovered
                ? slot.defaultPos + new Vector2(0f, -Mathf.Abs(hoverDropOffset))
                : slot.defaultPos;

            slot.paperRect.anchoredPosition = Vector2.Lerp(
                slot.paperRect.anchoredPosition,
                targetPos,
                Time.unscaledDeltaTime * hoverMoveSpeed
            );
        }
    }

    private void UpdateLargePaperAnimation()
    {
        if (!isViewerOpen || largePaperRect == null) return;

        largePaperRect.localScale = Vector3.Lerp(
            largePaperRect.localScale,
            defaultLargePaperScale,
            Time.unscaledDeltaTime * popupAnimSpeed
        );
    }

    private void HidePressAnywhereHint()
    {
        if (txtPressAnywhereHint == null) return;

        Color c = txtPressAnywhereHint.color;
        c.a = 0f;
        txtPressAnywhereHint.color = c;
        txtPressAnywhereHint.gameObject.SetActive(false);
    }

    private void UpdatePressAnywhereHintLifecycle()
    {
        if (!isViewerOpen || txtPressAnywhereHint == null) return;

        viewerElapsedTime += Time.unscaledDeltaTime;

        if (viewerElapsedTime < hintShowDelay)
        {
            if (txtPressAnywhereHint.gameObject.activeSelf)
            {
                HidePressAnywhereHint();
            }
            return;
        }

        if (!txtPressAnywhereHint.gameObject.activeSelf)
        {
            txtPressAnywhereHint.gameObject.SetActive(true);
        }

        float activeHintTime = viewerElapsedTime - hintShowDelay;
        Color c = txtPressAnywhereHint.color;

        if (hintFadeInDuration > 0f && activeHintTime < hintFadeInDuration)
        {
            float fadeInT = Mathf.Clamp01(activeHintTime / hintFadeInDuration);
            c.a = Mathf.Lerp(0f, hintMaxAlpha, fadeInT);
        }
        else
        {
            float loopTime = Mathf.Max(0f, activeHintTime - hintFadeInDuration);
            float t = (Mathf.Cos(loopTime * hintFadeSpeed) + 1f) * 0.5f;
            c.a = Mathf.Lerp(hintMinAlpha, hintMaxAlpha, t);
        }

        txtPressAnywhereHint.color = c;
    }

    public void OnSlotHoverStateChanged(int index, bool hovered)
    {
        if (index < 0 || index >= paperSlots.Length || paperSlots[index] == null) return;
        paperSlots[index].isHovered = hovered;
    }

    public void OnSlotClicked(int index)
    {
        if (index < 0 || index >= paperSlots.Length) return;

        string contentToShow = "Belum ada isi catatan untuk lembar ini.";

        if (index < activeNotes.Length && !string.IsNullOrWhiteSpace(activeNotes[index]))
        {
            contentToShow = activeNotes[index];
        }

        if (txtLargeContent != null)
        {
            txtLargeContent.text = contentToShow;
        }

        viewerElapsedTime = 0f;
        HidePressAnywhereHint();

        if (overlayContainer != null)
        {
            overlayContainer.SetActive(true);
        }

        if (largePaperRect != null)
        {
            largePaperRect.localScale = defaultLargePaperScale * popupStartScale;
        }

        isViewerOpen = true;
    }

    public void CloseNoteViewer()
    {
        isViewerOpen = false;
        viewerElapsedTime = 0f;
        HidePressAnywhereHint();

        if (overlayContainer != null)
        {
            overlayContainer.SetActive(false);
        }

        for (int i = 0; i < paperSlots.Length; i++)
        {
            if (paperSlots[i] != null) paperSlots[i].isHovered = false;
        }
    }
}

public class CheatsheetSlotTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    private CheatsheetUI owner;
    private int slotIndex;

    public void Initialize(CheatsheetUI ui, int index)
    {
        owner = ui;
        slotIndex = index;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        owner?.OnSlotHoverStateChanged(slotIndex, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        owner?.OnSlotHoverStateChanged(slotIndex, false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        owner?.OnSlotClicked(slotIndex);
    }
}