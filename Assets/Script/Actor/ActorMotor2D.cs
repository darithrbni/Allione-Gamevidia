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

        public Vector2 MoveInput { get; private set; }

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
            rb.MovePosition(next);
        }
    }
}
