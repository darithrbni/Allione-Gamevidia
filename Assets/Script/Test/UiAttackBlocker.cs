using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SchoolTheTeach.Test
{
    // Menahan serangan selama kursor berada di kertas catatan atau popup-nya.
    // Tanpa ini, klik untuk membuka catatan ikut melempar pesawat kertas.
    public class UiAttackBlocker : MonoBehaviour
    {
        [SerializeField] PlayerAttackInput attack;
        [SerializeField] CheatsheetUI cheatsheet;

        readonly List<RaycastResult> hits = new List<RaycastResult>();
        bool blockedByMe;

        void Awake()
        {
            if (attack == null) attack = GetComponent<PlayerAttackInput>();
        }

        void Update()
        {
            if (attack == null || cheatsheet == null) return;

            bool overNotes = IsOverNotes();

            if (overNotes)
            {
                // hanya dicatat kalau kitalah yang mematikan, supaya tidak menyalakan input
                // yang sengaja dimatikan pause atau minigame Scientia
                if (attack.enabled)
                {
                    attack.enabled = false;
                    blockedByMe = true;
                }
            }
            else if (blockedByMe)
            {
                attack.enabled = true;
                blockedByMe = false;
            }
        }

        bool IsOverNotes()
        {
            var events = EventSystem.current;
            if (events == null) return false;

            var data = new PointerEventData(events) { position = Input.mousePosition };
            hits.Clear();
            events.RaycastAll(data, hits);

            foreach (var hit in hits)
            {
                if (hit.gameObject == null) continue;
                if (IsNotePart(hit.gameObject.transform)) return true;
            }

            return false;
        }

        bool IsNotePart(Transform target)
        {
            if (cheatsheet.overlayContainer != null &&
                target.IsChildOf(cheatsheet.overlayContainer.transform)) return true;

            foreach (var slot in cheatsheet.paperSlots)
            {
                if (slot == null || slot.paperRect == null) continue;
                if (target.IsChildOf(slot.paperRect)) return true;
            }

            return false;
        }
    }
}
