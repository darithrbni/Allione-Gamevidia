using UnityEngine;

namespace SchoolTheTeach.Encounter
{
    // Menahan player di dalam batas block yang sedang aktif, supaya tidak bisa lewat sebelum musuh habis.
    // Dipakai untuk player yang memakai CharacterMovement2D, karena batas dari PlaceholderWalker tidak berlaku di sana.
    // Batas atas dan bawah player diatur DepthArea, bukan di sini. Gizmo di bawah menggambar keduanya.
    public class PlayerBoundsGate : MonoBehaviour
    {
        [SerializeField] Rigidbody2D body;

        [Tooltip("Kosongkan untuk mencari DepthArea lewat DepthScaler di object ini.")]
        [SerializeField] DepthArea depthArea;

        [Header("Gizmo")]
        [SerializeField] bool drawGizmos = true;
        [SerializeField] Color areaColor = new Color(0.3f, 1f, 0.45f, 1f);
        [SerializeField] Color farColor = new Color(0.4f, 0.85f, 1f, 1f);
        [SerializeField] Color nearColor = new Color(1f, 0.85f, 0.2f, 1f);

        float minX = float.NegativeInfinity;
        float maxX = float.PositiveInfinity;

        void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (depthArea == null) depthArea = FindArea();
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

        // ------------------------------------------------------------------
        // Gizmo: kotak area lantai, garis batas atas dan bawah, panah dari player
        // ------------------------------------------------------------------

        void OnDrawGizmos()
        {
            if (!drawGizmos) return;

            var area = depthArea != null ? depthArea : FindArea();
            if (area == null) return;

            Rect bounds = area.Bounds;

            var fill = areaColor;
            fill.a = 0.08f;
            Gizmos.color = fill;
            Gizmos.DrawCube(bounds.center, new Vector3(bounds.width, bounds.height, 0f));

            Gizmos.color = areaColor;
            Gizmos.DrawWireCube(bounds.center, new Vector3(bounds.width, bounds.height, 0f));

            // garis atas = paling jauh dari kamera, garis bawah = paling dekat
            float edgeX = Mathf.Clamp(transform.position.x, bounds.xMin, bounds.xMax);
            float margin = Mathf.Min(6f, bounds.width * 0.25f);

            Gizmos.color = farColor;
            Gizmos.DrawLine(new Vector3(edgeX - margin, bounds.yMax, 0f), new Vector3(edgeX + margin, bounds.yMax, 0f));

            Gizmos.color = nearColor;
            Gizmos.DrawLine(new Vector3(edgeX - margin, bounds.yMin, 0f), new Vector3(edgeX + margin, bounds.yMin, 0f));

            // panah dari player ke batas atas dan bawah, gaya sama dengan dead zone kamera
            float y = transform.position.y;
            if (y > bounds.yMin && y < bounds.yMax)
            {
                Gizmos.color = farColor;
                DrawArrow(new Vector3(edgeX, y, 0f), new Vector3(edgeX, bounds.yMax, 0f));

                Gizmos.color = nearColor;
                DrawArrow(new Vector3(edgeX, y, 0f), new Vector3(edgeX, bounds.yMin, 0f));
            }

            // batas kiri kanan block hanya berarti saat runtime
            if (Application.isPlaying && !float.IsInfinity(minX) && !float.IsInfinity(maxX))
            {
                Gizmos.color = Color.white;
                Gizmos.DrawLine(new Vector3(minX, bounds.yMin, 0f), new Vector3(minX, bounds.yMax, 0f));
                Gizmos.DrawLine(new Vector3(maxX, bounds.yMin, 0f), new Vector3(maxX, bounds.yMax, 0f));
            }
        }

        static void DrawArrow(Vector3 from, Vector3 to)
        {
            Gizmos.DrawLine(from, to);

            Vector3 dir = (to - from).normalized;
            float head = Mathf.Max(0.05f, (to - from).magnitude * 0.12f);
            Vector3 side = new Vector3(-dir.y, dir.x, 0f) * head;

            Gizmos.DrawLine(to, to - dir * head + side);
            Gizmos.DrawLine(to, to - dir * head - side);
        }

        DepthArea FindArea()
        {
            var scaler = GetComponent<DepthScaler>();
            if (scaler != null && scaler.Area != null) return scaler.Area;

            return DepthArea.FindInScene();
        }
    }
}
