using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Bảng màu duy nhất của game (art bible). Mọi màu trong game đều lấy từ đây.
    /// Phong cách: "Mô hình sa bàn Âu Lạc - khối hình đơn giản, điểm nhấn đồng thau và sơn mài,
    /// ánh nắng chiều ấm áp".
    /// </summary>
    public static class Palette
    {
        static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        // Địa hình
        public static readonly Color Grass = H("#7FA35B");      // ruộng lúa - ô xây được
        public static readonly Color GrassDark = H("#5E8746");
        public static readonly Color Ground = H("#4C6B3A");     // nền ngoài bản đồ
        public static readonly Color Path = H("#C9A26B");       // đường đất nện
        public static readonly Color PathDark = H("#A9824F");
        public static readonly Color Rampart = H("#9C6B4A");    // tường thành đất
        public static readonly Color Water = H("#4F8FA6");      // hào nước
        public static readonly Color Leaf = H("#4E7A3A");
        public static readonly Color LeafLight = H("#6E9A48");
        public static readonly Color Stone = H("#A39A8C");
        public static readonly Color Wood = H("#7A5233");
        public static readonly Color WoodLight = H("#9C7048");
        public static readonly Color Straw = H("#D9B873");      // rơm, mái tranh
        public static readonly Color Thatch = H("#B8955A");
        public static readonly Color Bamboo = H("#8DB255");
        public static readonly Color BambooDark = H("#5F8A3A");
        public static readonly Color Banana = H("#7DB34A");
        public static readonly Color Paddy = H("#7FB5A8");      // nước ruộng
        public static readonly Color Seedling = H("#A3CF5E");   // mạ non
        public static readonly Color Flower = H("#E58BA0");     // hoa sen / hoa dại
        public static readonly Color TerrainLow = H("#6E9450");
        public static readonly Color TerrainMid = H("#5A8240");
        public static readonly Color TerrainHigh = H("#8C8A6E");
        public static readonly Color Mountain = H("#6F8296");
        public static readonly Color MountainFar = H("#93A6BA");
        public static readonly Color Cloud = H("#FFF6E8");
        public static readonly Color Fire = H("#FF8A2B");
        public static readonly Color FireCore = H("#FFE08A");

        // Công trình phe ta
        public static readonly Color Roof = H("#B5452F");       // mái ngói son
        public static readonly Color Bronze = H("#C08A3E");     // đồng thau Đông Sơn
        public static readonly Color Jade = H("#2F6B5E");       // màu phe ta

        // Quân địch
        public static readonly Color EnemyIron = H("#3E3A44");
        public static readonly Color EnemyRed = H("#8E2B2B");
        public static readonly Color EnemySkin = H("#D9A67A");
        public static readonly Color Elephant = H("#857B80");

        // Chung
        public static readonly Color Shadow = H("#2C2A3A");
        public static readonly Color Gold = H("#F2C14E");       // accent: vàng, điểm nhấn
        public static readonly Color Cream = H("#F4E9D0");      // chữ sáng
        public static readonly Color Ink = H("#1F2230");        // nền bảng UI
        public static readonly Color InkLight = H("#2E3346");
        public static readonly Color Danger = H("#D9503F");
        public static readonly Color Good = H("#6BBF59");
        public static readonly Color SkyTop = H("#8DB8D1");
        public static readonly Color SkyHorizon = H("#F2D9B0");
        public static readonly Color SunLight = H("#FFE6C4");

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
