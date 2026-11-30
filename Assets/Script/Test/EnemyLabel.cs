using SchoolTheTeach.Actor;
using SchoolTheTeach.Enemy;
using UnityEngine;

namespace SchoolTheTeach.Test
{
    public class EnemyLabel : MonoBehaviour
    {
        [SerializeField] Vector3 offset = new Vector3(0f, 1.3f, 0f);
        [SerializeField] float characterSize = 0.08f;

        TextMesh text;
        HealthComponent health;
        string label = "Enemy";

        void Awake()
        {
            health = GetComponent<HealthComponent>();

            var brain = GetComponent<EnemyBrain>();
            if (brain != null && brain.Data != null) label = brain.Data.displayName;

            var go = new GameObject("Label");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = offset;

            text = go.AddComponent<TextMesh>();
            text.text = label;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 48;
            text.characterSize = characterSize;
            text.anchor = TextAnchor.LowerCenter;
            text.alignment = TextAlignment.Center;
            text.color = Color.white;

            var textRenderer = go.GetComponent<MeshRenderer>();
            textRenderer.sharedMaterial = text.font.material;
            textRenderer.sortingOrder = 10;
        }

        void LateUpdate()
        {
            var cam = UnityEngine.Camera.main;
            if (cam != null) text.transform.rotation = cam.transform.rotation;

            if (health == null) return;
            text.text = $"{label} {Mathf.CeilToInt(health.Current)}";
        }
    }
}
