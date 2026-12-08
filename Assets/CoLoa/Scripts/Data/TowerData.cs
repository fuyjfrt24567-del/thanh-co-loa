using System;
using UnityEngine;

namespace CoLoa
{
    /// <summary>Dữ liệu một loại trụ phòng thủ (ScriptableObject - thiết kế hướng dữ liệu).</summary>
    [CreateAssetMenu(menuName = "Co Loa/Tower Data")]
    public class TowerData : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public TowerKind kind;
        public int order;
        public int cost;
        public string hotkey;
        public TowerLevel[] levels;

        public int MaxLevel => levels.Length;

        public int TotalInvested(int level)
        {
            int total = cost;
            for (int i = 1; i < level && i < levels.Length; i++) total += levels[i].upgradeCost;
            return total;
        }
    }
}
