using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class SkillsetUI : MonoBehaviour
{
    public enum SkillActivationMode
    {
        OnPress,    // Aktif & mulai cooldown langsung saat tombol ditekan (contoh: Dash)
        OnRelease   // Tahan skala saat ditekan; aktif & mulai cooldown setelah tombol dilepas (contoh: Basic Attack)
    }

    [System.Serializable]
    public class SkillSlot
    {
        public string skillName = "Dash";
        public RectTransform slotRoot;          // Objek Slot_Dash / Slot_BasicAttack
        public Image imgSkillIcon;              // Objek Img_Icon (alpha 100% saat ready, 50% saat cooldown)
        public Image imgRadialCooldown;         // Objek Img_RadialCooldown (Filled -> Radial 360 -> Top)
        public TMP_Text txtCooldownNumber;      // Objek Txt_CooldownNumber (menghitung satuan: 2, 1)

        [Header("Mode Aktivasi & Cooldown")]
        public SkillActivationMode activationMode = SkillActivationMode.OnPress;
        public float cooldownDuration = 2f;
        [Range(0.1f, 1f)] public float cooldownIconAlpha = 0.5f;

        [Header("Animasi Skala Manual")]
        [Tooltip("Skala puncak saat skill dipakai, ditahan, & selesai cooldown (misal 1.025 = membesar 2.5%)")]
        public float peakScaleMultiplier = 1.025f;
        [Tooltip("Durasi denyut skala membesar-mengecil satu kali (detik)")]
        public float popAnimDuration = 0.22f;
        [Tooltip("Kecepatan transisi skala saat menahan & melepas tombol (mode OnRelease)")]
        public float holdScaleSpeed = 18f;

        [Header("Event Skill")]
        public UnityEvent onSkillActivated;

        [HideInInspector] public float remainingCooldown = 0f;
        [HideInInspector] public bool isReady = true;

        private Vector3 defaultScale = Vector3.one;
        private bool isHoldingInput = false;
        private bool isPlayingPulse = false;
        private float pulseTimer = 0f;

        public void Initialize()
        {
            if (slotRoot != null)
            {
                defaultScale = slotRoot.localScale;
                slotRoot.localScale = defaultScale;
            }

            remainingCooldown = 0f;
            isReady = true;
            isHoldingInput = false;
            isPlayingPulse = false;
            pulseTimer = 0f;

            ApplyReadyVisual(false);
        }

        // Dipanggil saat tombol mulai ditekan (GetKeyDown / GetMouseButtonDown)
        public bool OnInputDown()
        {
            if (!isReady) return false;

            if (activationMode == SkillActivationMode.OnPress)
            {
                ExecuteSkill(playPulse: true);
                return true;
            }
            else
            {
                isHoldingInput = true;
                isPlayingPulse = false;
                return false;
            }
        }

        // Dipanggil saat tombol dilepas (GetKeyUp / GetMouseButtonUp)
        public bool OnInputUp()
        {
            if (activationMode != SkillActivationMode.OnRelease || !isHoldingInput) return false;

            isHoldingInput = false;

            if (isReady)
            {
                ExecuteSkill(playPulse: false);
                return true;
            }

            return false;
        }

        // Tetap bisa dipanggil langsung dari script lain jika dibutuhkan
        public bool TryTrigger()
        {
            if (!isReady) return false;

            isHoldingInput = false;
            ExecuteSkill(playPulse: true);
            return true;
        }

        private void ExecuteSkill(bool playPulse)
        {
            isReady = false;
            remainingCooldown = cooldownDuration;

            if (imgSkillIcon != null)
            {
                Color c = imgSkillIcon.color;
                c.a = cooldownIconAlpha;
                imgSkillIcon.color = c;
            }

            if (imgRadialCooldown != null)
            {
                imgRadialCooldown.gameObject.SetActive(true);
                imgRadialCooldown.fillAmount = 0f;
            }

            if (txtCooldownNumber != null)
            {
                txtCooldownNumber.gameObject.SetActive(true);
                txtCooldownNumber.text = Mathf.CeilToInt(remainingCooldown).ToString();
            }

            if (playPulse)
            {
                TriggerSinglePulse();
            }

            onSkillActivated?.Invoke();
        }

        public void Tick(float deltaTime, float unscaledDeltaTime)
        {
            UpdateManualScale(unscaledDeltaTime);

            if (isReady) return;

            remainingCooldown -= deltaTime;

            if (remainingCooldown <= 0f)
            {
                remainingCooldown = 0f;
                isReady = true;
                ApplyReadyVisual(true);
                return;
            }

            if (imgRadialCooldown != null && cooldownDuration > 0f)
            {
                float progress = 1f - Mathf.Clamp01(remainingCooldown / cooldownDuration);
                imgRadialCooldown.fillAmount = progress;
            }

            if (txtCooldownNumber != null)
            {
                int ceilSeconds = Mathf.CeilToInt(remainingCooldown);
                txtCooldownNumber.text = ceilSeconds.ToString();
            }
        }

        private void ApplyReadyVisual(bool playReadyPop)
        {
            if (imgSkillIcon != null)
            {
                Color c = imgSkillIcon.color;
                c.a = 1f;
                imgSkillIcon.color = c;
            }

            if (imgRadialCooldown != null)
            {
                imgRadialCooldown.fillAmount = 1f;
                imgRadialCooldown.gameObject.SetActive(false);
            }

            if (txtCooldownNumber != null)
            {
                txtCooldownNumber.gameObject.SetActive(false);
            }

            if (playReadyPop)
            {
                TriggerSinglePulse();
            }
        }

        private void TriggerSinglePulse()
        {
            isPlayingPulse = true;
            pulseTimer = 0f;
        }

        private void UpdateManualScale(float unscaledDeltaTime)
        {
            if (slotRoot == null) return;

            // Prioritas 1: Saat tombol ditahan pada mode OnRelease, tahan skala di peakScaleMultiplier
            if (isHoldingInput)
            {
                isPlayingPulse = false;
                Vector3 targetHoldScale = defaultScale * peakScaleMultiplier;
                slotRoot.localScale = Vector3.Lerp(slotRoot.localScale, targetHoldScale, unscaledDeltaTime * holdScaleSpeed);
                return;
            }

            // Prioritas 2: Denyut membesar-mengecil satu kali (saat OnPress aktif atau saat cooldown selesai)
            if (isPlayingPulse)
            {
                pulseTimer += unscaledDeltaTime;
                float duration = Mathf.Max(0.01f, popAnimDuration);
                float t = Mathf.Clamp01(pulseTimer / duration);

                float wave = Mathf.Sin(t * Mathf.PI);
                float currentMult = Mathf.Lerp(1f, peakScaleMultiplier, wave);
                slotRoot.localScale = defaultScale * currentMult;

                if (t >= 1f)
                {
                    isPlayingPulse = false;
                    slotRoot.localScale = defaultScale;
                }
                return;
            }

            // Prioritas 3: Kembali mulus ke ukuran normal setelah tombol dilepas
            if (slotRoot.localScale != defaultScale)
            {
                slotRoot.localScale = Vector3.Lerp(slotRoot.localScale, defaultScale, unscaledDeltaTime * holdScaleSpeed);
                if ((slotRoot.localScale - defaultScale).sqrMagnitude < 0.000001f)
                {
                    slotRoot.localScale = defaultScale;
                }
            }
        }
    }

    [Header("Konfigurasi Kedua Skill")]
    public SkillSlot dashSkill = new SkillSlot
    {
        skillName = "Dash",
        activationMode = SkillActivationMode.OnPress,
        cooldownDuration = 2f
    };

    public SkillSlot basicAttackSkill = new SkillSlot
    {
        skillName = "Basic Attack",
        activationMode = SkillActivationMode.OnRelease,
        cooldownDuration = 1f
    };

    [Header("Input Tes Langsung di Scene UI")]
    public bool enableDirectTestInput = true;

    void Start()
    {
        dashSkill.Initialize();
        basicAttackSkill.Initialize();
    }

    void Update()
    {
        dashSkill.Tick(Time.deltaTime, Time.unscaledDeltaTime);
        basicAttackSkill.Tick(Time.deltaTime, Time.unscaledDeltaTime);

        if (!enableDirectTestInput) return;

        // Input Dash (Left Shift / Right Shift)
        if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
        {
            OnDashInputDown();
        }
        if (Input.GetKeyUp(KeyCode.LeftShift) || Input.GetKeyUp(KeyCode.RightShift))
        {
            OnDashInputUp();
        }

        // Input Basic Attack (Klik Kiri Mouse / LMB)
        if (Input.GetMouseButtonDown(0))
        {
            OnBasicAttackInputDown();
        }
        if (Input.GetMouseButtonUp(0))
        {
            OnBasicAttackInputUp();
        }
    }

    // Method publik untuk dihubungkan ke script Player Controller nanti
    public bool OnDashInputDown() => dashSkill.OnInputDown();
    public bool OnDashInputUp() => dashSkill.OnInputUp();
    public bool TriggerDash() => dashSkill.TryTrigger();

    public bool OnBasicAttackInputDown() => basicAttackSkill.OnInputDown();
    public bool OnBasicAttackInputUp() => basicAttackSkill.OnInputUp();
    public bool TriggerBasicAttack() => basicAttackSkill.TryTrigger();
}