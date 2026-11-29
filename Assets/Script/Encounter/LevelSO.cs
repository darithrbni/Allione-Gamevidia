using UnityEngine;

namespace SchoolTheTeach.Encounter
{
    [CreateAssetMenu(menuName = "School the Teach/Level")]
    public class LevelSO : ScriptableObject
    {
        [Tooltip("Daftar block urut dari kiri ke kanan. Urutannya harus sama dengan array blockRoots di BlockRunner.")]
        public BlockSO[] blocks = new BlockSO[0];
    }
}
