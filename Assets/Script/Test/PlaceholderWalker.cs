using UnityEngine;

namespace SchoolTheTeach.Test
{
    public class PlaceholderWalker : MonoBehaviour
    {
        [SerializeField] float speed = 6f;
        [SerializeField] float minX = 0f;
        [SerializeField] float maxX = 24f;

        void Update()
        {
            float axis = Input.GetAxisRaw("Horizontal");
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x + axis * speed * Time.deltaTime, minX, maxX);
            transform.position = p;
        }

        public void SetBounds(float min, float max)
        {
            minX = min;
            maxX = max;
        }
    }
}
