using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SchoolTheTeach.UI
{
    // Panel yang tombolnya disusun dari daftar aksi di Inspector.
    // Tombol baru cukup ditambah sebagai entri, tanpa script baru.
    public class ActionPanel : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public PanelAction action;

            [Tooltip("Kosongkan untuk memakai nama bawaan aksi.")]
            public string label;
        }

        [SerializeField] Transform buttonRoot;
        [SerializeField] Button buttonTemplate;
        [SerializeField] Entry[] actions = new Entry[0];

        public event Action<PanelAction> ActionPressed;

        readonly List<Button> spawned = new List<Button>();
        bool built;

        void Awake() => Build();

        public void Show()
        {
            if (!built) Build();
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        public void Build()
        {
            built = true;
            if (buttonRoot == null || buttonTemplate == null) return;

            foreach (var button in spawned)
                if (button != null) Destroy(button.gameObject);

            spawned.Clear();

            foreach (var entry in actions)
            {
                var button = Instantiate(buttonTemplate, buttonRoot);
                button.name = "Button " + entry.action;
                button.gameObject.SetActive(true);

                var label = button.GetComponentInChildren<Text>(true);
                if (label != null)
                    label.text = string.IsNullOrEmpty(entry.label) ? DefaultLabel(entry.action) : entry.label;

                var action = entry.action;
                button.onClick.AddListener(() => ActionPressed?.Invoke(action));
                spawned.Add(button);
            }
        }

        public static string DefaultLabel(PanelAction action)
        {
            switch (action)
            {
                case PanelAction.Resume: return "Resume";
                case PanelAction.Retry: return "Retry";
                case PanelAction.MainMenu: return "Main Menu";
                case PanelAction.Settings: return "Settings";
                default: return action.ToString();
            }
        }
    }
}
