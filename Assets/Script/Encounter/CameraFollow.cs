using UnityEngine;

namespace SchoolTheTeach.Encounter
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [Range(0f, 0.5f)] [SerializeField] float deadZoneLeft = 0.35f;
        [Range(0f, 0.5f)] [SerializeField] float deadZoneRight = 0.35f;
        [SerializeField] float smoothTime = 0.2f;
        [SerializeField] float anchorY;
        [SerializeField] bool drawGizmos = true;
        [SerializeField] float settleSpeed = 0.05f;
        [SerializeField] float settleDistance = 0.01f;
        [SerializeField] Color deadZoneColor = new Color(1f, 0.22f, 0.22f, 1f);

        UnityEngine.Camera cam;
        float velocityX;
        float blockMinX = float.NegativeInfinity;
        float blockMaxX = float.PositiveInfinity;
        bool locked;
        float lockedX;
        float targetX;

        void Awake() => cam = GetComponent<UnityEngine.Camera>();

        public bool IsSettled =>
            Mathf.Abs(velocityX) <= settleSpeed && Mathf.Abs(transform.position.x - targetX) <= settleDistance;

        public void SetBlockBounds(float minX, float maxX) { blockMinX = minX; blockMaxX = maxX; }
        public void LockAt(float x) { lockedX = x; locked = true; }
        public void Unlock() => locked = false;

        void LateUpdate()
        {
            if (target == null) return;

            targetX = ClampToBlock(locked ? lockedX : FollowX());
            float x = Mathf.SmoothDamp(transform.position.x, targetX, ref velocityX, smoothTime);
            transform.position = new Vector3(x, anchorY, transform.position.z);
        }

        float FollowX()
        {
            float halfWidth = HalfWidth();
            float camX = transform.position.x;
            float leftEdge = camX - halfWidth + halfWidth * 2f * deadZoneLeft;
            float rightEdge = camX + halfWidth - halfWidth * 2f * deadZoneRight;

            // keluar field, kamera bawa player balik ke tengah, lalu berhenti lagi
            if (target.position.x < leftEdge || target.position.x > rightEdge) return target.position.x;
            return camX;
        }

        float ClampToBlock(float x)
        {
            float halfWidth = HalfWidth();
            float min = blockMinX + halfWidth;
            float max = blockMaxX - halfWidth;
            if (min > max) return (blockMinX + blockMaxX) * 0.5f;
            return Mathf.Clamp(x, min, max);
        }

        float HalfWidth() => cam != null ? cam.orthographicSize * cam.aspect : 1f;

        void OnDrawGizmos()
        {
            if (!drawGizmos) return;

            var camComp = cam != null ? cam : GetComponent<UnityEngine.Camera>();
            if (camComp == null) return;

            float halfWidth = camComp.orthographicSize * camComp.aspect;
            float halfHeight = camComp.orthographicSize;
            Vector3 center = transform.position;

            float leftEdge = center.x - halfWidth + halfWidth * 2f * deadZoneLeft;
            float rightEdge = center.x + halfWidth - halfWidth * 2f * deadZoneRight;

            Gizmos.color = deadZoneColor;
            Gizmos.DrawLine(new Vector3(leftEdge, center.y - halfHeight, 0f), new Vector3(leftEdge, center.y + halfHeight, 0f));
            Gizmos.DrawLine(new Vector3(rightEdge, center.y - halfHeight, 0f), new Vector3(rightEdge, center.y + halfHeight, 0f));

            var fill = deadZoneColor;
            fill.a = 0.08f;
            Gizmos.color = fill;
            Gizmos.DrawCube(new Vector3((leftEdge + rightEdge) * 0.5f, center.y, 0f), new Vector3(rightEdge - leftEdge, halfHeight * 2f, 0f));

            Gizmos.color = deadZoneColor;
            float arrowY = center.y + halfHeight * 0.6f;
            DrawArrow(new Vector3(center.x - halfWidth, arrowY, 0f), new Vector3(leftEdge, arrowY, 0f));
            DrawArrow(new Vector3(center.x + halfWidth, arrowY, 0f), new Vector3(rightEdge, arrowY, 0f));
        }

        void DrawArrow(Vector3 from, Vector3 to)
        {
            Gizmos.DrawLine(from, to);
            Vector3 dir = (to - from).normalized;
            float head = Mathf.Max(0.05f, (to - from).magnitude * 0.12f);
            Vector3 side = new Vector3(-dir.y, dir.x, 0f) * head;
            Gizmos.DrawLine(to, to - dir * head + side);
            Gizmos.DrawLine(to, to - dir * head - side);
        }
    }
}
