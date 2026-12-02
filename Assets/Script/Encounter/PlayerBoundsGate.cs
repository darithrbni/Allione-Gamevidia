using UnityEngine;

namespace SchoolTheTeach.Encounter
{
    // Menahan player di dalam batas block yang sedang aktif, supaya tidak bisa lewat sebelum musuh habis.
    // Dipakai untuk player yang memakai CharacterMovement2D, karena batas dari PlaceholderWalker tidak berlaku di sana.
    public class PlayerBoundsGate : MonoBehaviour
    {
        [SerializeField] Rigidbody2D body;

        float minX = float.NegativeInfinity;
        float maxX = float.PositiveInfinity;

        void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
        }

        public void SetBounds(float min, float max)
        {
            minX = min;
            maxX = max;
        }

        void FixedUpdate()
        {
            if (body == null) return;

            Vector2 position = body.position;
            float clamped = Mathf.Clamp(position.x, minX, maxX);
            if (Mathf.Approximately(clamped, position.x)) return;

            body.position = new Vector2(clamped, position.y);
            body.velocity = new Vector2(0f, body.velocity.y);
        }
    }
}
