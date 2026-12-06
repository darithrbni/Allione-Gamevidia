using System;
using System.Collections.Generic;
using SchoolTheTeach.Combat;
using UnityEngine;

namespace SchoolTheTeach.Scientia
{
    /// <summary>
    /// Formasi Wonder Orb di sekeliling player. Orb ditembakkan satu per satu ke musuh dalam jangkauan;
    /// selama tidak ada musuh, orb tetap berputar.
    /// </summary>
    public class WonderOrbRing : MonoBehaviour
    {
        [SerializeField] private WonderOrb orbPrefab = null;

        [Header("Orbit")]
        [SerializeField, Min(0.1f)] private float radius = 1.2f;

        [Tooltip("Tinggi orbit dibanding lebarnya. Di bawah 1 membuat orbit lonjong, seolah dilihat dari samping.")]
        [SerializeField, Range(0.1f, 1f)] private float verticalScale = 0.45f;

        [Tooltip("Kecepatan putar orbit (derajat per detik).")]
        [SerializeField] private float spinSpeed = 160f;

        [Tooltip("Seberapa cepat orb menyusul tempatnya di orbit saat jumlah orb berubah.")]
        [SerializeField, Min(1f)] private float followSharpness = 10f;

        [Header("Tembakan")]
        [SerializeField, Min(0.1f)] private float targetRange = 10f;

        [Tooltip("Jeda antar orb saat ditembakkan beruntun (detik).")]
        [SerializeField, Min(0.01f)] private float fireInterval = 0.12f;

        private readonly List<WonderOrb> orbs = new List<WonderOrb>();
        private readonly List<OrbTarget> targets = new List<OrbTarget>();
        private IDamageable owner;
        private GameObject ownerObject;
        private float spinAngle;
        private bool canFire = true;
        private float nextFireTime;
        private int firedThisVolley;

        /// <summary>Dipanggil sekali per volley saat orb pertama mengunci target.</summary>
        public event Action<Vector2> TargetLocked;

        // ------------------------------------------------------------------
        // API publik
        // ------------------------------------------------------------------

        public void SpawnOrb()
        {
            WonderOrb orb = Instantiate(orbPrefab, transform.position, Quaternion.identity);
            orb.Initialize(this, ownerObject);
            orbs.Add(orb);
            SoundManager.Play(SfxID.OrbSpawn);
        }

        public void HoldFire() => canFire = false;

        public void OpenFire()
        {
            canFire = true;
            firedThisVolley = 0;
            nextFireTime = Time.time + fireInterval;
        }

        public void ReturnToOrbit(WonderOrb orb) => orbs.Add(orb);

        /// <summary>Musuh terdekat dari suatu titik, dipakai orb yang targetnya mati di tengah jalan.</summary>
        public bool TryFindTarget(Vector2 from, out OrbTarget target)
        {
            CollectTargets(from);
            target = targets.Count > 0 ? targets[0] : default;
            return targets.Count > 0;
        }

        // ------------------------------------------------------------------
        // Unity callbacks
        // ------------------------------------------------------------------

        private void Awake()
        {
            owner = GetComponentInParent<IDamageable>();
            ownerObject = owner is Component component ? component.gameObject : gameObject;
        }

        private void Update()
        {
            // Unscaled supaya orb tetap berputar lincah saat dunia slowmo.
            UpdateOrbit(Time.unscaledDeltaTime);

            if (canFire && orbs.Count > 0 && Time.time >= nextFireTime)
                FireNextOrb();
        }

        private void OnDestroy()
        {
            foreach (WonderOrb orb in orbs)
            {
                if (orb != null)
                    Destroy(orb.gameObject);
            }
        }

        // ------------------------------------------------------------------
        // Logika internal
        // ------------------------------------------------------------------

        private void UpdateOrbit(float deltaTime)
        {
            if (orbs.Count == 0)
                return;

            spinAngle += spinSpeed * deltaTime;
            float spacing = 360f / orbs.Count;
            float follow = 1f - Mathf.Exp(-followSharpness * deltaTime);

            for (int i = 0; i < orbs.Count; i++)
            {
                float angle = (spinAngle + i * spacing) * Mathf.Deg2Rad;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * verticalScale) * radius;
                Vector2 slot = (Vector2)transform.position + offset;

                WonderOrb orb = orbs[i];
                orb.transform.position = Vector2.Lerp(orb.transform.position, slot, follow);

                // Setengah orbit bagian bawah ada di depan player, bagian atas di belakangnya.
                orb.SetInFront(Mathf.Sin(angle) < 0f);
            }
        }

        private void FireNextOrb()
        {
            nextFireTime = Time.time + fireInterval;

            CollectTargets(transform.position);
            if (targets.Count == 0)
                return;

            // Bergiliran ke musuh terdekat, terdekat kedua, dan seterusnya, supaya damage tersebar.
            OrbTarget target = targets[firedThisVolley % targets.Count];
            bool isFirstInVolley = firedThisVolley == 0;
            firedThisVolley++;

            WonderOrb orb = orbs[0];
            orbs.RemoveAt(0);
            if (orbs.Count == 0)
                firedThisVolley = 0;

            orb.Launch(target, transform.position);
            SoundManager.Play(SfxID.ThrowOrb);

            if (isFirstInVolley)
                TargetLocked?.Invoke(target.AimPoint);
        }

        private void CollectTargets(Vector2 center)
        {
            targets.Clear();

            foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, targetRange))
            {
                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable == null || damageable == owner || !damageable.IsAlive)
                    continue;

                // Satu musuh bisa punya beberapa collider; cukup dihitung sekali.
                if (targets.Exists(target => target.Damageable == damageable))
                    continue;

                targets.Add(new OrbTarget(damageable, hit));
            }

            targets.Sort((a, b) => DistanceSqr(a, center).CompareTo(DistanceSqr(b, center)));
        }

        private static float DistanceSqr(OrbTarget target, Vector2 center) => (target.AimPoint - center).sqrMagnitude;
    }
}
