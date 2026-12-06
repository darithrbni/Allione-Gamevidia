using UnityEngine;
using UnityEngine.Rendering;

namespace SchoolTheTeach.Actor
{
    public class YSortSprite : MonoBehaviour
    {
        [Tooltip("Offset tambahan jika pivot sprite bukan tepat di telapak kaki.")]
        [SerializeField] float yOffset = 0f;
        [SerializeField] int baseOrder = 1000;
        [SerializeField] int precision = 100;

        SortingGroup sortingGroup;
        SpriteRenderer[] renderers;

        void Awake()
        {
            sortingGroup = GetComponent<SortingGroup>();
            if (sortingGroup == null)
            {
                renderers = GetComponentsInChildren<SpriteRenderer>(true);
            }
        }

        void LateUpdate()
        {
            int order = baseOrder - Mathf.RoundToInt((transform.position.y + yOffset) * precision);

            if (sortingGroup != null)
            {
                sortingGroup.sortingOrder = order;
            }
            else if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                        renderers[i].sortingOrder = order;
                }
            }
        }
    }
}