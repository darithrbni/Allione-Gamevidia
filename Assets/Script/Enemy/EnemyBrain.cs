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
        public Transform Target => target;

        /// <summary>True selama musuh diam untuk ancang-ancang atau setelah menyerang. Dipakai animator.</summary>
        public bool IsHolding => ctx != null && Time.time < ctx.HoldUntil;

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
        const float MinHalfHeight = 0.8f;
        DepthArea floorArea;
        float blockMinX = -1000f;
        float blockMaxX = 1000f;
        bool holdOverride;

        void Awake() => Init();

        // Dipanggil juga dari Update kalau Awake tidak sempat jalan, supaya musuh tidak error tiap frame.
        void Init()
        {
            if (ctx != null) return;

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

        // Kotak terbalik terjadi kalau kotak roaming lebih tinggi dari lantai.
        // Diperbaiki dengan memberi tinggi minimum satu baris, bukan dipaksa jadi nol.
        void FixInverted(ref float min, ref float max)
        {
            if (min <= max) return;

            Rect floor = FloorBounds();
            min = Mathf.Max(floor.yMin, roamCenter.y - MinHalfHeight);
            max = Mathf.Min(floor.yMax, roamCenter.y + MinHalfHeight);
        }

        // Tanpa DepthArea, seluruh Y dianggap boleh.
        Rect FloorBounds()
        {
            if (floorArea == null) floorArea = DepthArea.FindInScene();
            if (floorArea == null) return new Rect(0f, -1000f, 0f, 2000f);

            return floorArea.Bounds;
        }

        public void SetTarget(Transform value) => target = value;

        public void SetRoamSize(Vector2 size) => roamSize = size;

        public void SetAware(bool value) => Aware = value;

        // Dipakai supaya satu penempatan bisa memaksa musuh tetap di kotak roaming,
        // tanpa mengubah setelan tipe musuhnya.
        public void SetHoldRoamArea(bool value)
        {
            holdOverride = value;
            ApplyBounds();
        }

        public void SetBlockBounds(float minX, float maxX)
        {
            blockMinX = minX;
            blockMaxX = maxX;
            ApplyBounds();
        }

        void ApplyBounds()
        {
            float halfWidth = roamSize.x * 0.5f;
            float halfHeight = roamSize.y * 0.5f;

            // lantai yang bisa dipijak diambil dari DepthArea, supaya musuh tidak jalan keluar lantai
            Rect floor = FloorBounds();

            // kotak roaming: tempat musuh berkeliaran saat tidak mengejar
            RoamMinX = Mathf.Max(blockMinX, roamCenter.x - halfWidth);
            RoamMaxX = Mathf.Min(blockMaxX, roamCenter.x + halfWidth);
            RoamMinY = Mathf.Max(floor.yMin, roamCenter.y - halfHeight);
            RoamMaxY = Mathf.Min(floor.yMax, roamCenter.y + halfHeight);

            // batas tempur: selebar block, supaya musuh bisa mengejar player.
            // Guru dan Osis tetap di kotak roamingnya, jadi batas tempur disamakan dengan kotak itu.
            float chaseHalfHeight = Mathf.Max(halfHeight, 2f);
            bool hold = holdOverride || (data != null && data.holdRoamArea);
            BlockMinX = hold ? RoamMinX : blockMinX;
            BlockMaxX = hold ? RoamMaxX : blockMaxX;
            BlockMinY = hold ? RoamMinY : Mathf.Max(floor.yMin, roamCenter.y - chaseHalfHeight);
            BlockMaxY = hold ? RoamMaxY : Mathf.Min(floor.yMax, roamCenter.y + chaseHalfHeight);

            // Kalau DepthArea tidak menutupi titik spawn, kotak jadi terbalik dan musuh diam membeku.
            // Dalam kasus itu titik spawn dipakai apa adanya supaya musuh tetap bergerak.
            var roamY = new Vector2(RoamMinY, RoamMaxY);
            var blockY = new Vector2(BlockMinY, BlockMaxY);

            FixInverted(ref roamY.x, ref roamY.y);
            FixInverted(ref blockY.x, ref blockY.y);

            RoamMinY = roamY.x;
            RoamMaxY = roamY.y;
            BlockMinY = blockY.x;
            BlockMaxY = blockY.y;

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
            if (ctx == null) Init();
            if (ctx == null || Health == null || !Health.IsAlive) return;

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
            if (ctx != null) ctx.HoldUntil = -999f;
            Motor.SetMoveInput(Vector2.zero);
            foreach (var col in GetComponentsInChildren<Collider2D>())
                col.enabled = false;
            Destroy(gameObject, deathDelay);
        }
    }
}
