// Đặt file tại: Assets/Editor/TalkingTomObstaclesBuilder.cs
// Menu: Tools > Build GoldRun Sample Obstacles
// Quy ước: pivot ở giữa đáy (y = 0), chiều rộng theo trục X, nhân vật chạy theo +Z.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

public static class TalkingTomObstaclesBuilder
{
    private const string MaterialDir = "Assets/GoldRun/Materials/SampleObs";
    private const string PrefabDir = "Assets/GoldRun/Prefabs/SampleObs";
    private const string MeshDir = "Assets/GoldRun/Meshes/SampleObs";
    private const string ObstacleTag = "Obstacle";
    private const string ShaderName = "Universal Render Pipeline/Lit";

    // Đổi thành true nếu game của bạn xử lý va chạm bằng OnTriggerEnter.
    private const bool ColliderIsTrigger = false;

    // Mesh dùng chung (kích thước 1x1x1, chỉnh bằng localScale)
    private static Mesh unitBox;
    private static Mesh unitCylinder;
    private static Mesh unitSphere;

    // Material
    private static Material red, white;
    private static Material legWood, darkWood, planterWood;
    private static Material cratePanel, crateFrame, crateZ;
    private static Material concrete, concreteDark, metal;
    private static Material yellow, black, blue;
    private static Material leaf, leafLight, soil, flowerCenter;
    private static Material lampOrange, lampBase;

