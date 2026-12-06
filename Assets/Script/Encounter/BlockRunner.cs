using System.Collections.Generic;
using SchoolTheTeach.Actor;
using SchoolTheTeach.Combat;
using SchoolTheTeach.Enemy;
using SchoolTheTeach.Test;
using UnityEngine;

namespace SchoolTheTeach.Encounter
{
    public class BlockRunner : MonoBehaviour
    {
        [SerializeField] LevelSO level;
        [SerializeField] Transform player;
        [SerializeField] CameraFollow cameraFollow;
        [Tooltip("Kosongkan untuk dicari otomatis di player. Dipakai menahan player di dalam block.")]
        [SerializeField] PlayerBoundsGate playerGate;
        [SerializeField] int activeWindow = 1;
        [SerializeField] float viewMargin = 0.8f;
        [Tooltip("Jeda minimum sebelum block dimatikan. Default 0.5 detik.")]
        [Min(0f)] [SerializeField] float deactivateDelay = 0.5f;

        [Tooltip("Batas maksimum menunggu kamera berhenti. Kalau kamera masih bergerak sampai waktu ini, block tetap dimatikan. Default 2 detik.")]
        [Min(0f)] [SerializeField] float deactivateTimeout = 2f;

        class BlockRuntime
        {
            public GameObject root;
            public float minX;
            public float maxX;
            public float anchorX;
            public readonly List<HealthComponent> enemies = new List<HealthComponent>();
            public bool spawned;
            public bool cleared;
        }

        BlockRuntime[] blocks;
        float[] deactivateAt;
        float[] forceDeactivateAt;
        float floorX;
        bool locked;
        public bool HasWon { get; private set; }
        public bool HasLost { get; private set; }

        public int CurrentIndex { get; private set; } = -1;
        public int BlockCount => blocks != null ? blocks.Length : 0;

        public BlockSO CurrentBlock =>
            level != null && level.blocks != null && CurrentIndex >= 0 && CurrentIndex < level.blocks.Length
                ? level.blocks[CurrentIndex]
                : null;

        public int AliveInCurrent
        {
            get
            {
                if (blocks == null || CurrentIndex < 0) return 0;
                int alive = 0;
                foreach (var e in blocks[CurrentIndex].enemies) if (e != null && e.IsAlive) alive++;
                return alive;
            }
        }

        void Awake()
        {
            if (cameraFollow == null) cameraFollow = FindObjectOfType<CameraFollow>();
            if (player == null)
            {
                var walker = FindObjectOfType<PlaceholderWalker>();
                if (walker != null) player = walker.transform;
            }

            if (playerGate == null && player != null) playerGate = player.GetComponentInChildren<PlayerBoundsGate>(true);

            BuildBlocks();
            EnterBlock(0);
        }

        void BuildBlocks()
        {
            var defs = level != null ? level.blocks : null;
            blocks = new BlockRuntime[defs != null ? defs.Length : 0];
            deactivateAt = new float[blocks.Length];
            forceDeactivateAt = new float[blocks.Length];
            for (int i = 0; i < deactivateAt.Length; i++)
            {
                deactivateAt[i] = -1f;
                forceDeactivateAt[i] = -1f;
            }
            if (blocks.Length == 0) return;

            var container = new GameObject("Blocks").transform;
            float cursor = 0f;
            float halfWidth = HalfWidth();

            for (int i = 0; i < blocks.Length; i++)
            {
                var def = defs[i];
                var runtime = new BlockRuntime { minX = cursor, maxX = cursor };

                if (def != null && def.blockPrefab != null)
                {
                    runtime.root = Instantiate(def.blockPrefab, Vector3.zero, Quaternion.identity, container);

                    if (TryGetBounds(runtime.root, out Bounds bounds))
                    {
                        runtime.root.transform.position += new Vector3(cursor - bounds.min.x, 0f, 0f);
                        runtime.maxX = cursor + bounds.size.x;
                    }

                    runtime.root.SetActive(false);
                }

                float maxAnchor = Mathf.Max(runtime.minX + halfWidth, runtime.maxX - halfWidth);
                runtime.anchorX = maxAnchor + (def != null ? def.anchorOffset : 0f);

                blocks[i] = runtime;
                cursor = runtime.maxX;
            }
        }

