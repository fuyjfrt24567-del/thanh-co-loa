using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Dựng mô hình 3D low-poly từ các khối cơ bản (không cần file model ngoài).
    /// Quy tắc: bóng dáng rõ ràng, phối 2 tông màu, các khối hơi nghiêng để trông tự nhiên.
    /// </summary>
    public static partial class ModelFactory
    {
        static readonly Color Straw = new(0.85f, 0.72f, 0.45f);

        public static GameObject Part(Transform parent, Shape shape, Vector3 pos, Vector3 scale, Vector3 euler, Material mat, string name = null)
        {
            var go = new GameObject(name ?? shape.ToString());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Get(shape);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        static GameObject Part(Transform p, Shape s, Vector3 pos, Vector3 scale, Material m, string name = null) => Part(p, s, pos, scale, Vector3.zero, m, name);

        /// <summary>Khối có biến thể (Blob/Rock méo ngẫu nhiên).</summary>
        public static GameObject PartV(Transform parent, Shape shape, int variant, Vector3 pos, Vector3 scale, Vector3 euler, Material mat, string name = null)
        {
            var go = Part(parent, shape, pos, scale, euler, mat, name);
            go.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Get(shape, variant);
            return go;
        }

        static Transform Node(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        // =============================================================== Trụ phòng thủ
        /// <summary>Dựng mô hình trụ. Trả về root; "Head" là phần xoay ngắm, "Muzzle" là điểm bắn.</summary>
        public static GameObject Tower(TowerKind kind, int level, Transform parent)
        {
            var root = new GameObject("Tower_" + kind).transform;
            root.SetParent(parent, false);
            var stone = Mats.Lit(Palette.Stone);
            var wood = Mats.Lit(Palette.Wood);
            var jade = Mats.Lit(Palette.Jade);
            var bronze = Mats.Lit(Palette.Bronze, 0.55f, 0.6f);

            // Bệ đá
            Part(root, Shape.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(1.6f, 0.12f, 1.6f), stone);
            if (level >= 2) Part(root, Shape.Cylinder, new Vector3(0, 0.26f, 0), new Vector3(1.66f, 0.03f, 1.66f), bronze, "Band");
            Transform head;
            switch (kind)
            {
                case TowerKind.Archer:
                {
                    float h = 1.3f + level * 0.15f;
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i % 2 == 0 ? -0.45f : 0.45f), z = (i < 2 ? -0.45f : 0.45f);
                        Part(root, Shape.Cube, new Vector3(x, 0.2f + h / 2, z), new Vector3(0.12f, h, 0.12f), new Vector3(x * -6, 0, z * 6), wood);
                    }
                    Part(root, Shape.Cube, new Vector3(0, 0.25f + h, 0), new Vector3(1.25f, 0.12f, 1.25f), wood);
                    Part(root, Shape.Cube, new Vector3(0, 0.42f + h, 0.6f), new Vector3(1.25f, 0.25f, 0.05f), wood);
                    Part(root, Shape.Cube, new Vector3(0, 0.42f + h, -0.6f), new Vector3(1.25f, 0.25f, 0.05f), wood);
                    Part(root, Shape.Pyramid, new Vector3(0, 1.25f + h, 0), new Vector3(1.6f, 0.7f, 1.6f), Mats.Lit(level >= 3 ? Palette.Roof : Straw)).name = "Roof";
                    head = Node(root, "Head", new Vector3(0, 0.3f + h, 0));
                    Archer(head, jade);
                    break;
                }
                case TowerKind.Crossbow:
                {
                    Part(root, Shape.Cylinder, new Vector3(0, 0.55f, 0), new Vector3(1.0f, 0.3f, 1.0f), stone);
                    Part(root, Shape.Cylinder, new Vector3(0, 0.9f, 0), new Vector3(0.3f, 0.1f, 0.3f), bronze);
                    head = Node(root, "Head", new Vector3(0, 1.05f, 0));
                    float w = 1.1f + level * 0.15f;
                    Part(head, Shape.Cube, new Vector3(0, 0.1f, 0), new Vector3(0.22f, 0.18f, 1.5f), wood);           // báng nỏ
                    Part(head, Shape.Cube, new Vector3(-w / 2, 0.15f, 0.55f), new Vector3(w, 0.08f, 0.1f), new Vector3(0, -14, 0), bronze); // cánh cung
                    Part(head, Shape.Cube, new Vector3(w / 2, 0.15f, 0.55f), new Vector3(w, 0.08f, 0.1f), new Vector3(0, 14, 0), bronze);
                    Part(head, Shape.Cylinder, new Vector3(0, 0.24f, 0.25f), new Vector3(0.05f, 0.75f, 0.05f), new Vector3(90, 0, 0), Mats.Lit(Palette.Gold)); // mũi tên đồng
                    if (level >= 3) Part(head, Shape.Sphere, new Vector3(0, 0.1f, -0.8f), new Vector3(0.35f, 0.35f, 0.35f), Mats.Emissive(Palette.Gold, 1.6f), "Gem");
                    break;
                }
                case TowerKind.Catapult:
                {
                    head = Node(root, "Head", new Vector3(0, 0.3f, 0));
                    Part(head, Shape.Cube, new Vector3(0, 0.12f, 0), new Vector3(1.2f, 0.18f, 1.4f), wood);
                    Part(head, Shape.Cube, new Vector3(-0.45f, 0.65f, 0), new Vector3(0.15f, 0.9f, 0.3f), wood);
                    Part(head, Shape.Cube, new Vector3(0.45f, 0.65f, 0), new Vector3(0.15f, 0.9f, 0.3f), wood);
                    Part(head, Shape.Cylinder, new Vector3(0, 1.0f, 0), new Vector3(0.12f, 0.5f, 0.12f), new Vector3(0, 0, 90), bronze);
                    var arm = Node(head, "Arm", new Vector3(0, 1.0f, 0));
                    Part(arm, Shape.Cube, new Vector3(0, 0, -0.4f), new Vector3(0.12f, 0.12f, 1.5f), new Vector3(0, 0, 0), wood);
                    Part(arm, Shape.Sphere, new Vector3(0, 0.1f, -1.1f), new Vector3(0.35f, 0.25f, 0.35f), wood);
                    Part(arm, Shape.Sphere, new Vector3(0, 0.22f, -1.1f), new Vector3(0.26f, 0.26f, 0.26f), stone, "Stone");
                    arm.localRotation = Quaternion.Euler(-25, 0, 0);
                    if (level >= 2) Part(head, Shape.Cube, new Vector3(0, 0.35f, 0.55f), new Vector3(0.8f, 0.3f, 0.3f), stone);
                    if (level >= 3) Part(head, Shape.Cube, new Vector3(0, 1.5f, 0.3f), new Vector3(0.5f, 0.3f, 0.03f), Mats.Lit(Palette.Gold));
                    break;
                }
                default: // Drum
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI / 2 + Mathf.PI / 4;
                        Part(root, Shape.Cube, new Vector3(Mathf.Cos(a) * 0.45f, 0.45f, Mathf.Sin(a) * 0.45f), new Vector3(0.12f, 0.5f, 0.12f), wood);
                    }
                    head = Node(root, "Head", new Vector3(0, 0.75f, 0));
                    float r = 1.05f + level * 0.08f;
                    Part(head, Shape.Cylinder, new Vector3(0, 0.25f, 0), new Vector3(r, 0.25f, r), bronze, "Drum");
                    Part(head, Shape.Disc, new Vector3(0, 0.505f, 0), new Vector3(r * 0.5f, 1, r * 0.5f), Mats.Lit(Palette.Bronze * 1.1f, 0.5f, 0.6f));
                    Part(head, Shape.Ring, new Vector3(0, 0.51f, 0), new Vector3(r * 0.36f, 1, r * 0.36f), Mats.Lit(Palette.Shadow));
                    Part(head, Shape.Ring, new Vector3(0, 0.51f, 0), new Vector3(r * 0.22f, 1, r * 0.22f), Mats.Lit(Palette.Shadow));
                    // ngôi sao giữa mặt trống
                    for (int i = 0; i < 6; i++)
                        Part(head, Shape.Cube, new Vector3(0, 0.515f, 0), new Vector3(0.05f, 0.01f, r * 0.3f), new Vector3(0, i * 30, 0), Mats.Emissive(Palette.Gold, 1.2f));
                    // người đánh trống
                    var drummer = Node(root, "Drummer", new Vector3(0, 0.25f, -0.75f));
                    Archer(drummer, jade);
                    drummer.localScale = Vector3.one * 0.8f;
                    break;
                }
            }

            if (level >= 3)
            {
                var pole = Part(root, Shape.Cylinder, new Vector3(0.7f, 1.1f, 0.7f), new Vector3(0.04f, 0.9f, 0.04f), wood);
                pole.name = "Pole";
                Part(root, Shape.Cube, new Vector3(0.9f, 1.75f, 0.7f), new Vector3(0.4f, 0.26f, 0.02f), Mats.Lit(Palette.Gold), "Flag");
            }

            var muzzle = Node(head, "Muzzle", new Vector3(0, 0.35f, 0.6f));
            muzzle.SetAsLastSibling();
            return root.gameObject;
        }

        /// <summary>Người lính phe ta đội nón lá.</summary>
        static void Archer(Transform parent, Material body)
        {
            Part(parent, Shape.Capsule, new Vector3(0, 0.35f, 0), new Vector3(0.32f, 0.3f, 0.28f), body);
            Part(parent, Shape.Sphere, new Vector3(0, 0.75f, 0), new Vector3(0.24f, 0.24f, 0.24f), Mats.Lit(Palette.EnemySkin));
            Part(parent, Shape.Cone, new Vector3(0, 0.8f, 0), new Vector3(0.55f, 0.22f, 0.55f), Mats.Lit(Straw)); // nón lá
            Part(parent, Shape.Cube, new Vector3(0.18f, 0.45f, 0.18f), new Vector3(0.04f, 0.6f, 0.04f), new Vector3(20, 0, -10), Mats.Lit(Palette.Wood));
        }

        // =============================================================== Quân địch
        /// <summary>Dựng mô hình quân địch, hướng mặt theo trục +Z. "Body" là phần nhún nhảy khi đi.</summary>
        public static GameObject Enemy(EnemyKind kind, Transform parent)
        {
            var root = new GameObject("Enemy_" + kind).transform;
            root.SetParent(parent, false);
            var body = Node(root, "Body", Vector3.zero);
            var iron = Mats.Lit(Palette.EnemyIron);
            var red = Mats.Lit(Palette.EnemyRed);
            var skin = Mats.Lit(Palette.EnemySkin);
            var wood = Mats.Lit(Palette.Wood);
            switch (kind)
            {
                case EnemyKind.Footman:
                    Soldier(body, iron, red, skin, wood, 0f);
                    break;
                case EnemyKind.Shield:
                    Soldier(body, iron, red, skin, wood, 0f);
                    Part(body, Shape.Cube, new Vector3(0, 0.55f, 0.32f), new Vector3(0.75f, 0.85f, 0.08f), new Vector3(-4, 0, 0), red, "Shield");
                    Part(body, Shape.Sphere, new Vector3(0, 0.6f, 0.37f), new Vector3(0.2f, 0.2f, 0.08f), Mats.Lit(Palette.Bronze, 0.5f, 0.5f));
                    break;
                case EnemyKind.Cavalry:
                {
                    var horse = Mats.Lit(new Color(0.42f, 0.3f, 0.22f));
                    Part(body, Shape.Capsule, new Vector3(0, 0.75f, 0), new Vector3(0.5f, 0.6f, 0.5f), new Vector3(90, 0, 0), horse);
                    Part(body, Shape.Capsule, new Vector3(0, 1.1f, 0.55f), new Vector3(0.28f, 0.32f, 0.3f), new Vector3(35, 0, 0), horse);
                    Part(body, Shape.Cube, new Vector3(0, 1.3f, 0.72f), new Vector3(0.22f, 0.2f, 0.4f), new Vector3(20, 0, 0), horse);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i % 2 == 0 ? -0.17f : 0.17f), z = (i < 2 ? -0.4f : 0.4f);
                        Part(body, Shape.Cylinder, new Vector3(x, 0.3f, z), new Vector3(0.12f, 0.3f, 0.12f), horse, "Leg");
                    }
                    Part(body, Shape.Cube, new Vector3(0, 0.95f, -0.55f), new Vector3(0.08f, 0.45f, 0.08f), new Vector3(-30, 0, 0), Mats.Lit(Palette.Shadow));
                    var rider = Node(body, "Rider", new Vector3(0, 0.85f, -0.05f));
                    rider.localScale = Vector3.one * 0.85f;
                    Soldier(rider, iron, red, skin, wood, 0f);
                    break;
                }
                case EnemyKind.Elephant:
                {
                    var hide = Mats.Lit(Palette.Elephant);
                    Part(body, Shape.Sphere, new Vector3(0, 1.3f, 0), new Vector3(1.4f, 1.15f, 1.9f), hide);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i % 2 == 0 ? -0.42f : 0.42f), z = (i < 2 ? -0.55f : 0.55f);
                        Part(body, Shape.Cylinder, new Vector3(x, 0.45f, z), new Vector3(0.38f, 0.45f, 0.38f), hide, "Leg");
                    }
                    Part(body, Shape.Sphere, new Vector3(0, 1.55f, 1.05f), new Vector3(0.85f, 0.85f, 0.8f), hide);
                    Part(body, Shape.Sphere, new Vector3(-0.48f, 1.6f, 0.95f), new Vector3(0.12f, 0.75f, 0.6f), new Vector3(0, -20, 0), hide); // tai
                    Part(body, Shape.Sphere, new Vector3(0.48f, 1.6f, 0.95f), new Vector3(0.12f, 0.75f, 0.6f), new Vector3(0, 20, 0), hide);
                    Part(body, Shape.Capsule, new Vector3(0, 1.05f, 1.45f), new Vector3(0.18f, 0.4f, 0.18f), new Vector3(15, 0, 0), hide, "Trunk");
                    Part(body, Shape.Capsule, new Vector3(-0.2f, 1.2f, 1.45f), new Vector3(0.07f, 0.28f, 0.07f), new Vector3(70, 0, 0), Mats.Lit(Palette.Cream));
                    Part(body, Shape.Capsule, new Vector3(0.2f, 1.2f, 1.45f), new Vector3(0.07f, 0.28f, 0.07f), new Vector3(70, 0, 0), Mats.Lit(Palette.Cream));
                    // bành voi
                    Part(body, Shape.Cube, new Vector3(0, 2.0f, -0.1f), new Vector3(0.9f, 0.4f, 0.9f), red);
                    Part(body, Shape.Pyramid, new Vector3(0, 2.25f, -0.1f), new Vector3(1.1f, 0.45f, 1.1f), Mats.Lit(Palette.Gold));
                    break;
                }
                case EnemyKind.General:
                {
                    Soldier(body, Mats.Lit(Palette.Shadow), red, skin, wood, 0f);
                    Part(body, Shape.Cube, new Vector3(0, 0.55f, -0.22f), new Vector3(0.6f, 0.75f, 0.04f), new Vector3(10, 0, 0), red, "Cape");
                    Part(body, Shape.Cone, new Vector3(0, 1.12f, 0), new Vector3(0.42f, 0.4f, 0.42f), Mats.Emissive(Palette.Gold, 0.8f)); // mũ vàng
                    Part(body, Shape.Cylinder, new Vector3(-0.35f, 1.0f, -0.1f), new Vector3(0.04f, 0.9f, 0.04f), wood);
                    Part(body, Shape.Cube, new Vector3(-0.35f, 1.65f, -0.32f), new Vector3(0.03f, 0.38f, 0.42f), red, "Banner");
                    break;
                }
            }
            return root.gameObject;
        }

        static void Soldier(Transform p, Material armor, Material red, Material skin, Material wood, float yOff)
        {
            Part(p, Shape.Capsule, new Vector3(0, 0.5f + yOff, 0), new Vector3(0.42f, 0.42f, 0.36f), armor, "Torso");
            Part(p, Shape.Cube, new Vector3(0, 0.38f + yOff, 0), new Vector3(0.46f, 0.12f, 0.4f), red);
            Part(p, Shape.Sphere, new Vector3(0, 0.98f + yOff, 0.02f), new Vector3(0.28f, 0.28f, 0.28f), skin, "Head");
            Part(p, Shape.Cone, new Vector3(0, 1.04f + yOff, 0), new Vector3(0.34f, 0.32f, 0.34f), red, "Helmet");
            Part(p, Shape.Cube, new Vector3(0.26f, 0.7f + yOff, 0.12f), new Vector3(0.05f, 1.3f, 0.05f), new Vector3(8, 0, 0), wood, "Spear");
            Part(p, Shape.Pyramid, new Vector3(0.26f, 1.36f + yOff, 0.2f), new Vector3(0.1f, 0.2f, 0.1f), new Vector3(8, 0, 0), Mats.Lit(Palette.Stone, 0.5f, 0.5f));
        }

        // =============================================================== Tiện ích
        /// <summary>Thanh máu nổi trên đầu (luôn quay về phía camera).</summary>
        public static Transform HealthBar(Transform parent, float height, float width)
        {
            var root = Node(parent, "HPBar", new Vector3(0, height, 0));
            Part(root, Shape.Quad, Vector3.zero, new Vector3(width + 0.08f, 0.2f, 1), Mats.Unlit(Palette.Shadow), "Bg");
            var fillPivot = Node(root, "FillPivot", new Vector3(-width / 2, 0, -0.01f));
            Part(fillPivot, Shape.Quad, new Vector3(width / 2, 0, 0), new Vector3(width, 0.12f, 1), Mats.Unlit(Palette.Good), "Fill");
            return root;
        }

        /// <summary>Vòng hiển thị tầm bắn trên mặt đất.</summary>
        public static GameObject RangeRing(Transform parent, Color color)
        {
            var root = Node(parent, "RangeRing", new Vector3(0, 0.06f, 0));
            Part(root, Shape.Disc, Vector3.zero, Vector3.one, Mats.Unlit(Palette.WithAlpha(color, 0.12f)), "Fill");
            Part(root, Shape.ThinRing, new Vector3(0, 0.01f, 0), Vector3.one, Mats.Unlit(Palette.WithAlpha(color, 0.65f)), "Edge");
            return root.gameObject;
        }
    }
}
