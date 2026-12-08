using System;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Dữ liệu một màn chơi. Bản đồ mô tả bằng các dòng ký tự:
    /// '.' cỏ (xây được) · '#' đường · 'S' cổng giặc · 'C' thành · 'T' cây · 'R' đá · 'W' nước · 'H' nhà
    /// </summary>
    [CreateAssetMenu(menuName = "Co Loa/Level Data")]
    public class LevelData : ScriptableObject
    {
        public string id;
        public int number;
        public string title;
        [TextArea] public string story;
        public int startGold = 200;
        public int lives = 20;
        public float hpMultiplier = 1f;
        [Tooltip("Hàng 0 là phía bắc (trên cùng)")]
        public string[] map;
        public WaveData[] waves;
    }
}
