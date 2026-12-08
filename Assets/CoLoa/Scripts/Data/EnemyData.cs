using System;
using UnityEngine;

namespace CoLoa
{
    /// <summary>Dữ liệu một loại quân địch.</summary>
    [CreateAssetMenu(menuName = "Co Loa/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        public string id;
        public string displayName;
        public EnemyKind kind;
        public float maxHp = 50f;
        [Tooltip("Tốc độ (đơn vị/giây)")]
        public float speed = 2f;
        [Tooltip("Giáp: trừ thẳng vào sát thương mỗi đòn")]
        public float armor;
        public int reward = 5;
        [Tooltip("Số máu thành bị mất khi lọt vào")]
        public int castleDamage = 1;
        public float modelScale = 1f;
        public bool isBoss;
    }
}
