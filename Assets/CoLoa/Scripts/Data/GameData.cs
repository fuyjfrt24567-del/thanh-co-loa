using System;
using UnityEngine;

namespace CoLoa
{
    public enum TowerKind { Archer, Crossbow, Catapult, Drum }

    public enum EnemyKind { Footman, Cavalry, Shield, Elephant, General }

    /// <summary>Chỉ số của trụ ở một cấp (cấp 1, 2, 3).</summary>
    [Serializable]
    public class TowerLevel
    {
        [Tooltip("Giá nâng lên cấp này (cấp 1 = 0, dùng giá xây của trụ)")]
        public int upgradeCost;
        public float range = 6f;
        public float damage = 10f;
        [Tooltip("Số phát bắn mỗi giây")]
        public float fireRate = 1f;
        [Tooltip("Bán kính sát thương lan (máy bắn đá)")]
        public float splashRadius;
        [Tooltip("Số địch tên xuyên qua (nỏ thần)")]
        public int pierce = 1;
        [Tooltip("Tỉ lệ làm chậm 0..1 (trống đồng)")]
        public float slow;
    }

    /// <summary>Một nhóm quân trong một đợt tấn công.</summary>
    [Serializable]
    public class SpawnGroup
    {
        public string enemyId;
        public int count = 5;
        [Tooltip("Giây giữa 2 lính")]
        public float interval = 1f;
        [Tooltip("Giây chờ trước khi nhóm bắt đầu (tính từ đầu đợt)")]
        public float delay;
        [Tooltip("-1 = luân phiên các cổng; >=0 = chỉ số cổng xuất quân")]
        public int spawnIndex = -1;
    }

    [Serializable]
    public class WaveData
    {
        public SpawnGroup[] groups;
    }
}
