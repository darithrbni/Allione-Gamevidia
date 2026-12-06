using UnityEngine;

namespace SchoolTheTeach.Actor
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class ActorMotor2D : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 2f;
        [SerializeField] float knockbackDecay = 8f;
        [SerializeField] Vector2 boundsMin = new Vector2(-1000f, -1.5f);
        [SerializeField] Vector2 boundsMax = new Vector2(1000f, 1.5f);
        [SerializeField] Vector2 obstacleFootSize = new Vector2(0.55f, 0.35f);

        public Vector2 MoveInput { get; private set; }

        readonly Collider2D[] obstacleHits = new Collider2D[8];
        Rigidbody2D rb;
        Vector2 knockback;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }

        public void SetMoveInput(Vector2 input) => MoveInput = Vector2.ClampMagnitude(input, 1f);

        public void SetMoveSpeed(float value) => moveSpeed = value;

        public void SetBounds(Vector2 min, Vector2 max)
        {
            boundsMin = min;
            boundsMax = max;
        }

        public void ApplyKnockback(Vector2 impulse) => knockback = impulse;

        void FixedUpdate()
        {
            Vector2 velocity = MoveInput * moveSpeed + knockback;
            knockback = Vector2.MoveTowards(knockback, Vector2.zero, knockbackDecay * Time.fixedDeltaTime);

            Vector2 next = rb.position + velocity * Time.fixedDeltaTime;
            next.x = Mathf.Clamp(next.x, boundsMin.x, boundsMax.x);
            next.y = Mathf.Clamp(next.y, boundsMin.y, boundsMax.y);

            if (IsBlockedByObstacle(next) && !IsBlockedByObstacle(rb.position))
            {
                Vector2 slideX = new Vector2(next.x, rb.position.y);
                Vector2 slideY = new Vector2(rb.position.x, next.y);
                if (!IsBlockedByObstacle(slideX)) next = slideX;
                else if (!IsBlockedByObstacle(slideY)) next = slideY;
                else next = rb.position;
            }

            rb.MovePosition(next);
        }

        bool IsBlockedByObstacle(Vector2 pos)
        {
            int count = Physics2D.OverlapBoxNonAlloc(pos, obstacleFootSize, 0f, obstacleHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = obstacleHits[i];
                if (hit != null && !hit.isTrigger && hit.attachedRigidbody == null)
                    return true;
            }
            return false;
        }
    }
}