        void Update()
        {
            ProcessDeactivations();
            if (player == null || blocks == null || blocks.Length == 0) return;

            CheckOutcome();

            // block baru dibuka setelah musuh di block ini habis, bukan begitu player menyentuh ujung block
            var current = blocks[CurrentIndex];
            if (player.position.x >= current.maxX - 0.1f && CurrentIndex + 1 < blocks.Length && AliveIn(CurrentIndex) == 0)
                EnterBlock(CurrentIndex + 1);

            if (AnyEnemyOnScreen())
            {
                cameraFollow.LockAt(blocks[CurrentIndex].anchorX);
                ClampPlayerToView();
                locked = true;
            }
            else if (locked)
            {
                ReleaseFromLock();
                locked = false;
            }
        }

        public void EnterBlock(int index)
        {
            CurrentIndex = index;
            locked = false;

            for (int i = 0; i < blocks.Length; i++)
            {
                if (blocks[i].root == null) continue;

                bool shouldBeActive = i >= index && i <= index + activeWindow;
                if (shouldBeActive)
                {
                    deactivateAt[i] = -1f;
                    blocks[i].root.SetActive(true);
                }
                else if (blocks[i].root.activeSelf && deactivateAt[i] < 0f)
                {
                    deactivateAt[i] = Time.time + deactivateDelay;
                    forceDeactivateAt[i] = Time.time + deactivateTimeout;
                }
            }

            SpawnBlock(index);
            SpawnBlock(index + 1);

            var block = blocks[index];
            floorX = block.minX;

            if (cameraFollow != null)
            {
                cameraFollow.SetBlockBounds(floorX, block.maxX);
                cameraFollow.Unlock();
            }

            SetPlayerBounds(floorX, block.maxX);
        }

        void ProcessDeactivations()
        {
            if (deactivateAt == null) return;

            bool cameraSettled = cameraFollow == null || cameraFollow.IsSettled;

            for (int i = 0; i < deactivateAt.Length; i++)
            {
                if (deactivateAt[i] < 0f || Time.time < deactivateAt[i]) continue;

                // block yang masih ada musuh jangan dimatikan, kalau tidak musuhnya ikut terhapus
                if (blocks[i].spawned && AliveIn(i) > 0) continue;

                // tunggu kamera benar-benar berhenti, tapi jangan sampai menunggu selamanya
                if (!cameraSettled && Time.time < forceDeactivateAt[i]) continue;

                deactivateAt[i] = -1f;
                forceDeactivateAt[i] = -1f;

                if (blocks[i].spawned) DespawnBlock(i);
                if (blocks[i].root != null) blocks[i].root.SetActive(false);
            }
        }

        void CheckOutcome()
        {
            if (HasWon || HasLost) return;

            // player dan musuh memakai kelas HP berbeda, jadi cek lewat IDamageable.
            var playerTarget = player != null ? player.GetComponent<IDamageable>() : null;

            if (playerTarget != null && !playerTarget.IsAlive)
            {
                HasLost = true;
                FreezePlayer();
                Debug.Log("[Game] LOSE");
                return;
            }

            if (blocks == null || blocks.Length == 0) return;

            var last = blocks[blocks.Length - 1];
            if (player.position.x >= last.maxX - 0.1f)
            {
                HasWon = true;
                FreezePlayer();
                Debug.Log("[Game] WIN");
            }
        }

        void FreezePlayer()
        {
            if (player == null) return;

            var walker = player.GetComponent<PlaceholderWalker>();
            if (walker != null)
            {
                walker.SetFrozen(true);
                return;
            }

            // Player asli (prefab dari Dzakir) dibekukan dengan mematikan input-nya.
            foreach (var input in player.GetComponentsInChildren<PlayerMovementInput>()) input.enabled = false;
            foreach (var input in player.GetComponentsInChildren<PlayerAttackInput>()) input.enabled = false;
        }

