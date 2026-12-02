using SchoolTheTeach.Actor;
using UnityEngine;

namespace SchoolTheTeach.Enemy
{
    [RequireComponent(typeof(ActorMotor2D), typeof(HealthComponent))]
    public class EnemyBrain : MonoBehaviour
    {
        [SerializeField] EnemyDataSO data;
        [SerializeField] CombatStats stats;
        [Tooltip("Ukuran area roaming di sekitar titik spawn. Digambar sebagai kotak kuning di Scene view.")]
        [SerializeField] Vector2 roamSize = new Vector2(4f, 2.4f);
        [SerializeField] float deathDelay = 0.4f;

        public EnemyDataSO Data => data;
        public ActorMotor2D Motor { get; private set; }
        public HealthComponent Health { get; private set; }

        public bool Aware { get; private set; }

        public float BlockMinX { get; private set; } = -1000f;
        public float BlockMaxX { get; private set; } = 1000f;
        public float BlockMinY { get; private set; } = -1000f;
        public float BlockMaxY { get; private set; } = 1000f;

        public float RoamMinX { get; private set; } = -1000f;
        public float RoamMaxX { get; private set; } = 1000f;
        public float RoamMinY { get; private set; } = -1000f;
        public float RoamMaxY { get; private set; } = 1000f;

        EnemyBehaviour[] behaviours;
        EnemyContext ctx;
        Transform target;
        Vector2 roamCenter;
        bool inited;

        void Awake() => Init();

        // Dipanggil juga dari Update kalau Awake tidak sempat jalan, supaya musuh tidak error tiap frame.
        void Init()
        {
            if (inited) return;
            inited = true;

            Motor = GetComponent<ActorMotor2D>();
            Health = GetComponent<HealthComponent>();
            if (stats == null) stats = GetComponent<CombatStats>();

            behaviours = GetComponents<EnemyBehaviour>();
            roamCenter = transform.position;

            ctx = new EnemyContext
            {
                Brain = this,
                Self = transform,
                Data = data,
                Stats = stats,
                Health = Health,
                Motor = Motor
            };

            if (data != null && Health != null)
            {
                Health.SetMax(data.maxHealth);
                Motor.SetMoveSpeed(data.moveSpeed);
                if (stats != null) stats.SetBaseDamage(data.damage);
            }

            if (Health != null) Health.Died += OnDied;
        }

        void OnDestroy()
        {
            if (Health != null) Health.Died -= OnDied;
        }

        public void SetTarget(Transform value) => target = value;

        public void SetRoamSize(Vector2 size) => roamSize = size;

        public void SetAware(bool value) => Aware = value;

        public void SetBlockBounds(float minX, float maxX)
        {
            float halfWidth = roamSize.x * 0.5f;
            float halfHeight = roamSize.y * 0.5f;

            // kotak roaming: tempat musuh berkeliaran saat tidak mengejar
            RoamMinX = Mathf.Max(minX, roamCenter.x - halfWidth);
            RoamMaxX = Mathf.Min(maxX, roamCenter.x + halfWidth);
            RoamMinY = roamCenter.y - halfHeight;
            RoamMaxY = roamCenter.y + halfHeight;

            // batas tempur: selebar block, supaya musuh bisa mengejar player
            float chaseHalfHeight = Mathf.Max(halfHeight, 2f);
            BlockMinX = minX;
            BlockMaxX = maxX;
            BlockMinY = roamCenter.y - chaseHalfHeight;
            BlockMaxY = roamCenter.y + chaseHalfHeight;

            Motor.SetBounds(new Vector2(BlockMinX, BlockMinY), new Vector2(BlockMaxX, BlockMaxY));
        }

        void OnDrawGizmos()
        {
            Vector3 center = Application.isPlaying ? (Vector3)roamCenter : transform.position;
            var size = new Vector3(roamSize.x, roamSize.y, 0f);

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(center, size);

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.15f);
            Gizmos.DrawCube(center, size);

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 1f);
            Gizmos.DrawSphere(center, 0.08f);
        }

        void Update()
        {
            if (!inited) Init();
            if (Health == null || !Health.IsAlive) return;

            ctx.Target = target;

            Vector2 move = Vector2.zero;
            int bestPriority = int.MinValue;

            foreach (var behaviour in behaviours)
            {
                var wanted = behaviour.DesiredMove(ctx);
                if (wanted.HasValue && behaviour.Priority > bestPriority)
                {
                    bestPriority = behaviour.Priority;
                    move = wanted.Value;
                }

                behaviour.Tick(ctx);
            }

            // saat menyerang, musuh berhenti di tempat sampai hold habis
            if (Time.time < ctx.HoldUntil) move = Vector2.zero;

            Motor.SetMoveInput(move);
        }

        void OnDied()
        {
            Motor.SetMoveInput(Vector2.zero);
            Destroy(gameObject, deathDelay);
        }
    }
}
