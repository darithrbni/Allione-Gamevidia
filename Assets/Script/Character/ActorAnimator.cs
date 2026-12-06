using SchoolTheTeach.Actor;
using SchoolTheTeach.Enemy;
using SchoolTheTeach.Scientia;
using UnityEngine;

namespace SchoolTheTeach.Character
{
    // Menyalakan state Animator dari keadaan gameplay: jalan, dash, lempar, dan ulti.
    // Dipasang di GameObject yang sama dengan Animator dan SpriteRenderer karakter.
    public class ActorAnimator : MonoBehaviour
    {
        [SerializeField] Animator animator;

        [Header("Sumber gerak")]
        [Tooltip("Kosongkan untuk mencari CharacterMovement2D di object induk.")]
        [SerializeField] CharacterMovement2D movement;

        [Tooltip("Dipakai musuh. ActorMotor2D menggerakkan badan lewat MovePosition, jadi velocity selalu nol.")]
        [SerializeField] ActorMotor2D motor;

        [Header("Player (kosongkan untuk musuh)")]
        [Tooltip("Kosongkan untuk mencari Health di object induk. Dipakai memicu animasi kena hit dan mati.")]
        [SerializeField] Health health;
        [SerializeField] CharacterDash2D dash;
        [SerializeField] ProjectileAttack attack;
        [SerializeField] ScientiaAbility scientia;
        [SerializeField] PlayerAttackInput aimInput;

        [Header("Musuh (kosongkan untuk player)")]
        [SerializeField] EnemyBrain brain;

        [Tooltip("Nama trigger serangan di controller. Guru memakai \"Throw\", Satpam dan Osis memakai \"Attack\".")]
        [SerializeField] string attackTrigger = "Attack";

        [Tooltip("Trigger animasi saat musuh mati. Kosongkan kalau controller-nya tidak punya animasi mati.")]
        [SerializeField] string deathTrigger = "";

        [Tooltip("Sprite aslinya menghadap kanan. Kalau arah badan terbalik, matikan centang ini.")]
        [SerializeField] bool spriteFacesRight = true;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int DashId = Animator.StringToHash("Dash");
        static readonly int ThrowId = Animator.StringToHash("Throw");
        static readonly int ThinkId = Animator.StringToHash("Think");
        static readonly int ThinkingId = Animator.StringToHash("Thinking");
        static readonly int PointId = Animator.StringToHash("Point");
        static readonly int TakeHitId = Animator.StringToHash("TakeHit");
        static readonly int DeathId1 = Animator.StringToHash("Deadahh1");
        static readonly int DeathId2 = Animator.StringToHash("Deadahh2");

        bool wasAttacking;
        bool wasDashing;
        bool wasThinking;
        bool wasDead;
        bool hasThinkingParam;
        int lastHealth;
        SpriteRenderer sprite;
        HealthComponent enemyHealth;

        /// <summary>Memicu animasi menunjuk sekali, dipakai saat Wonder Orb mengunci target.</summary>
        public void TriggerPoint()
        {
            if (animator == null || wasDead) return;
            animator.SetTrigger(PointId);
        }

        /// <summary>Mengubah arah hadap sprite ke horizontalX tanpa bergantung pada tombol gerak.</summary>
        public void FaceDirection(float horizontalX)
        {
            if (sprite == null || Mathf.Abs(horizontalX) < 0.01f) return;
            sprite.flipX = spriteFacesRight ? horizontalX < 0f : horizontalX > 0f;
        }

        void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (movement == null) movement = GetComponentInParent<CharacterMovement2D>();
            if (motor == null) motor = GetComponentInParent<ActorMotor2D>();

            if (health == null) health = GetComponentInParent<Health>();
            if (dash == null) dash = GetComponentInParent<CharacterDash2D>();
            if (attack == null) attack = GetComponentInParent<ProjectileAttack>();
            if (scientia == null) scientia = GetComponentInParent<ScientiaAbility>();
            if (aimInput == null) aimInput = GetComponentInParent<PlayerAttackInput>();
            if (brain == null) brain = GetComponentInParent<EnemyBrain>();
            enemyHealth = GetComponentInParent<HealthComponent>();

            sprite = GetComponent<SpriteRenderer>();

            // hanya controller player yang punya parameter Thinking
            if (animator != null)
                foreach (var parameter in animator.parameters)
                    if (parameter.nameHash == ThinkingId) hasThinkingParam = true;
        }