    [MenuItem("Tools/Build GoldRun Sample Obstacles")]
    public static void Build()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            EditorUtility.DisplayDialog("Thiếu URP",
                "Không tìm thấy shader '" + ShaderName + "'.\nHãy cài và cấu hình Universal Render Pipeline trước.", "OK");
            return;
        }

        EnsureTag(ObstacleTag);
        EnsureFolder(MaterialDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(MeshDir);

        CreateMaterials(shader);
        CreateSharedMeshes();

        BuildPrefab("DoubleRedBarrier", BuildDoubleRedBarrier);
        BuildPrefab("ConcreteRedBarrier", BuildConcreteRedBarrier);
        BuildPrefab("WoodenCrate", BuildWoodenCrate);
        BuildPrefab("FlowerPlanter", BuildFlowerPlanter);
        BuildPrefab("YellowOverheadBar", BuildYellowOverheadBar);
        BuildPrefab("BlueArrowSlideGate", BuildBlueArrowSlideGate);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(PrefabDir));
        Debug.Log("[GoldRun] Đã tạo 6 prefab vật cản tại " + PrefabDir);
    }

    // =====================================================================
    // 1. Rào chắn kép đỏ - trắng (nhảy qua): cao 0.95m, rộng 2.0m
    // =====================================================================
    private static void BuildDoubleRedBarrier(Transform root)
    {
        const float halfSpacing = 0.45f; // khoảng cách 2 rào theo trục Z = 0.9m

        Vector2[] outline = Rect2D(-1.0f, 1.0f, 0.30f, 0.95f);
        Mesh redMesh, whiteMesh;
        CreateStripedMeshes("DoubleRed_Board", outline, 0.14f, 0.30f, 0.75f, out redMesh, out whiteMesh);

        for (int i = 0; i < 2; i++)
        {
            float z = i == 0 ? -halfSpacing : halfSpacing;
            Transform barrier = Group(root, i == 0 ? "Barrier_Front" : "Barrier_Back", new Vector3(0f, 0f, z));

            Part(barrier, "Stripes_Red", redMesh, red, Vector3.zero);
            Part(barrier, "Stripes_White", whiteMesh, white, Vector3.zero);

            foreach (float x in new[] { -0.72f, 0.72f })
            {
                Box(barrier, "Leg", legWood, new Vector3(x, 0.24f, 0f), new Vector3(0.18f, 0.36f, 0.10f));
                Box(barrier, "Foot", legWood, new Vector3(x, 0.04f, 0f), new Vector3(0.28f, 0.08f, 0.34f));
            }

            AddChildCollider(root, "Collider_" + barrier.name,
                new Vector3(0f, 0.475f, z), new Vector3(2.0f, 0.95f, 0.20f));
        }
    }

    // =====================================================================
    // 2. Rào chắn bệ bê tông (nhảy qua): đế 0.55m + thanh sọc 0.45m
    // =====================================================================
    private static void BuildConcreteRedBarrier(Transform root)
    {
        // Gờ chân đế
        Box(root, "Base_Foot", concreteDark, new Vector3(0f, 0.08f, 0f), new Vector3(2.0f, 0.16f, 0.60f));

        // Thân bê tông vát (0.16 -> 0.55)
        MeshData body = new MeshData();
        body.AddLoft(RectRing(1.86f, 0.48f, 0.16f), RectRing(1.74f, 0.32f, 0.55f));
        Part(root, "Base_Body", SaveMesh("Concrete_Body", body), concrete, Vector3.zero);

        // Thanh chắn sọc phía trên (0.55 -> 1.0), hơi thu hẹp ở đỉnh
        Vector2[] outline =
        {
            new Vector2(-0.86f, 0.55f), new Vector2(0.86f, 0.55f),
            new Vector2(0.74f, 1.00f), new Vector2(-0.74f, 1.00f)
        };
        Mesh redMesh, whiteMesh;
        CreateStripedMeshes("Concrete_Board", outline, 0.22f, 0.28f, 0.80f, out redMesh, out whiteMesh);
        Part(root, "Stripes_Red", redMesh, red, Vector3.zero);
        Part(root, "Stripes_White", whiteMesh, white, Vector3.zero);

        AddCollider(root.gameObject, new Vector3(0f, 0.5f, 0f), new Vector3(2.0f, 1.0f, 0.60f));
    }

    // =====================================================================
    // 3. Thùng gỗ chữ Z (nhảy qua): 1.1 x 1.1 x 1.1
    // =====================================================================
    private static void BuildWoodenCrate(Transform root)
    {
        const float size = 1.1f;
        const float beam = 0.12f;
        const float core = 1.0f;
        float half = size * 0.5f;
        float edge = half - beam * 0.5f;
        float inner = size - beam * 2f;

        Box(root, "Core", cratePanel, new Vector3(0f, half, 0f), Vector3.one * core);

        // 4 trụ đứng
        foreach (float x in new[] { -edge, edge })
            foreach (float z in new[] { -edge, edge })
                Box(root, "Frame_Vertical", crateFrame, new Vector3(x, half, z), new Vector3(beam, size, beam));

        // 8 thanh ngang (trên và dưới)
        foreach (float y in new[] { beam * 0.5f, size - beam * 0.5f })
        {
            foreach (float z in new[] { -edge, edge })
                Box(root, "Frame_X", crateFrame, new Vector3(0f, y, z), new Vector3(inner, beam, beam));
            foreach (float x in new[] { -edge, edge })
                Box(root, "Frame_Z", crateFrame, new Vector3(x, y, 0f), new Vector3(beam, beam, inner));
        }

        // Thanh chéo của chữ Z (dựng ở mặt -Z, sau đó xoay cho 4 mặt)
        MeshData diagonal = new MeshData();
        diagonal.AddPrism(new[]
        {
            new Vector2(-0.37f, -0.27f), new Vector2(-0.20f, -0.27f),
            new Vector2(0.37f, 0.27f), new Vector2(0.20f, 0.27f)
        }, -0.53f, -0.50f);
        Mesh diagonalMesh = SaveMesh("Crate_Diagonal", diagonal);

        for (int i = 0; i < 4; i++)
        {
            Transform side = Group(root, "Side_Z_" + i, new Vector3(0f, half, 0f));
            side.localRotation = Quaternion.Euler(0f, 90f * i, 0f);

            Box(side, "Z_Top", crateZ, new Vector3(0f, 0.32f, -0.515f), new Vector3(0.74f, 0.10f, 0.03f));
            Box(side, "Z_Bottom", crateZ, new Vector3(0f, -0.32f, -0.515f), new Vector3(0.74f, 0.10f, 0.03f));
            Part(side, "Z_Diagonal", diagonalMesh, crateZ, Vector3.zero);
        }

        AddCollider(root.gameObject, new Vector3(0f, half, 0f), Vector3.one * size);
    }

    // =====================================================================
    // 4. Chậu cây hoa trắng (nhảy qua): chậu cao 0.65m
    // =====================================================================
    private static void BuildFlowerPlanter(Transform root)
    {
        // Đế chậu
        Box(root, "Pot_Bottom", darkWood, new Vector3(0f, 0.05f, 0f), new Vector3(1.0f, 0.10f, 1.0f));

        // Thân chậu hơi loe lên trên
        MeshData body = new MeshData();
        body.AddLoft(RectRing(0.90f, 0.90f, 0.10f), RectRing(1.00f, 1.00f, 0.55f));
        Part(root, "Pot_Body", SaveMesh("Planter_Body", body), planterWood, Vector3.zero);

        // Nẹp 4 góc ôm theo độ loe
        int corner = 0;
        foreach (float sx in new[] { -1f, 1f })
        {
            foreach (float sz in new[] { -1f, 1f })
            {
                MeshData post = new MeshData();
                post.AddLoft(
                    RectRing(0.10f, 0.10f, 0.10f, sx * 0.42f, sz * 0.42f),
                    RectRing(0.10f, 0.10f, 0.54f, sx * 0.47f, sz * 0.47f));
                Part(root, "Pot_Corner", SaveMesh("Planter_Corner_" + corner++, post), darkWood, Vector3.zero);
            }
        }

        // Viền miệng chậu (0.53 -> 0.65) và đất
        foreach (float s in new[] { -0.49f, 0.49f })
        {
            Box(root, "Rim_X", darkWood, new Vector3(0f, 0.59f, s), new Vector3(1.10f, 0.12f, 0.12f));
            Box(root, "Rim_Z", darkWood, new Vector3(s, 0.59f, 0f), new Vector3(0.12f, 0.12f, 0.86f));
        }
        Box(root, "Soil", soil, new Vector3(0f, 0.575f, 0f), new Vector3(0.86f, 0.05f, 0.86f));

        // 5 khối cầu tán lá
        Vector3[] centers =
        {
            new Vector3(0f, 0.80f, 0.02f),
            new Vector3(-0.25f, 0.72f, -0.18f),
            new Vector3(0.26f, 0.71f, -0.17f),
            new Vector3(-0.22f, 0.71f, 0.23f),
            new Vector3(0.23f, 0.73f, 0.22f)
        };
        float[] radii = { 0.30f, 0.23f, 0.22f, 0.22f, 0.23f };

        for (int i = 0; i < centers.Length; i++)
            Sphere(root, "Bush_" + i, i % 2 == 0 ? leaf : leafLight, centers[i], Vector3.one * (radii[i] * 2f));

        // Hoa trắng: (chỉ số khối cầu, hướng đặt hoa)
        AddFlower(root, centers[0], radii[0], new Vector3(0.0f, 0.75f, -0.65f));
        AddFlower(root, centers[0], radii[0], new Vector3(0.15f, 1.0f, 0.1f));
        AddFlower(root, centers[1], radii[1], new Vector3(-0.45f, 0.45f, -0.75f));
        AddFlower(root, centers[2], radii[2], new Vector3(0.35f, 0.35f, -0.85f));
        AddFlower(root, centers[2], radii[2], new Vector3(0.75f, 0.65f, -0.1f));
        AddFlower(root, centers[3], radii[3], new Vector3(-0.7f, 0.65f, 0.3f));
        AddFlower(root, centers[4], radii[4], new Vector3(0.4f, 0.7f, 0.6f));

        // Collider thấp hơn đỉnh tán lá một chút để cú nhảy "dễ chịu" hơn
        AddCollider(root.gameObject, new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.90f, 1.1f));
    }

    private static void AddFlower(Transform root, Vector3 sphereCenter, float radius, Vector3 direction)
    {
        Vector3 dir = direction.normalized;
        Transform flower = Group(root, "Flower", sphereCenter + dir * radius);
        flower.localRotation = Quaternion.FromToRotation(Vector3.up, dir);

        for (int i = 0; i < 5; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, 72f * i, 0f);
            Transform petal = Sphere(flower, "Petal", white,
                turn * new Vector3(0f, 0.005f, 0.045f), new Vector3(0.055f, 0.025f, 0.075f));
            petal.localRotation = turn;
        }
        Sphere(flower, "Center", flowerCenter, new Vector3(0f, 0.018f, 0f), new Vector3(0.045f, 0.035f, 0.045f));
    }

    // =====================================================================
    // 5. Thanh chắn trượt vàng - đen: gầm 1.35m, đỉnh 1.85m
    // =====================================================================
    private static void BuildYellowOverheadBar(Transform root)
    {
        AddPosts(root, 0.90f, 1.60f);

        Vector2[] outline = Rect2D(-1.0f, 1.0f, 1.35f, 1.85f);
        Mesh yellowMesh, blackMesh;
        CreateStripedMeshes("Yellow_Bar", outline, 0.20f, 0.30f, 0.75f, out yellowMesh, out blackMesh);
        Part(root, "Stripes_Yellow", yellowMesh, yellow, Vector3.zero);
        Part(root, "Stripes_Black", blackMesh, black, Vector3.zero);

        AddPostColliders(root, 0.90f);
        AddChildCollider(root, "Collider_TopBar", new Vector3(0f, 1.60f, 0f), new Vector3(2.0f, 0.50f, 0.20f));
    }

    // =====================================================================
    // 6. Cổng trượt bảng xanh mũi tên trắng: bảng từ 1.35m đến 2.6m
    // =====================================================================
    private static void BuildBlueArrowSlideGate(Transform root)
    {
        AddPosts(root, 0.85f, 1.60f);

        // Bảng xanh 1.35 -> 2.38
        Box(root, "Board_Blue", blue, new Vector3(0f, 1.865f, 0f), new Vector3(2.0f, 1.03f, 0.16f));

        // Viền sọc vàng - đen 2.38 -> 2.60
        Vector2[] trim = Rect2D(-1.0f, 1.0f, 2.38f, 2.60f);
        Mesh yellowMesh, blackMesh;
        CreateStripedMeshes("Gate_Trim", trim, 0.20f, 0.22f, 0.60f, out yellowMesh, out blackMesh);
        Part(root, "Trim_Yellow", yellowMesh, yellow, Vector3.zero);
        Part(root, "Trim_Black", blackMesh, black, Vector3.zero);

        // Mũi tên chỉ xuống, nổi trên cả 2 mặt bảng
        CreateArrow(root, "Arrow_Front", -0.125f, -0.08f);
        CreateArrow(root, "Arrow_Back", 0.08f, 0.125f);

        // 3 đèn cảnh báo
        foreach (float x in new[] { -0.70f, 0f, 0.70f })
        {
            Cylinder(root, "Lamp_Base", lampBase, new Vector3(x, 2.625f, 0f), new Vector3(0.20f, 0.05f, 0.20f));
            Sphere(root, "Lamp_Light", lampOrange, new Vector3(x, 2.72f, 0f), new Vector3(0.17f, 0.19f, 0.17f));
        }

        AddPostColliders(root, 0.85f);
        AddChildCollider(root, "Collider_Board", new Vector3(0f, 1.975f, 0f), new Vector3(2.0f, 1.25f, 0.25f));
    }

    private static void CreateArrow(Transform root, string name, float zMin, float zMax)
    {
        // Ghép 2 khối lồi: thân (chữ nhật) + đầu (tam giác)
        MeshData data = new MeshData();
        data.AddPrism(Rect2D(-0.18f, 0.18f, 1.88f, 2.28f), zMin, zMax);
        data.AddPrism(new[]
        {
            new Vector2(0f, 1.45f), new Vector2(0.45f, 1.88f), new Vector2(-0.45f, 1.88f)
        }, zMin, zMax);
        Part(root, name, SaveMesh("Gate_" + name, data), white, Vector3.zero);
    }

    // Hai cột trụ xám có đế
    private static void AddPosts(Transform root, float offsetX, float height)
    {
        foreach (float x in new[] { -offsetX, offsetX })
        {
            Cylinder(root, "Post", metal, new Vector3(x, height * 0.5f, 0f), new Vector3(0.12f, height, 0.12f));
            Cylinder(root, "Post_Foot", metal, new Vector3(x, 0.04f, 0f), new Vector3(0.26f, 0.08f, 0.26f));
        }
    }

    // Collider cột chỉ cao tới gầm (1.35m) để không chồng lên collider phía trên
    private static void AddPostColliders(Transform root, float offsetX)
    {
        AddChildCollider(root, "Collider_PostLeft", new Vector3(-offsetX, 0.675f, 0f), new Vector3(0.16f, 1.35f, 0.16f));
        AddChildCollider(root, "Collider_PostRight", new Vector3(offsetX, 0.675f, 0f), new Vector3(0.16f, 1.35f, 0.16f));
    }

    // =====================================================================
    // Prefab, GameObject, Collider
    // =====================================================================
    private static void BuildPrefab(string name, Action<Transform> builder)
    {
        GameObject root = new GameObject(name);
        try
        {
            root.tag = ObstacleTag;
            builder(root.transform);

            bool success;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/" + name + ".prefab", out success);
            if (!success) Debug.LogError("[GoldRun] Không lưu được prefab: " + name);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static Transform Group(Transform parent, string name, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go.transform;
    }

    private static Transform Part(Transform parent, string name, Mesh mesh, Material material, Vector3 localPosition)
    {
        Transform t = Group(parent, name, localPosition);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        return t;
    }

    private static Transform Box(Transform parent, string name, Material mat, Vector3 position, Vector3 size)
    {
        Transform t = Part(parent, name, unitBox, mat, position);
        t.localScale = size;
        return t;
    }

    // size = (đường kính X, chiều cao, đường kính Z)
    private static Transform Cylinder(Transform parent, string name, Material mat, Vector3 position, Vector3 size)
    {
        Transform t = Part(parent, name, unitCylinder, mat, position);
        t.localScale = size;
        return t;
    }

    private static Transform Sphere(Transform parent, string name, Material mat, Vector3 position, Vector3 size)
    {
        Transform t = Part(parent, name, unitSphere, mat, position);
        t.localScale = size;
        return t;
    }

    private static void AddCollider(GameObject go, Vector3 center, Vector3 size)
    {
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;
        box.isTrigger = ColliderIsTrigger;
    }

    // Object con cũng gắn Tag để CompareTag trên collider bị chạm luôn đúng
    private static void AddChildCollider(Transform root, string name, Vector3 center, Vector3 size)
    {
        Transform child = Group(root, name, Vector3.zero);
        child.gameObject.tag = ObstacleTag;
        AddCollider(child.gameObject, center, size);
    }

    // =====================================================================
    // Mesh low-poly (flat shading)
    // =====================================================================
    private sealed class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<int> Triangles = new List<int>();

        // Thêm một mặt lồi phẳng; tự đảo thứ tự đỉnh để mặt luôn hướng ra ngoài
        public void AddFace(Vector3[] points, Vector3 solidCenter)
        {
            Vector3 area = Vector3.zero;
            Vector3 faceCenter = Vector3.zero;
            for (int i = 1; i < points.Length - 1; i++)
                area += Vector3.Cross(points[i] - points[0], points[i + 1] - points[0]);
            foreach (Vector3 p in points) faceCenter += p;
            faceCenter /= points.Length;

            if (area.magnitude < 0.00002f) return; // bỏ mặt suy biến

            bool flip = Vector3.Dot(area, faceCenter - solidCenter) < 0f;
            Vector3 normal = (flip ? -area : area).normalized;

            int start = Vertices.Count;
            foreach (Vector3 p in points)
            {
                Vertices.Add(p);
                Normals.Add(normal);
            }
            for (int i = 1; i < points.Length - 1; i++)
            {
                Triangles.Add(start);
                Triangles.Add(start + (flip ? i + 1 : i));
                Triangles.Add(start + (flip ? i : i + 1));
            }
        }

        // Khối lồi nối 2 vòng đỉnh có cùng số đỉnh
        public void AddLoft(Vector3[] a, Vector3[] b)
        {
            Vector3 center = Vector3.zero;
            for (int i = 0; i < a.Length; i++) center += a[i] + b[i];
            center /= a.Length * 2;

            AddFace(a, center);
            AddFace(b, center);
            for (int i = 0; i < a.Length; i++)
            {
                int j = (i + 1) % a.Length;
                AddFace(new[] { a[i], a[j], b[j], b[i] }, center);
            }
        }

        // Đùn một đa giác lồi (mặt phẳng XY) theo trục Z
        public void AddPrism(IList<Vector2> outline, float zMin, float zMax)
        {
            Vector3[] front = new Vector3[outline.Count];
            Vector3[] back = new Vector3[outline.Count];
            for (int i = 0; i < outline.Count; i++)
            {
                front[i] = new Vector3(outline[i].x, outline[i].y, zMin);
                back[i] = new Vector3(outline[i].x, outline[i].y, zMax);
            }
            AddLoft(front, back);
        }
    }

    private static Vector2[] Rect2D(float xMin, float xMax, float yMin, float yMax)
    {
        return new[]
        {
            new Vector2(xMin, yMin), new Vector2(xMax, yMin),
            new Vector2(xMax, yMax), new Vector2(xMin, yMax)
        };
    }

    private static Vector3[] RectRing(float width, float depth, float y, float cx = 0f, float cz = 0f)
    {
        float x = width * 0.5f;
        float z = depth * 0.5f;
        return new[]
        {
            new Vector3(cx - x, y, cz - z), new Vector3(cx + x, y, cz - z),
            new Vector3(cx + x, y, cz + z), new Vector3(cx - x, y, cz + z)
        };
    }

    // Chia tấm chắn thành các dải chéo xen kẽ 2 màu (hình học thật, không cần texture)
    private static void CreateStripedMeshes(string name, Vector2[] outline, float depth,
        float stripeWidth, float slant, out Mesh meshA, out Mesh meshB)
    {
        float min = float.MaxValue;
        float max = float.MinValue;
        foreach (Vector2 p in outline)
        {
            float u = p.x - slant * p.y;
            min = Mathf.Min(min, u);
            max = Mathf.Max(max, u);
        }

        MeshData a = new MeshData();
        MeshData b = new MeshData();
        int count = Mathf.CeilToInt((max - min) / stripeWidth);

        for (int i = 0; i < count; i++)
        {
            float from = min + i * stripeWidth;
            List<Vector2> polygon = Clip(new List<Vector2>(outline), slant, from, 1f);
            polygon = Clip(polygon, slant, from + stripeWidth, -1f);
            if (polygon.Count >= 3)
                (i % 2 == 0 ? a : b).AddPrism(polygon, -depth * 0.5f, depth * 0.5f);
        }

        meshA = SaveMesh(name + "_A", a);
        meshB = SaveMesh(name + "_B", b);
    }

    // Cắt đa giác, giữ phần thỏa sign * (x - slant * y - limit) >= 0
    private static List<Vector2> Clip(List<Vector2> polygon, float slant, float limit, float sign)
    {
        List<Vector2> result = new List<Vector2>();
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 p = polygon[i];
            Vector2 q = polygon[(i + 1) % polygon.Count];
            float dp = sign * (p.x - slant * p.y - limit);
            float dq = sign * (q.x - slant * q.y - limit);

            if (dp >= 0f) result.Add(p);
            if ((dp >= 0f) != (dq >= 0f)) result.Add(Vector2.Lerp(p, q, dp / (dp - dq)));
        }
        return result;
    }

    private static void CreateSharedMeshes()
    {
        // Hộp 1x1x1
        MeshData box = new MeshData();
        box.AddLoft(RectRing(1f, 1f, -0.5f), RectRing(1f, 1f, 0.5f));
        unitBox = SaveMesh("Shared_Box", box);

        // Trụ 10 cạnh, đường kính 1, cao 1
        const int sides = 10;
        Vector3[] bottom = new Vector3[sides];
        Vector3[] top = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            float x = Mathf.Cos(angle) * 0.5f;
            float z = Mathf.Sin(angle) * 0.5f;
            bottom[i] = new Vector3(x, -0.5f, z);
            top[i] = new Vector3(x, 0.5f, z);
        }
        MeshData cylinder = new MeshData();
        cylinder.AddLoft(bottom, top);
        unitCylinder = SaveMesh("Shared_Cylinder", cylinder);

        unitSphere = SaveMesh("Shared_IcoSphere", CreateIcoSphere());
    }

    // Icosphere 80 mặt, đường kính 1
    private static MeshData CreateIcoSphere()
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        Vector3[] v =
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        int[] f =
        {
            0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
            1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
            3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
            4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1
        };

        MeshData data = new MeshData();
        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = v[f[i]].normalized * 0.5f;
            Vector3 b = v[f[i + 1]].normalized * 0.5f;
            Vector3 c = v[f[i + 2]].normalized * 0.5f;
            Vector3 ab = (a + b).normalized * 0.5f;
            Vector3 bc = (b + c).normalized * 0.5f;
            Vector3 ca = (c + a).normalized * 0.5f;

            data.AddFace(new[] { a, ab, ca }, Vector3.zero);
            data.AddFace(new[] { b, bc, ab }, Vector3.zero);
            data.AddFace(new[] { c, ca, bc }, Vector3.zero);
            data.AddFace(new[] { ab, bc, ca }, Vector3.zero);
        }
        return data;
    }

    // =====================================================================
    // Asset: Mesh, Material, Folder, Tag
    // =====================================================================
    // Chạy lại script sẽ cập nhật asset cũ, giữ nguyên tham chiếu (GUID)
    private static Mesh SaveMesh(string name, MeshData data)
    {
        string path = MeshDir + "/" + name + ".asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;

        if (isNew) mesh = new Mesh();
        else mesh.Clear();

        mesh.name = name;
        mesh.SetVertices(data.Vertices);
        mesh.SetNormals(data.Normals);
        mesh.SetTriangles(data.Triangles, 0);
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void CreateMaterials(Shader shader)
    {
        red = Mat(shader, "Obs_Red", "#E8262C");
        white = Mat(shader, "Obs_White", "#F5F5F2");
        legWood = Mat(shader, "Obs_LegWood", "#8A5228");
        darkWood = Mat(shader, "Obs_DarkWood", "#4E2A16");
        planterWood = Mat(shader, "Obs_PlanterWood", "#96562C");
        cratePanel = Mat(shader, "Obs_CratePanel", "#A86A24");
        crateFrame = Mat(shader, "Obs_CrateFrame", "#7E4A18");
        crateZ = Mat(shader, "Obs_CrateZ", "#D09038");
        concrete = Mat(shader, "Obs_Concrete", "#A8AEBB");
        concreteDark = Mat(shader, "Obs_ConcreteDark", "#848A99");
        metal = Mat(shader, "Obs_Metal", "#B4BAC6", 0.45f);
        yellow = Mat(shader, "Obs_Yellow", "#FFBE14");
        black = Mat(shader, "Obs_Black", "#241C1A");
        blue = Mat(shader, "Obs_Blue", "#1450E0");
        leaf = Mat(shader, "Obs_Leaf", "#5DBB27");
        leafLight = Mat(shader, "Obs_LeafLight", "#86D931");
        soil = Mat(shader, "Obs_Soil", "#3F2814", 0.05f);
        flowerCenter = Mat(shader, "Obs_FlowerCenter", "#FFD630");
        lampBase = Mat(shader, "Obs_LampBase", "#3B3B44");
        lampOrange = Mat(shader, "Obs_LampOrange", "#FF8A10", 0.6f);

        // Phát sáng nhẹ (bật Bloom trong Post Processing để có quầng sáng)
        Color glow;
        ColorUtility.TryParseHtmlString("#FF7A00", out glow);
        lampOrange.EnableKeyword("_EMISSION");
        lampOrange.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        lampOrange.SetColor("_EmissionColor", glow * 1.5f);
        EditorUtility.SetDirty(lampOrange);
    }

    private static Material Mat(Shader shader, string name, string hex, float smoothness = 0.25f)
    {
        string path = MaterialDir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        Color color;
        ColorUtility.TryParseHtmlString(hex, out color);
        mat.shader = shader;
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", smoothness);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0]; // "Assets"
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static void EnsureTag(string tag)
    {
        if (Array.IndexOf(InternalEditorUtility.tags, tag) < 0)
            InternalEditorUtility.AddTag(tag);
    }
}