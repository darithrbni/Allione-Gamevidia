using UnityEngine;

namespace SchoolTheTeach.Test
{
    // Memicu cooldown SkillsetUI dari keadaan asli dash dan serangan, bukan dari input UI sendiri.
    public class SkillsetLink : MonoBehaviour
    {
        [SerializeField] CharacterDash2D dash;
        [SerializeField] ProjectileAttack attack;
        [SerializeField] SkillsetUI skillset;

        bool wasDashing;
        bool wasAttackReady = true;

        void Awake()
        {
            if (dash == null) dash = GetComponent<CharacterDash2D>();
            if (attack == null) attack = GetComponent<ProjectileAttack>();
        }

        void Start()
        {
            if (skillset == null) return;

            // input tes di UI dimatikan, supaya ikon tidak menghitung cooldown sendiri
            skillset.enableDirectTestInput = false;
            wasAttackReady = attack == null || attack.IsReady;
        }

        void Update()
        {
            if (skillset == null) return;

            if (dash != null)
            {
                bool dashing = dash.IsDashing;
                if (dashing && !wasDashing) skillset.TriggerDash();
                wasDashing = dashing;
            }

            if (attack != null)
            {
                bool ready = attack.IsReady;
                if (!ready && wasAttackReady) skillset.TriggerBasicAttack();
                wasAttackReady = ready;
            }
        }
    }
}
