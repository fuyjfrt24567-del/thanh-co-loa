using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Mô hình bối cảnh low-poly: cây cối, nhà sàn, ruộng lúa, thuyền, đuốc, cờ, chòi canh, mây, chim, núi...
    /// Quy ước: đối tượng có tên bắt đầu bằng "~" là phần CHUYỂN ĐỘNG (không được gộp tĩnh - static batching).
    /// </summary>
    public static partial class ModelFactory
    {
        public const string DynamicPrefix = "~";
        static readonly Color Plaster = new(0.82f, 0.70f, 0.52f);

        static float H(float seed, float k) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f + k * 78.233f) * 43758.5453f, 1f);
        static int V(float seed, float k) => Mathf.FloorToInt(H(seed, k) * MeshFactory.VariantCount);
        /// <summary>Material có màu được làm tròn (20 mức/kênh) để các vật gần màu nhau dùng chung material → gộp vẽ tốt hơn.</summary>
        static Material L(Color c, float s = 0.1f) => Mats.Lit(new Color(Mathf.Round(c.r * 20f) / 20f, Mathf.Round(c.g * 20f) / 20f, Mathf.Round(c.b * 20f) / 20f, 1f), s);

        static Transform Dyn(Transform parent, string name, Vector3 pos)
        {
            var t = Node(parent, DynamicPrefix + name, pos);
            return t;
        }

        // =============================================================== Cây cối
        /// <summary>Cây (ngẫu nhiên giữa cây lá rộng và cây cau) — dùng chung cho bản đồ.</summary>
        public static GameObject Tree(Transform parent, Vector3 pos, float seed)
        {
            return H(seed, 1) > 0.35f ? BroadTree(parent, pos, seed, 1f).gameObject : PalmTree(parent, pos, seed, 1f).gameObject;
        }

        /// <summary>Cây lá rộng: thân 8 cạnh + 2-3 khối tán méo.</summary>
        public static Transform BroadTree(Transform parent, Vector3 pos, float seed, float size)
        {
            var root = Node(parent, "Tree", pos);
            root.localRotation = Quaternion.Euler(0, H(seed, 2) * 360f, 0);
            root.localScale = Vector3.one * size * (0.8f + 0.45f * H(seed, 3));
            float tilt = (H(seed, 4) - 0.5f) * 8f;
            Part(root, Shape.LowCylinder, new Vector3(0, 0.6f, 0), new Vector3(0.26f, 1.2f, 0.26f), new Vector3(tilt, 0, tilt * 0.5f), L(Palette.Wood));
            var crown = Dyn(root, "Crown", new Vector3(0, 1.1f, 0));
            Color leaf = Color.Lerp(Palette.Leaf, Palette.LeafLight, H(seed, 5) * 0.8f);
            PartV(crown, Shape.Blob, V(seed, 6), new Vector3(0, 0.75f, 0), new Vector3(1.8f, 1.45f, 1.7f), new Vector3(0, H(seed, 7) * 90, 0), L(leaf));
            PartV(crown, Shape.Blob, V(seed, 8), new Vector3(0.55f, 0.45f, 0.25f), new Vector3(1.1f, 0.95f, 1.1f), Vector3.zero, L(Color.Lerp(leaf, Palette.LeafLight, 0.35f)));
            if (H(seed, 9) > 0.4f)
                PartV(crown, Shape.Blob, V(seed, 10), new Vector3(-0.45f, 1.25f, -0.2f), new Vector3(0.95f, 0.8f, 0.95f), Vector3.zero, L(Color.Lerp(leaf, Palette.Leaf, 0.5f)));
            return root;
        }

        /// <summary>Cây cau: thân mảnh hơi cong + tàu lá xoè.</summary>
        public static Transform PalmTree(Transform parent, Vector3 pos, float seed, float size)
        {
            var root = Node(parent, "Palm", pos);
            root.localRotation = Quaternion.Euler(0, H(seed, 2) * 360f, 0);
            root.localScale = Vector3.one * size * (0.85f + 0.35f * H(seed, 3));
            var trunk = L(Color.Lerp(Palette.Wood, Palette.Stone, 0.35f));
            float lean = 4f + H(seed, 4) * 6f;
            var p = Vector3.zero;
            for (int i = 0; i < 4; i++)
            {
                var seg = Part(root, Shape.LowCylinder, p + new Vector3(0, 0.45f, 0), new Vector3(0.16f - i * 0.015f, 0.9f, 0.16f - i * 0.015f), new Vector3(lean * (i + 1) * 0.5f, 0, 0), trunk);
                p += seg.transform.localRotation * new Vector3(0, 0.88f, 0);
            }
            var crown = Dyn(root, "Crown", p);
            var leaf = L(Color.Lerp(Palette.LeafLight, Palette.Banana, 0.4f));
            int fronds = 7;
            for (int i = 0; i < fronds; i++)
            {
                float yaw = i * 360f / fronds + H(seed, 10 + i) * 20f;
                var holder = Node(crown, "Frond", Vector3.zero);
                holder.localRotation = Quaternion.Euler(0, yaw, 0);
                PartV(holder, Shape.Blob, V(seed, 20 + i), new Vector3(0, -0.15f, 0.75f), new Vector3(0.38f, 0.07f, 1.7f), new Vector3(28f, 0, 0), leaf);
            }
            for (int i = 0; i < 3; i++)
                Part(crown, Shape.Sphere, new Vector3(Mathf.Cos(i * 2.1f) * 0.14f, -0.15f, Mathf.Sin(i * 2.1f) * 0.14f), Vector3.one * 0.16f, Vector3.zero, L(new Color(0.42f, 0.5f, 0.2f)));
            return root;
        }

        /// <summary>Bụi tre (lũy tre làng): nhiều thân tre cao, đung đưa theo gió.</summary>
        public static Transform Bamboo(Transform parent, Vector3 pos, float seed, float size = 1f)
        {
            var root = Node(parent, "Bamboo", pos);
            root.localScale = Vector3.one * size;
            var sway = Dyn(root, "Culms", Vector3.zero);
            int n = 7 + Mathf.FloorToInt(H(seed, 1) * 6);
            for (int i = 0; i < n; i++)
            {
                float a = H(seed, 10 + i) * Mathf.PI * 2, r = H(seed, 30 + i) * 0.6f;
                float h = 3f + H(seed, 50 + i) * 2f;
                var basePos = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                var tilt = new Vector3(Mathf.Sin(a) * 9f, 0, -Mathf.Cos(a) * 9f);
                var culm = Node(sway, "Culm", basePos);
                culm.localRotation = Quaternion.Euler(tilt);
                Part(culm, Shape.LowCylinder, new Vector3(0, h / 2, 0), new Vector3(0.09f, h, 0.09f), Vector3.zero, L(i % 3 == 0 ? Palette.BambooDark : Palette.Bamboo));
                for (int k = 0; k < 2; k++)
                    PartV(culm, Shape.Blob, V(seed, 70 + i * 3 + k), new Vector3((k - 0.5f) * 0.5f, h - 0.4f - k * 0.7f, 0.1f), new Vector3(0.9f, 0.35f, 0.6f), new Vector3(0, i * 40, 15), L(k == 0 ? Palette.Bamboo : Palette.LeafLight));
            }
            return root;
        }

        /// <summary>Cây chuối: lá to cong xuống.</summary>
        public static Transform BananaTree(Transform parent, Vector3 pos, float seed)
        {
            var root = Node(parent, "Banana", pos);
            root.localRotation = Quaternion.Euler(0, H(seed, 1) * 360, 0);
            Part(root, Shape.LowCylinder, new Vector3(0, 0.55f, 0), new Vector3(0.22f, 1.1f, 0.22f), Vector3.zero, L(new Color(0.55f, 0.62f, 0.32f)));
            var crown = Dyn(root, "Crown", new Vector3(0, 1.05f, 0));
            for (int i = 0; i < 5; i++)
            {
                var h = Node(crown, "Leaf", Vector3.zero);
                h.localRotation = Quaternion.Euler(0, i * 72 + H(seed, i) * 25, 0);
                PartV(h, Shape.Blob, V(seed, 10 + i), new Vector3(0, 0.15f, 0.6f), new Vector3(0.55f, 0.06f, 1.4f), new Vector3(-20 + H(seed, 20 + i) * 35, 0, 0), L(Palette.Banana));
            }
            return root;
        }

        public static Transform Bush(Transform parent, Vector3 pos, float seed, float size = 1f)
        {
            var root = Node(parent, "Bush", pos);
            root.localScale = Vector3.one * size * (0.7f + 0.5f * H(seed, 1));
            var c = Color.Lerp(Palette.Leaf, Palette.LeafLight, H(seed, 2));
            PartV(root, Shape.Blob, V(seed, 3), new Vector3(0, 0.3f, 0), new Vector3(1.1f, 0.75f, 1f), Vector3.zero, L(c));
            PartV(root, Shape.Blob, V(seed, 4), new Vector3(0.45f, 0.22f, 0.2f), new Vector3(0.7f, 0.55f, 0.7f), Vector3.zero, L(Color.Lerp(c, Palette.LeafLight, 0.4f)));
            if (H(seed, 5) > 0.55f)
                for (int i = 0; i < 4; i++)
                    Part(root, Shape.Sphere, new Vector3((H(seed, 10 + i) - 0.5f) * 0.9f, 0.55f + H(seed, 20 + i) * 0.15f, (H(seed, 30 + i) - 0.5f) * 0.7f), Vector3.one * 0.12f, Vector3.zero, L(i % 2 == 0 ? Palette.Flower : Palette.Cream));
            return root;
        }

        public static GameObject Rock(Transform parent, Vector3 pos, float seed) => RockV(parent, pos, seed, 1f).gameObject;

        public static Transform RockV(Transform parent, Vector3 pos, float seed, float size)
        {
            var root = Node(parent, "Rock", pos);
            root.localRotation = Quaternion.Euler(0, H(seed, 1) * 360f, 0);
            root.localScale = Vector3.one * size;
            var stone = L(Color.Lerp(Palette.Stone, Palette.TerrainHigh, H(seed, 2) * 0.5f));
            PartV(root, Shape.Rock, V(seed, 3), new Vector3(0, 0.25f, 0), new Vector3(1.2f, 0.75f, 1f), Vector3.zero, stone);
            PartV(root, Shape.Rock, V(seed, 4), new Vector3(0.6f, 0.12f, 0.35f), new Vector3(0.55f, 0.4f, 0.5f), new Vector3(10, 30, 0), L(Palette.Stone * 0.88f + Color.black * 0.12f));
            if (H(seed, 5) > 0.5f) Bush(root, new Vector3(-0.55f, 0, -0.3f), seed + 3, 0.5f);
            return root;
        }

        public static void GrassTuft(Transform parent, Vector3 pos, float seed)
        {
            var c = L(Color.Lerp(Palette.LeafLight, Palette.Seedling, H(seed, 1) * 0.6f));
            for (int i = 0; i < 3; i++)
                Part(parent, Shape.LowCone, pos + new Vector3((i - 1) * 0.08f, 0.14f, (H(seed, i) - 0.5f) * 0.1f), new Vector3(0.09f, 0.3f + H(seed, 5 + i) * 0.15f, 0.09f), new Vector3((i - 1) * 14f, 0, 0), c);
        }

        public static void Flowers(Transform parent, Vector3 pos, float seed)
        {
            var colors = new[] { Palette.Cream, Palette.Gold, Palette.Flower };
            int n = 3 + Mathf.FloorToInt(H(seed, 1) * 3);
            var stem = L(Palette.LeafLight);
            for (int i = 0; i < n; i++)
            {
                var p = pos + new Vector3((H(seed, 10 + i) - 0.5f) * 0.6f, 0, (H(seed, 20 + i) - 0.5f) * 0.6f);
                Part(parent, Shape.Cube, p + new Vector3(0, 0.12f, 0), new Vector3(0.025f, 0.24f, 0.025f), Vector3.zero, stem);
                Part(parent, Shape.Sphere, p + new Vector3(0, 0.26f, 0), Vector3.one * 0.11f, Vector3.zero, L(colors[(i + Mathf.FloorToInt(seed * 7)) % colors.Length]));
            }
        }

        // =============================================================== Làng quê
        /// <summary>Nhà sàn mái tranh hai dốc, có cầu thang.</summary>
        public static GameObject House(Transform parent, Vector3 pos, float seed) => StiltHouse(parent, pos, Mathf.Round(H(seed, 1) * 4) * 90f + 8f, seed, 0.85f).gameObject;

        public static Transform StiltHouse(Transform parent, Vector3 pos, float yaw, float seed, float size = 1f)
        {
            var root = Node(parent, "StiltHouse", pos);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            root.localScale = Vector3.one * size;
            var wood = L(Palette.Wood);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.95f + (i % 3) * 0.95f, z = i < 3 ? -0.65f : 0.65f;
                Part(root, Shape.LowCylinder, new Vector3(x, 0.45f, z), new Vector3(0.12f, 0.9f, 0.12f), Vector3.zero, wood);
            }
            Part(root, Shape.Cube, new Vector3(0, 0.92f, 0), new Vector3(2.3f, 0.1f, 1.7f), Vector3.zero, L(Palette.WoodLight));
            Part(root, Shape.Cube, new Vector3(0, 1.38f, 0), new Vector3(2.0f, 0.82f, 1.35f), Vector3.zero, L(Plaster));
            Part(root, Shape.Cube, new Vector3(0.4f, 1.3f, 0.68f), new Vector3(0.42f, 0.62f, 0.02f), Vector3.zero, L(Palette.Shadow));
            Part(root, Shape.Cube, new Vector3(-0.55f, 1.45f, 0.68f), new Vector3(0.32f, 0.26f, 0.02f), Vector3.zero, L(Palette.Wood));
            Part(root, Shape.Gable, new Vector3(0, 1.72f, 0), new Vector3(2.9f, 1.15f, 2.15f), Vector3.zero, L(Color.Lerp(Palette.Thatch, Palette.Straw, H(seed, 2) * 0.6f))).name = "Roof";
            Part(root, Shape.Cube, new Vector3(0, 2.88f, 0), new Vector3(3.0f, 0.08f, 0.12f), Vector3.zero, wood);
            // cầu thang
            var stair = Node(root, "Stair", new Vector3(0.4f, 0, 1.15f));
            stair.localRotation = Quaternion.Euler(-35, 0, 0);
            Part(stair, Shape.Cube, new Vector3(-0.22f, 0.55f, 0), new Vector3(0.05f, 1.15f, 0.05f), Vector3.zero, wood);
            Part(stair, Shape.Cube, new Vector3(0.22f, 0.55f, 0), new Vector3(0.05f, 1.15f, 0.05f), Vector3.zero, wood);
            for (int i = 0; i < 4; i++) Part(stair, Shape.Cube, new Vector3(0, 0.15f + i * 0.27f, 0), new Vector3(0.44f, 0.04f, 0.08f), Vector3.zero, wood);
            // chum nước
            Part(root, Shape.LowCylinder, new Vector3(-1.35f, 0.22f, 0.9f), new Vector3(0.38f, 0.44f, 0.38f), Vector3.zero, L(Palette.Rampart));
            return root;
        }

        public static Transform Haystack(Transform parent, Vector3 pos, float seed)
        {
            var root = Node(parent, "Haystack", pos);
            root.localScale = Vector3.one * (0.8f + H(seed, 1) * 0.4f);
            Part(root, Shape.LowCylinder, new Vector3(0, 1.0f, 0), new Vector3(0.06f, 2.0f, 0.06f), Vector3.zero, L(Palette.Wood));
            PartV(root, Shape.Blob, V(seed, 2), new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 1.2f), Vector3.zero, L(Palette.Straw));
            Part(root, Shape.LowCone, new Vector3(0, 1.15f, 0), new Vector3(1.15f, 0.9f, 1.15f), new Vector3(0, H(seed, 3) * 60, 0), L(Color.Lerp(Palette.Straw, Palette.Thatch, 0.4f)));
            return root;
        }

        public static void Fence(Transform parent, Vector3 a, Vector3 b)
        {
            var wood = L(Palette.WoodLight);
            float len = Vector3.Distance(a, b);
            int posts = Mathf.Max(2, Mathf.CeilToInt(len / 0.9f) + 1);
            var dir = (b - a).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            for (int i = 0; i < posts; i++)
                Part(parent, Shape.Cube, Vector3.Lerp(a, b, i / (posts - 1f)) + new Vector3(0, 0.3f, 0), new Vector3(0.07f, 0.6f, 0.07f), new Vector3(0, yaw, 0), wood);
            for (int r = 0; r < 2; r++)
                Part(parent, Shape.Cube, (a + b) / 2 + new Vector3(0, 0.22f + r * 0.22f, 0), new Vector3(0.04f, 0.05f, len), new Vector3(0, yaw, 0), wood);
        }

        /// <summary>Thửa ruộng lúa nước: mặt nước + bờ đất + các hàng mạ.</summary>
        public static Transform PaddyField(Transform parent, Vector3 center, float w, float d, float seed)
        {
            var root = Node(parent, "Paddy", center);
            Part(root, Shape.Cube, new Vector3(0, -0.02f, 0), new Vector3(w, 0.06f, d), Vector3.zero, Mats.Lit(Palette.Paddy, 0.85f));
            var dike = L(Color.Lerp(Palette.Path, Palette.PathDark, 0.5f));
            Part(root, Shape.Cube, new Vector3(0, 0.05f, d / 2), new Vector3(w + 0.4f, 0.16f, 0.4f), Vector3.zero, dike);
            Part(root, Shape.Cube, new Vector3(0, 0.05f, -d / 2), new Vector3(w + 0.4f, 0.16f, 0.4f), Vector3.zero, dike);
            Part(root, Shape.Cube, new Vector3(w / 2, 0.05f, 0), new Vector3(0.4f, 0.16f, d), Vector3.zero, dike);
            Part(root, Shape.Cube, new Vector3(-w / 2, 0.05f, 0), new Vector3(0.4f, 0.16f, d), Vector3.zero, dike);
            float growth = H(seed, 1);
            if (growth < 0.15f) return root; // thửa mới cày, chưa cấy
            var seed1 = L(Color.Lerp(Palette.Seedling, Palette.Straw, growth > 0.85f ? 0.6f : 0f));
            int rows = Mathf.FloorToInt((d - 0.6f) / 0.45f);
            for (int i = 0; i < rows; i++)
                Part(root, Shape.Cube, new Vector3(0, 0.1f, -d / 2 + 0.5f + i * 0.45f), new Vector3(w - 0.7f, 0.18f + growth * 0.12f, 0.14f), Vector3.zero, seed1);
            return root;
        }

        public static Transform Boat(Transform parent, Vector3 pos, float yaw)
        {
            var root = Dyn(parent, "Boat", pos);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            var hull = Part(root, Shape.Bank, new Vector3(0, 0.3f, 0), new Vector3(2.6f, 0.35f, 0.9f), new Vector3(180, 0, 0), L(Palette.WoodLight));
            hull.transform.localPosition = new Vector3(0, 0.32f, 0);
            Part(root, Shape.Cube, new Vector3(0, 0.12f, 0), new Vector3(2.1f, 0.06f, 0.5f), Vector3.zero, L(Palette.Wood));
            var fisher = Node(root, "Fisher", new Vector3(-0.5f, 0.05f, 0));
            Archer(fisher, L(Palette.Jade));
            fisher.localScale = Vector3.one * 0.75f;
            Part(root, Shape.Cube, new Vector3(0.6f, 0.6f, 0.2f), new Vector3(0.03f, 1.4f, 0.03f), new Vector3(0, 0, -40), L(Palette.Wood));
            return root;
        }

        // =============================================================== Quân sự
        /// <summary>Đuốc / đèn dầu: lửa tự phát sáng + (tuỳ chọn) đèn điểm lập loè.</summary>
        public static Transform Torch(Transform parent, Vector3 pos, bool withLight, float height = 1.4f)
        {
            var root = Node(parent, "Torch", pos);
            Part(root, Shape.LowCylinder, new Vector3(0, height / 2, 0), new Vector3(0.07f, height, 0.07f), Vector3.zero, L(Palette.Wood));
            Part(root, Shape.LowCylinder, new Vector3(0, height + 0.05f, 0), new Vector3(0.24f, 0.12f, 0.24f), Vector3.zero, Mats.Lit(Palette.Bronze, 0.5f, 0.6f));
            var flame = Dyn(root, "Flame", new Vector3(0, height + 0.2f, 0));
            PartV(flame, Shape.Blob, 1, new Vector3(0, 0.08f, 0), new Vector3(0.22f, 0.36f, 0.22f), Vector3.zero, Mats.Emissive(Palette.Fire, 3.5f));
            PartV(flame, Shape.Blob, 2, new Vector3(0, 0.05f, 0), new Vector3(0.12f, 0.22f, 0.12f), Vector3.zero, Mats.Emissive(Palette.FireCore, 4f));
            Light light = null;
            if (withLight)
            {
                var lgo = new GameObject("Light");
                lgo.transform.SetParent(flame, false);
                light = lgo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Palette.Fire;
                light.range = 6f;
                light.intensity = 2.2f;
                light.shadows = LightShadows.None;
            }
            Ambience.AddFlame(flame, light);
            return root;
        }

        /// <summary>Cờ phướn: cột + vải đung đưa theo gió.</summary>
        public static Transform Banner(Transform parent, Vector3 pos, Color main, Color trim, float height = 2.6f)
        {
            var root = Node(parent, "Banner", pos);
            Part(root, Shape.LowCylinder, new Vector3(0, height / 2, 0), new Vector3(0.07f, height, 0.07f), Vector3.zero, L(Palette.Wood));
            Part(root, Shape.Sphere, new Vector3(0, height + 0.05f, 0), Vector3.one * 0.13f, Vector3.zero, Mats.Lit(Palette.Gold, 0.6f, 0.6f));
            Part(root, Shape.Cube, new Vector3(0.3f, height - 0.08f, 0), new Vector3(0.65f, 0.05f, 0.05f), Vector3.zero, L(Palette.Wood));
            var cloth = Dyn(root, "Cloth", new Vector3(0.3f, height - 0.1f, 0));
            Part(cloth, Shape.Cube, new Vector3(0, -0.55f, 0), new Vector3(0.6f, 1.05f, 0.03f), Vector3.zero, L(main));
            Part(cloth, Shape.Cube, new Vector3(0, -1.12f, 0), new Vector3(0.6f, 0.1f, 0.035f), Vector3.zero, L(trim));
            Part(cloth, Shape.Disc, new Vector3(0, -0.5f, -0.02f), new Vector3(0.16f, 1, 0.16f), new Vector3(-90, 0, 0), L(trim));
            return root;
        }

        /// <summary>Hàng rào cọc nhọn dọc đoạn thẳng a → b.</summary>
        public static void Palisade(Transform parent, Vector3 a, Vector3 b, float seed, float spacing = 0.42f)
        {
            var wood = L(Palette.Wood);
            var woodL = L(Palette.WoodLight);
            float len = Vector3.Distance(a, b);
            int n = Mathf.Max(1, Mathf.FloorToInt(len / spacing));
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)n);
                float h = 0.95f + H(seed, i) * 0.35f;
                var m = i % 4 == 0 ? woodL : wood;
                Part(parent, Shape.LowCylinder, p + new Vector3(0, h / 2, 0), new Vector3(0.17f, h, 0.17f), new Vector3((H(seed, i + 99) - 0.5f) * 6f, 0, 0), m);
                Part(parent, Shape.LowCone, p + new Vector3(0, h + 0.12f, 0), new Vector3(0.17f, 0.25f, 0.17f), Vector3.zero, m);
            }
        }

        /// <summary>Chòi canh gỗ có mái tranh, đuốc và cờ.</summary>
        public static Transform WatchTower(Transform parent, Vector3 pos, float yaw)
        {
            var root = Node(parent, "WatchTower", pos);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            var wood = L(Palette.Wood);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.8f : 0.8f, z = i < 2 ? -0.8f : 0.8f;
                Part(root, Shape.LowCylinder, new Vector3(x, 1.9f, z), new Vector3(0.2f, 3.8f, 0.2f), new Vector3(z * 3, 0, -x * 3), wood);
            }
            Part(root, Shape.Cube, new Vector3(0, 1.4f, 0), new Vector3(1.9f, 0.08f, 0.08f), new Vector3(0, 0, 38), wood);
            Part(root, Shape.Cube, new Vector3(0, 1.4f, 0), new Vector3(0.08f, 0.08f, 1.9f), new Vector3(38, 0, 0), wood);
            Part(root, Shape.Cube, new Vector3(0, 3.8f, 0), new Vector3(2.1f, 0.14f, 2.1f), Vector3.zero, L(Palette.WoodLight));
            for (int s = 0; s < 4; s++)
            {
                var side = Quaternion.Euler(0, s * 90, 0);
                Part(root, Shape.Cube, side * new Vector3(0, 4.2f, 1.0f), new Vector3(2.1f, 0.6f, 0.07f), new Vector3(0, s * 90, 0), wood);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.9f : 0.9f, z = i < 2 ? -0.9f : 0.9f;
                Part(root, Shape.LowCylinder, new Vector3(x, 4.6f, z), new Vector3(0.1f, 1.2f, 0.1f), Vector3.zero, wood);
            }
            Part(root, Shape.Pyramid, new Vector3(0, 5.15f, 0), new Vector3(2.9f, 1.3f, 2.9f), Vector3.zero, L(Palette.Thatch)).name = "Roof";
            var guard = Node(root, "Guard", new Vector3(0.3f, 3.87f, 0.2f));
            Archer(guard, L(Palette.Jade));
            Torch(root, new Vector3(-0.75f, 3.85f, 0.95f), false, 0.7f);
            return root;
        }

        /// <summary>Lửa trại có khói bốc lên.</summary>
        public static Transform Campfire(Transform parent, Vector3 pos, bool withLight)
        {
            var root = Node(parent, "Campfire", pos);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2 / 7;
                PartV(root, Shape.Rock, i, new Vector3(Mathf.Cos(a) * 0.45f, 0.08f, Mathf.Sin(a) * 0.45f), new Vector3(0.26f, 0.18f, 0.24f), Vector3.zero, L(Palette.Stone));
            }
            Part(root, Shape.LowCylinder, new Vector3(0, 0.12f, 0), new Vector3(0.1f, 0.7f, 0.1f), new Vector3(90, 30, 0), L(Palette.Wood));
            Part(root, Shape.LowCylinder, new Vector3(0, 0.14f, 0), new Vector3(0.1f, 0.7f, 0.1f), new Vector3(90, -40, 0), L(Palette.Wood));
            var flame = Dyn(root, "Flame", new Vector3(0, 0.25f, 0));
            PartV(flame, Shape.Blob, 3, new Vector3(0, 0.15f, 0), new Vector3(0.45f, 0.6f, 0.45f), Vector3.zero, Mats.Emissive(Palette.Fire, 3.5f));
            PartV(flame, Shape.Blob, 4, new Vector3(0, 0.1f, 0), new Vector3(0.25f, 0.35f, 0.25f), Vector3.zero, Mats.Emissive(Palette.FireCore, 4f));
            Light light = null;
            if (withLight)
            {
                var lgo = new GameObject("Light");
                lgo.transform.SetParent(flame, false);
                lgo.transform.localPosition = new Vector3(0, 0.5f, 0);
                light = lgo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Palette.Fire;
                light.range = 7f;
                light.intensity = 2.5f;
            }
            Ambience.AddFlame(flame, light);
            LoopingParticles(root, new Vector3(0, 0.7f, 0), Palette.WithAlpha(Palette.Stone, 0.45f), 3f, 3.5f, 0.6f, 0.5f, -0.04f, "~Smoke");
            return root;
        }

        public static Transform Tent(Transform parent, Vector3 pos, float yaw, Color color, float size = 1f)
        {
            var root = Node(parent, "Tent", pos);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            root.localScale = Vector3.one * size;
            Part(root, Shape.Gable, Vector3.zero, new Vector3(1.8f, 1.15f, 1.5f), Vector3.zero, L(color));
            Part(root, Shape.Cube, new Vector3(0.9f, 0.35f, 0), new Vector3(0.02f, 0.6f, 0.4f), Vector3.zero, L(Palette.Shadow));
            Part(root, Shape.LowCylinder, new Vector3(0, 0.62f, 0), new Vector3(0.05f, 1.3f, 0.05f), new Vector3(0, 0, 90), L(Palette.Wood));
            return root;
        }

        /// <summary>Lính canh phe ta (đứng gác).</summary>
        public static Transform Guard(Transform parent, Vector3 pos, float yaw)
        {
            var g = Node(parent, "Guard", pos);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            Archer(g, L(Palette.Jade));
            g.localScale = Vector3.one * 1.1f;
            return g;
        }

        // =============================================================== Bầu trời & phong cảnh xa
        public static Transform Cloud(Transform parent, Vector3 pos, float seed, float size)
        {
            var root = Dyn(parent, "Cloud", pos);
            var mat = Mats.Lit(Palette.Cloud, 0.05f);
            int n = 4 + Mathf.FloorToInt(H(seed, 1) * 3);
            for (int i = 0; i < n; i++)
            {
                float x = (i - n / 2f) * 2.2f + (H(seed, 10 + i) - 0.5f) * 1.5f;
                float s = 2.6f + H(seed, 20 + i) * 2.2f - Mathf.Abs(i - n / 2f) * 0.5f;
                PartV(root, Shape.Blob, V(seed, 30 + i), new Vector3(x, s * 0.2f, (H(seed, 40 + i) - 0.5f) * 2f), new Vector3(s * 1.2f, s * 0.75f, s), Vector3.zero, mat);
            }
            root.localScale = Vector3.one * size;
            return root;
        }

        public static Transform Bird(Transform parent, out Transform wingL, out Transform wingR)
        {
            var root = Dyn(parent, "Bird", Vector3.zero);
            var dark = L(Palette.Shadow);
            PartV(root, Shape.Blob, 0, Vector3.zero, new Vector3(0.16f, 0.14f, 0.45f), Vector3.zero, dark);
            wingL = Node(root, "WingL", new Vector3(-0.05f, 0.02f, 0));
            wingR = Node(root, "WingR", new Vector3(0.05f, 0.02f, 0));
            Part(wingL, Shape.Cube, new Vector3(-0.35f, 0, 0), new Vector3(0.7f, 0.02f, 0.22f), Vector3.zero, dark);
            Part(wingR, Shape.Cube, new Vector3(0.35f, 0, 0), new Vector3(0.7f, 0.02f, 0.22f), Vector3.zero, dark);
            return root;
        }

        public static Transform Mountain(Transform parent, Vector3 pos, float height, float radius, float seed, Color color)
        {
            var root = Node(parent, "Mountain", pos);
            root.localRotation = Quaternion.Euler(0, H(seed, 1) * 360, 0);
            var m = L(color);
            PartV(root, Shape.Rock, V(seed, 2), new Vector3(0, height * 0.35f, 0), new Vector3(radius * 2f, height, radius * 1.8f), Vector3.zero, m);
            PartV(root, Shape.Rock, V(seed, 3), new Vector3(radius * 0.7f, height * 0.2f, radius * 0.2f), new Vector3(radius * 1.3f, height * 0.65f, radius * 1.2f), Vector3.zero, m);
            PartV(root, Shape.Rock, V(seed, 4), new Vector3(-radius * 0.6f, height * 0.15f, -radius * 0.3f), new Vector3(radius * 1.1f, height * 0.5f, radius * 1.1f), Vector3.zero, L(Color.Lerp(color, Palette.TerrainMid, 0.35f)));
            return root;
        }

        public static void Reeds(Transform parent, Vector3 pos, float seed)
        {
            var c = L(Color.Lerp(Palette.Bamboo, Palette.Straw, H(seed, 1) * 0.5f));
            for (int i = 0; i < 5; i++)
                Part(parent, Shape.LowCone, pos + new Vector3((H(seed, i) - 0.5f) * 0.5f, 0.3f, (H(seed, 9 + i) - 0.5f) * 0.5f), new Vector3(0.06f, 0.6f + H(seed, 20 + i) * 0.5f, 0.06f), new Vector3((H(seed, 30 + i) - 0.5f) * 20f, 0, (H(seed, 40 + i) - 0.5f) * 20f), c);
        }

        public static void LilyPad(Transform parent, Vector3 pos, float seed)
        {
            Part(parent, Shape.Disc, pos, new Vector3(0.35f + H(seed, 1) * 0.2f, 1, 0.35f + H(seed, 1) * 0.2f), new Vector3(0, H(seed, 2) * 360, 0), L(new Color(0.36f, 0.6f, 0.32f)));
            if (H(seed, 3) > 0.6f) Part(parent, Shape.Blob, pos + new Vector3(0, 0.08f, 0), Vector3.one * 0.18f, Vector3.zero, L(Palette.Flower));
        }

        /// <summary>Hệ hạt chạy liên tục (khói, bụi lơ lửng...).</summary>
        public static ParticleSystem LoopingParticles(Transform parent, Vector3 pos, Color color, float rate, float lifetime, float size, float speed, float gravity, string name, Vector3? box = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            main.prewarm = true;
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            if (box.HasValue) { shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box.Value; }
            else { shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = 0.15f; }
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1, box.HasValue ? 0f : 1.6f)));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mats.Particle();
            ps.Play();
            return ps;
        }

        // =============================================================== Thành & trại giặc
        /// <summary>
        /// Thành Cổ Loa: cổng thành bằng đất nện, lầu canh hai tầng mái son, tường cánh có hàng rào cọc,
        /// đuốc, cờ và lính gác. Mặt cổng hướng về -Z (phía con đường).
        /// </summary>
        public static GameObject Citadel(Transform parent, Vector3 pos)
        {
            var root = Node(parent, "Citadel", pos);
            var earth = L(Palette.Rampart);
            var earthDark = L(Palette.Rampart * 0.85f + Palette.Shadow * 0.15f);
            var roof = Mats.Lit(Palette.Roof, 0.25f);
            var lacquer = Mats.Lit(new Color(0.55f, 0.16f, 0.12f), 0.35f);
            var wood = L(Palette.Wood);

            // tường cánh (bờ đất hình thang) + hàng rào cọc
            foreach (var side in new[] { -1f, 1f })
            {
                Part(root, Shape.Bank, new Vector3(side * 2.35f, 0, 0.35f), new Vector3(2.9f, 1.5f, 2.2f), Vector3.zero, earth);
                Palisade(root, new Vector3(side * 1.1f, 1.45f, 0.35f), new Vector3(side * 3.7f, 1.45f, 0.35f), side + 3, 0.4f);
                Banner(root, new Vector3(side * 2.4f, 1.45f, -0.15f), Palette.Roof, Palette.Gold, 2.2f);
                Torch(root, new Vector3(side * 0.85f, 0, -1.05f), true, 1.5f);
                Guard(root, new Vector3(side * 1.35f, 0, -1.2f), 180f);
            }
            // khối cổng
            Part(root, Shape.Cube, new Vector3(0, 0.75f, 0.35f), new Vector3(2.1f, 1.5f, 2.0f), Vector3.zero, earth);
            Part(root, Shape.Cube, new Vector3(0, 1.52f, 0.35f), new Vector3(2.3f, 0.08f, 2.2f), Vector3.zero, earthDark);
            Part(root, Shape.Cube, new Vector3(0, 0.55f, -0.66f), new Vector3(0.95f, 1.1f, 0.06f), Vector3.zero, L(Palette.Shadow));
            Part(root, Shape.Cube, new Vector3(-0.32f, 0.52f, -0.72f), new Vector3(0.36f, 1.02f, 0.06f), new Vector3(0, 25, 0), L(Palette.WoodLight));
            Part(root, Shape.Cube, new Vector3(0.32f, 0.52f, -0.72f), new Vector3(0.36f, 1.02f, 0.06f), new Vector3(0, -25, 0), L(Palette.WoodLight));
            // lầu canh: cột sơn son + mái hai tầng
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.75f : 0.75f, z = i < 2 ? -0.35f : 1.05f;
                Part(root, Shape.LowCylinder, new Vector3(x, 2.0f, z), new Vector3(0.13f, 1.0f, 0.13f), Vector3.zero, lacquer);
            }
            Part(root, Shape.Cube, new Vector3(0, 1.62f, 0.35f), new Vector3(1.8f, 0.12f, 1.7f), Vector3.zero, wood);
            Part(root, Shape.Cube, new Vector3(0, 2.0f, 0.5f), new Vector3(1.3f, 0.7f, 0.9f), Vector3.zero, L(Palette.WoodLight));
            Part(root, Shape.Gable, new Vector3(0, 2.45f, 0.35f), new Vector3(3.0f, 0.85f, 2.5f), Vector3.zero, roof).name = "Roof";
            Part(root, Shape.Cube, new Vector3(0, 2.85f, 0.35f), new Vector3(1.2f, 0.4f, 1.0f), Vector3.zero, lacquer);
            Part(root, Shape.Gable, new Vector3(0, 3.0f, 0.35f), new Vector3(2.0f, 0.75f, 1.7f), Vector3.zero, roof);
            // đầu đao trang trí
            foreach (var x in new[] { -1.55f, 1.55f })
                Part(root, Shape.LowCone, new Vector3(x, 2.55f, 0.35f), new Vector3(0.18f, 0.5f, 0.18f), new Vector3(0, 0, x > 0 ? -35 : 35), Mats.Lit(Palette.Gold, 0.6f, 0.6f));
            Part(root, Shape.Sphere, new Vector3(0, 3.78f, 0.35f), Vector3.one * 0.22f, Vector3.zero, Mats.Emissive(Palette.Gold, 1.2f));
            // trống đồng trước cổng
            Part(root, Shape.LowCylinder, new Vector3(1.9f, 0.3f, -1.4f), new Vector3(0.7f, 0.45f, 0.7f), Vector3.zero, Mats.Lit(Palette.Bronze, 0.5f, 0.6f));
            Part(root, Shape.Disc, new Vector3(1.9f, 0.53f, -1.4f), new Vector3(0.3f, 1, 0.3f), Vector3.zero, Mats.Emissive(Palette.Gold, 0.6f));
            return root.gameObject;
        }

        /// <summary>Trại giặc ngoài thành: lều, lửa trại có khói, cờ hiệu, giá vũ khí, chiến luỹ cọc.</summary>
        public static GameObject EnemyCamp(Transform parent, Vector3 pos, float yaw = 0f)
        {
            var root = Node(parent, "EnemyCamp", pos);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            Tent(root, new Vector3(-2.4f, 0, 1.2f), 70, Palette.EnemyRed, 1.3f);
            Tent(root, new Vector3(2.5f, 0, 1.6f), -60, Palette.EnemyIron, 1.2f);
            Tent(root, new Vector3(0.2f, 0, 3.2f), 5, Palette.EnemyRed, 1.5f);
            Campfire(root, new Vector3(0.1f, 0, 0.9f), true);
            Banner(root, new Vector3(-1.4f, 0, -0.9f), Palette.EnemyRed, Palette.EnemyIron, 2.8f);
            Banner(root, new Vector3(1.6f, 0, -0.7f), Palette.EnemyIron, Palette.EnemyRed, 2.4f);
            // giá vũ khí
            Part(root, Shape.Cube, new Vector3(-3.6f, 0.7f, -0.3f), new Vector3(0.06f, 1.4f, 0.06f), Vector3.zero, L(Palette.Wood));
            Part(root, Shape.Cube, new Vector3(-3.6f, 1.2f, 0.4f), new Vector3(0.06f, 0.06f, 1.5f), Vector3.zero, L(Palette.Wood));
            for (int i = 0; i < 4; i++)
                Part(root, Shape.Cube, new Vector3(-3.6f + 0.05f, 0.75f, -0.2f + i * 0.35f), new Vector3(0.04f, 1.5f, 0.04f), new Vector3(8, 0, 0), L(Palette.Stone));
            // chiến luỹ cọc chéo
            for (int i = 0; i < 6; i++)
                Part(root, Shape.LowCylinder, new Vector3(-3f + i * 1.2f, 0.35f, -1.8f), new Vector3(0.12f, 1.1f, 0.12f), new Vector3(-50, 0, 0), L(Palette.Wood));
            return root.gameObject;
        }

        /// <summary>Cầu gỗ dài 'length' theo trục +Z cục bộ, rộng 'width'.</summary>
        public static Transform Bridge(Transform parent, Vector3 pos, float yaw, float length, float width)
        {
            var root = Node(parent, "Bridge", pos);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            var plank = L(Palette.WoodLight);
            var dark = L(Palette.Wood);
            int n = Mathf.CeilToInt(length / 0.32f);
            for (int i = 0; i < n; i++)
                Part(root, Shape.Cube, new Vector3(0, 0, i * 0.32f + 0.16f), new Vector3(width + (i % 3 == 0 ? 0.15f : 0), 0.1f, 0.28f), new Vector3(0, (i % 2 == 0 ? 1.5f : -1.5f), 0), i % 4 == 0 ? dark : plank);
            foreach (var x in new[] { -width / 2, width / 2 })
            {
                Part(root, Shape.Cube, new Vector3(x, 0.45f, length / 2), new Vector3(0.08f, 0.08f, length), Vector3.zero, dark);
                for (int i = 0; i <= 3; i++)
                    Part(root, Shape.LowCylinder, new Vector3(x, 0.05f, i * length / 3f), new Vector3(0.14f, 1.0f, 0.14f), Vector3.zero, dark);
            }
            return root;
        }
    }
}