        void OnEnable()
        {
            if (health != null)
            {
                health.HealthChanged += OnHealthChanged;
                health.Died += OnDied;
            }

            if (attack != null)
                attack.Attacked += OnAttacked;

            // Musuh memakai HealthComponent, bukan Health, jadi kematiannya lewat EnemyBrain.
            if (enemyHealth != null) enemyHealth.Died += OnBrainDied;
        }

        // Dibaca di Start, karena OnEnable bisa jalan sebelum Health.Awake mengisi darah awal.
        void Start()
        {
            if (health != null) lastHealth = health.CurrentHealth;
        }

        void OnDisable()
        {
            if (health != null)
            {
                health.HealthChanged -= OnHealthChanged;
                health.Died -= OnDied;
            }

            if (attack != null)
                attack.Attacked -= OnAttacked;

            if (enemyHealth != null) enemyHealth.Died -= OnBrainDied;
        }

        void OnAttacked(Vector2 _)
        {
            if (animator == null || wasDead) return;
            if (scientia != null && scientia.IsActive) return;
            animator.SetTrigger(ThrowId);
        }

        // HealthChanged juga terpicu saat heal, jadi animasi kena hit hanya untuk darah yang turun.
        void OnHealthChanged()
        {
            if (health == null) return;

            int now = health.CurrentHealth;
            bool hurt = now < lastHealth;
            lastHealth = now;

            if (!hurt) return;

            if (health.IsDead) PlayDeath();
            else animator.SetTrigger(TakeHitId);
        }

        void OnDied() => PlayDeath();

        void OnBrainDied()
        {
            if (string.IsNullOrEmpty(deathTrigger)) return;

            animator.SetTrigger(deathTrigger);
        }

        void PlayDeath()
        {
            if (wasDead) return;

            wasDead = true;

            // Deadahh1 jatuh ke belakang (kena dari depan), Deadahh2 jatuh ke depan (kena dari belakang)
            bool hitFromFront = true;
            if (health != null && sprite != null)
            {
                float facing = sprite.flipX ? -1f : 1f;
                if (!spriteFacesRight) facing = -facing;

                float side = health.LastHitFrom.x - transform.position.x;
                if (Mathf.Abs(side) > 0.01f) hitFromFront = Mathf.Sign(side) == facing;
            }

            animator.SetTrigger(hitFromFront ? DeathId1 : DeathId2);
        }

        // Musuh dibaca dari input gerak karena badannya kinematic; player dari velocity.
        float CurrentSpeed()
        {
            if (motor != null) return motor.MoveInput.magnitude;
            if (movement != null) return Mathf.Max(movement.MoveDirection.magnitude, movement.Velocity.magnitude);
            return 0f;
        }

        // Badan mengikuti arah bidik selama menahan tombol serang, dan musuh menghadap target/gerak.
        void LateUpdate()
        {
            if (sprite == null) return;

            if (brain != null)
            {
                if (enemyHealth != null && !enemyHealth.IsAlive) return;

                float lookX = 0f;
                if (brain.Target != null && (brain.IsHolding || brain.Aware))
                    lookX = brain.Target.position.x - transform.position.x;
                else if (motor != null && Mathf.Abs(motor.MoveInput.x) > 0.05f)
                    lookX = motor.MoveInput.x;

                if (Mathf.Abs(lookX) > 0.05f)
                    sprite.flipX = spriteFacesRight ? lookX < 0f : lookX > 0f;

                return;
            }

            if (aimInput == null || !aimInput.IsAiming) return;

            float x = aimInput.AimDirection.x;
            if (Mathf.Abs(x) < 0.01f) return;

            sprite.flipX = spriteFacesRight ? x < 0f : x > 0f;
        }

        void Update()
        {
            if (animator == null) return;
            if (enemyHealth != null && !enemyHealth.IsAlive) return;

            animator.SetFloat(SpeedId, CurrentSpeed());

            bool thinking = scientia != null && scientia.IsActive;
            if (hasThinkingParam) animator.SetBool(ThinkingId, thinking);

            // Ulti menang atas pose bidik: aim dibatalkan tanpa melempar.
            if (thinking && aimInput != null) aimInput.CancelAim();

            bool dashing = dash != null && dash.IsDashing;

            if (dashing && !wasDashing) animator.SetTrigger(DashId);

            wasDashing = dashing;

            // sekali saja per aktivasi, kalau tidak trigger-nya menahan state Think selamanya
            if (thinking && !wasThinking) animator.SetTrigger(ThinkId);
            wasThinking = thinking;

            // musuh menyerang saat mulai ancang-ancang dan selama diam setelah memukul
            if (brain != null && brain.IsHolding && !wasAttacking) animator.SetTrigger(attackTrigger);
            if (brain != null) wasAttacking = brain.IsHolding;
        }
    }
}