        void SpawnBlock(int index)
        {
            if (index < 0 || index >= blocks.Length) return;

            var runtime = blocks[index];
            if (runtime.spawned || runtime.cleared) return;
            runtime.spawned = true;

            if (runtime.root == null) return;

            foreach (var marker in runtime.root.GetComponentsInChildren<EnemySpawnPoint>(true))
            {
                if (marker == null || marker.EnemyPrefab == null) continue;

                var go = Instantiate(marker.EnemyPrefab, marker.transform.position, Quaternion.identity, runtime.root.transform);

                var target = go.GetComponent<HealthComponent>();
                if (target == null) continue;

                runtime.enemies.Add(target);

                var brain = go.GetComponent<EnemyBrain>();
                if (brain != null)
                {
                    brain.SetTarget(player);
                    brain.SetRoamSize(marker.RoamSize);
                    brain.SetHoldRoamArea(marker.HoldRoamArea);
                    brain.SetBlockBounds(runtime.minX, runtime.maxX);
                }
            }
        }

        void DespawnBlock(int index)
        {
            if (index < 0 || index >= blocks.Length) return;

            foreach (var enemy in blocks[index].enemies)
                if (enemy != null) Destroy(enemy.gameObject);

            blocks[index].enemies.Clear();
            blocks[index].spawned = false;
            blocks[index].cleared = true;
        }

        void ClampPlayerToView()
        {
            var cam = CameraOf();
            if (cam == null) return;

            float left = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, 0f)).x + viewMargin;
            float right = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, 0f)).x - viewMargin;
            SetPlayerBounds(left, right);
        }

        void ReleaseFromLock()
        {
            var cam = CameraOf();
            var block = blocks[CurrentIndex];

            if (cam != null) floorX = Mathf.Max(block.minX, cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, 0f)).x);

            if (cameraFollow != null)
            {
                cameraFollow.SetBlockBounds(floorX, block.maxX);
                cameraFollow.Unlock();
            }

            SetPlayerBounds(floorX, block.maxX);
        }

        bool AnyEnemyOnScreen()
        {
            if (blocks == null || CurrentIndex < 0) return false;

            bool anyVisible = false;

            foreach (var enemy in blocks[CurrentIndex].enemies)
            {
                if (enemy == null || !enemy.IsAlive) continue;

                bool visible = IsOnScreen(enemy.transform.position.x);
                var brain = enemy.GetComponent<EnemyBrain>();
                if (brain != null && visible) brain.SetAware(true);

                if (visible) anyVisible = true;
            }

            return anyVisible;
        }

        bool IsOnScreen(float worldX)
        {
            var cam = CameraOf();
            if (cam == null) return false;

            float left = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, 0f)).x;
            float right = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, 0f)).x;
            return worldX >= left && worldX <= right;
        }

        void SetPlayerBounds(float min, float max)
        {
            var walker = player != null ? player.GetComponent<PlaceholderWalker>() : null;
            if (walker != null) walker.SetBounds(min, max);

            if (playerGate != null) playerGate.SetBounds(min, max);
        }

        int AliveIn(int index)
        {
            if (blocks == null || index < 0 || index >= blocks.Length) return 0;

            int alive = 0;
            foreach (var enemy in blocks[index].enemies)
                if (enemy != null && enemy.IsAlive) alive++;

            return alive;
        }

        static bool TryGetBounds(GameObject go, out Bounds bounds)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = new Bounds(go.transform.position, Vector3.zero);
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return true;
        }

        float HalfWidth()
        {
            var cam = CameraOf();
            return cam != null ? cam.orthographicSize * cam.aspect : 1f;
        }

        UnityEngine.Camera CameraOf() =>
            cameraFollow != null ? cameraFollow.GetComponent<UnityEngine.Camera>() : null;

        public void KillEnemiesInCurrentBlock()
        {
            if (blocks == null || CurrentIndex < 0) return;

            foreach (var enemy in blocks[CurrentIndex].enemies)
            {
                if (enemy == null || !enemy.IsAlive) continue;
                enemy.Kill();
            }
        }
    }
}
