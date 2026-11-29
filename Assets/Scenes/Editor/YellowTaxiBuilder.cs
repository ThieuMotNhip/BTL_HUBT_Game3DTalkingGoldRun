using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// Menu: Tools > Build Yellow Taxi Obstacle
/// Dựng xe taxi hoạt hình low-poly: Rộng 2.0 (tính cả gương) x Cao 1.6 x Dài 4.2.
/// Pivot nằm ở mặt đất, giữa xe. Đầu xe hướng +Z.
/// </summary>
public static class YellowTaxiBuilder
{
    private const string MaterialFolder = "Assets/GoldRun/Materials/SampleObs";
    private const string PrefabFolder = "Assets/GoldRun/Prefabs/SampleObs";
    private const string PrefabPath = PrefabFolder + "/YellowTaxi.prefab";
    private const string MeshPath = PrefabFolder + "/YellowTaxi_Mesh.asset";
    private const string ShaderName = "Universal Render Pipeline/Lit";
    private const string ObstacleTag = "Obstacle";

    // Thứ tự enum = thứ tự submesh = thứ tự material trên MeshRenderer.
    private enum Mat { Yellow, Black, Glass, Headlight, Gray, DarkGray, LightGray, PlateGray }

    // Thân dưới
    private const float BodyHalfWidth = 0.88f;
    private const float BodyBottom = 0.30f;
    private const float BodyTop = 1.04f;

    // Bánh xe
    private const float WheelRadius = 0.36f;
    private const float WheelWidth = 0.32f;
    private const float WheelOuterX = 0.92f;
    private const float WheelZ = 1.30f;
    private const float ArchRadius = 0.41f;
    private const int ArchSegments = 8;

    // Cabin
    private const float CabinCorner = 0.08f;
    private const float CabinBaseY = 1.02f;
    private const float CabinShoulderY = 1.50f;
    private const float RoofY = 1.585f;
    private const float TotalHeight = 1.60f;

    [MenuItem("Tools/Build Yellow Taxi Obstacle")]
    public static void Build()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            EditorUtility.DisplayDialog("Yellow Taxi",
                "Không tìm thấy shader '" + ShaderName + "'.\nHãy kiểm tra project đã cài Universal Render Pipeline.", "OK");
            return;
        }

        EnsureFolder(MaterialFolder);
        EnsureFolder(PrefabFolder);
        EnsureTag(ObstacleTag);

        Material[] materials = CreateMaterials(shader);

        MeshBuilder builder = new MeshBuilder(materials.Length);
        BuildBody(builder);
        BuildCabin(builder);
        BuildCheckers(builder);
        BuildWindows(builder);
        BuildMirrors(builder);
        BuildFront(builder);
        BuildRear(builder);
        BuildWheels(builder);

        Mesh mesh = SaveMesh(builder);
        SavePrefab(mesh, materials);
    }

    // ───────────────────────── Các bộ phận ─────────────────────────

    private static void BuildBody(MeshBuilder b)
    {
        // Mặt cắt dọc thân xe: các mốc z, hai đầu thu nhỏ để tạo cảm giác bo tròn.
        List<float> zs = new List<float> { -2.00f, -1.88f, 0f, 1.62f, 1.88f, 1.96f };

        // Thêm mốc cho 4 hốc bánh (cắt vòm bán nguyệt vào đáy thân).
        foreach (float center in new[] { -WheelZ, WheelZ })
        {
            zs.Add(center - ArchRadius - 0.001f);
            zs.Add(center + ArchRadius + 0.001f);
            for (int i = 0; i <= ArchSegments; i++)
                zs.Add(center - ArchRadius * Mathf.Cos(Mathf.PI * i / ArchSegments));
        }
        zs.Sort();

        List<Vector3[]> rings = new List<Vector3[]>();
        foreach (float z in zs)
        {
            float halfWidth = Profile(z, 0.80f, BodyHalfWidth, BodyHalfWidth, BodyHalfWidth, 0.80f);
            float top = Profile(z, 0.94f, BodyTop, BodyTop, 0.98f, 0.92f);
            float bottom = Profile(z, 0.36f, BodyBottom, BodyBottom, BodyBottom, 0.36f);

            float dz = Mathf.Abs(Mathf.Abs(z) - WheelZ);
            if (dz <= ArchRadius + 0.0001f)
                bottom = WheelRadius + Mathf.Sqrt(Mathf.Max(0f, ArchRadius * ArchRadius - dz * dz));

            Vector2[] section = RoundedRect(-halfWidth, halfWidth, bottom, top, 0.04f, 0.08f, 2);
            rings.Add(ToRing(section, z, Axis.Z));
        }
        b.Loft(Mat.Yellow, rings);

        // Gầm đen bên trong, che khoảng hở nhìn xuyên qua hốc bánh.
        float chassisHalf = WheelOuterX - WheelWidth - 0.02f;
        b.Box(Mat.Black, new Vector3(-chassisHalf, BodyBottom - 0.02f, -1.85f),
                         new Vector3(chassisHalf, 0.80f, 1.85f));
    }

    /// <summary>Nội suy tuyến tính theo z qua 5 mốc: đuôi, sau, trước, mũi trên, mũi.</summary>
    private static float Profile(float z, float tail, float rear, float front, float nose, float tip)
    {
        if (z <= -1.88f) return Mathf.Lerp(tail, rear, Mathf.InverseLerp(-2.00f, -1.88f, z));
        if (z <= 1.62f) return Mathf.Lerp(rear, front, Mathf.InverseLerp(-1.88f, 1.62f, z));
        if (z <= 1.88f) return Mathf.Lerp(front, nose, Mathf.InverseLerp(1.62f, 1.88f, z));
        return Mathf.Lerp(nose, tip, Mathf.InverseLerp(1.88f, 1.96f, z));
    }

    private static void BuildCabin(MeshBuilder b)
    {
        List<Vector3[]> rings = new List<Vector3[]>
        {
            CabinRing(CabinBaseY, 0.82f, -1.45f, 0.80f),
            CabinRing(CabinShoulderY, 0.72f, -1.18f, 0.40f),
            CabinRing(RoofY, 0.66f, -1.11f, 0.33f)
        };
        b.Loft(Mat.Yellow, rings);
    }

    private static Vector3[] CabinRing(float y, float halfWidth, float zMin, float zMax)
    {
        // Với trục Y: toạ độ 2D (u, v) tương ứng (z, x).
        Vector2[] section = RoundedRect(zMin, zMax, -halfWidth, halfWidth, CabinCorner, CabinCorner, 2);
        return ToRing(section, y, Axis.Y);
    }

    private static void BuildCheckers(MeshBuilder b)
    {
        // Nóc xe: 2 hàng chạy dọc chính giữa. Ô vàng chính là màu nền thân xe.
        const float roofTile = 0.17f;
        const int roofCount = 8;
        const float roofStartZ = -1.07f;
        for (int row = 0; row < 2; row++)
        {
            for (int i = 0; i < roofCount; i++)
            {
                if ((row + i) % 2 != 0) continue;
                float x = -roofTile + row * roofTile;
                float z = roofStartZ + i * roofTile;
                b.Box(Mat.Black, new Vector3(x, RoofY - 0.002f, z),
                                 new Vector3(x + roofTile, TotalHeight, z + roofTile));
            }
        }

        // Hai bên vòm bánh trước: 2 hàng ô nhỏ.
        const float sideTile = 0.07f;
        const int sideCount = 8;
        const float sideStartY = 0.815f;
        float sideStartZ = WheelZ - sideTile * sideCount * 0.5f;
        foreach (float side in new[] { -1f, 1f })
        {
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < sideCount; i++)
                {
                    if ((row + i) % 2 != 0) continue;
                    float y = sideStartY + row * sideTile;
                    float z = sideStartZ + i * sideTile;
                    float xA = side * (BodyHalfWidth - 0.004f);
                    float xB = side * (BodyHalfWidth + 0.008f);
                    b.Box(Mat.Black, new Vector3(Mathf.Min(xA, xB), y, z),
                                     new Vector3(Mathf.Max(xA, xB), y + sideTile, z + sideTile));
                }
            }
        }
    }

    private static void BuildWindows(MeshBuilder b)
    {
        const float y0 = 1.09f;
        const float y1 = 1.46f;

        // t = 0 ở chân cabin, 1 ở vai cabin (cùng công thức với CabinRing).
        float t0 = Mathf.InverseLerp(CabinBaseY, CabinShoulderY, y0);
        float t1 = Mathf.InverseLerp(CabinBaseY, CabinShoulderY, y1);
        float w0 = Mathf.Lerp(0.82f, 0.72f, t0), w1 = Mathf.Lerp(0.82f, 0.72f, t1);
        float front0 = Mathf.Lerp(0.80f, 0.40f, t0), front1 = Mathf.Lerp(0.80f, 0.40f, t1);
        float rear0 = Mathf.Lerp(-1.45f, -1.18f, t0), rear1 = Mathf.Lerp(-1.45f, -1.18f, t1);
        const float inset = CabinCorner + 0.01f;

        // Kính chắn gió
        b.Panel(Mat.Glass, Vector3.forward,
            new Vector3(-(w0 - inset), y0, front0), new Vector3(w0 - inset, y0, front0),
            new Vector3(w1 - inset, y1, front1), new Vector3(-(w1 - inset), y1, front1));

        // Kính hậu
        b.Panel(Mat.Glass, Vector3.back,
            new Vector3(-(w0 - inset), y0, rear0), new Vector3(w0 - inset, y0, rear0),
            new Vector3(w1 - inset, y1, rear1), new Vector3(-(w1 - inset), y1, rear1));

        // Kính cửa sổ hai bên (2 ô mỗi bên, chừa trụ giữa màu vàng)
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 outward = Vector3.right * side;

            b.Panel(Mat.Glass, outward,
                new Vector3(side * w0, y0, -0.31f), new Vector3(side * w0, y0, front0 - inset - 0.02f),
                new Vector3(side * w1, y1, front1 - inset - 0.02f), new Vector3(side * w1, y1, -0.31f));

            b.Panel(Mat.Glass, outward,
                new Vector3(side * w0, y0, rear0 + inset + 0.02f), new Vector3(side * w0, y0, -0.41f),
                new Vector3(side * w1, y1, -0.41f), new Vector3(side * w1, y1, rear1 + inset + 0.02f));
        }
    }

    private static void BuildMirrors(MeshBuilder b)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            // Cần gương
            b.RoundedSlab(Mat.Gray, new Vector3(side * 0.825f, 1.11f, 0.60f),
                          new Vector3(0.13f, 0.04f, 0.06f), 0.01f);
            // Mặt gương (mép ngoài ở x = ±1.0 => tổng bề rộng 2.0m)
            b.RoundedSlab(Mat.Gray, new Vector3(side * 0.935f, 1.155f, 0.60f),
                          new Vector3(0.13f, 0.15f, 0.10f), 0.04f);
        }
    }

    private static void BuildFront(MeshBuilder b)
    {
        // Đèn pha: viền đen + mặt kính xanh nhạt
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 p = new Vector3(side * 0.56f, 0.66f, 0f);
            b.Cylinder(Mat.Black, new Vector3(p.x, p.y, 1.975f), 0.185f, 0.06f, Axis.Z);
            b.Cylinder(Mat.Headlight, new Vector3(p.x, p.y, 2.015f), 0.13f, 0.04f, Axis.Z);
        }

        // Lưới tản nhiệt: viền xám nhạt + lõi xám đậm
        b.RoundedSlab(Mat.LightGray, new Vector3(0f, 0.60f, 1.970f), new Vector3(0.64f, 0.26f, 0.04f), 0.07f);
        b.RoundedSlab(Mat.DarkGray, new Vector3(0f, 0.60f, 1.985f), new Vector3(0.56f, 0.18f, 0.04f), 0.045f);

        // Logo bầu dục
        Vector2[] oval = Ellipse(0.09f, 0.042f, 16, 0f);
        b.Loft(Mat.Gray, new List<Vector3[]>
        {
            ToRing(oval, 1.950f, Axis.Z, new Vector3(0f, 0.812f, 0f)),
            ToRing(oval, 1.990f, Axis.Z, new Vector3(0f, 0.812f, 0f))
        });

        // Cản trước + biển số (mép biển số ở z = +2.1)
        b.RoundedSlab(Mat.Gray, new Vector3(0f, 0.365f, 2.000f), new Vector3(1.80f, 0.17f, 0.16f), 0.05f);
        b.RoundedSlab(Mat.PlateGray, new Vector3(0f, 0.365f, 2.0875f), new Vector3(0.48f, 0.13f, 0.025f), 0.02f);
    }

    private static void BuildRear(MeshBuilder b)
    {
        // Cản sau (mép ngoài ở z = -2.1 => tổng chiều dài 4.2m)
        b.RoundedSlab(Mat.Gray, new Vector3(0f, 0.365f, -2.020f), new Vector3(1.80f, 0.17f, 0.16f), 0.05f);
    }

    private static void BuildWheels(MeshBuilder b)
    {
        float x = WheelOuterX - WheelWidth * 0.5f;
        foreach (float sx in new[] { -1f, 1f })
        {
            foreach (float sz in new[] { -1f, 1f })
            {
                b.Cylinder(Mat.Black, new Vector3(sx * x, WheelRadius, sz * WheelZ),
                           WheelRadius, WheelWidth, Axis.X);
            }
        }
    }

    // ───────────────────────── Hình học ─────────────────────────

    private enum Axis { X, Y, Z }

    /// <summary>Hình chữ nhật bo góc trong mặt phẳng 2D, đi ngược chiều kim đồng hồ.</summary>
    private static Vector2[] RoundedRect(float uMin, float uMax, float vMin, float vMax,
                                         float bottomRadius, float topRadius, int segments)
    {
        Vector2[] centers =
        {
            new Vector2(uMin + bottomRadius, vMin + bottomRadius),
            new Vector2(uMax - bottomRadius, vMin + bottomRadius),
            new Vector2(uMax - topRadius, vMax - topRadius),
            new Vector2(uMin + topRadius, vMax - topRadius)
        };
        float[] radii = { bottomRadius, bottomRadius, topRadius, topRadius };
        float[] startAngles = { 180f, 270f, 0f, 90f };

        List<Vector2> points = new List<Vector2>();
        for (int c = 0; c < 4; c++)
        {
            for (int i = 0; i <= segments; i++)
            {
                float a = (startAngles[c] + 90f * i / segments) * Mathf.Deg2Rad;
                points.Add(centers[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radii[c]);
            }
        }
        return points.ToArray();
    }

    private static Vector2[] Ellipse(float radiusU, float radiusV, int sides, float startAngle)
    {
        Vector2[] points = new Vector2[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = startAngle + Mathf.PI * 2f * i / sides;
            points[i] = new Vector2(Mathf.Cos(a) * radiusU, Mathf.Sin(a) * radiusV);
        }
        return points;
    }

    /// <summary>
    /// Đưa tiết diện 2D vào không gian 3D, vuông góc với trục. Hoán vị vòng
    /// (X: u=y, v=z | Y: u=z, v=x | Z: u=x, v=y) để chiều mặt luôn hướng ra ngoài.
    /// </summary>
    private static Vector3[] ToRing(Vector2[] section, float along, Axis axis, Vector3 offset = default)
    {
        Vector3[] ring = new Vector3[section.Length];
        for (int i = 0; i < section.Length; i++)
        {
            float u = section[i].x, v = section[i].y;
            Vector3 p;
            if (axis == Axis.X) p = new Vector3(along, u, v);
            else if (axis == Axis.Y) p = new Vector3(v, along, u);
            else p = new Vector3(u, v, along);
            ring[i] = p + offset;
        }
        return ring;
    }

    /// <summary>Gom mọi khối vào một mesh, mỗi material một submesh, đổ bóng phẳng.</summary>
    private class MeshBuilder
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<int>[] Triangles;

        public MeshBuilder(int subMeshCount)
        {
            Triangles = new List<int>[subMeshCount];
            for (int i = 0; i < subMeshCount; i++) Triangles[i] = new List<int>();
        }

        private void Triangle(Mat mat, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 cross = Vector3.Cross(b - a, c - a);
            if (cross.sqrMagnitude < 1e-12f) return; // bỏ tam giác suy biến

            // Không dùng .normalized vì Unity trả về 0 với vector rất nhỏ.
            Vector3 normal = cross / cross.magnitude;
            int start = Vertices.Count;
            Vertices.Add(a); Vertices.Add(b); Vertices.Add(c);
            Normals.Add(normal); Normals.Add(normal); Normals.Add(normal);

            List<int> list = Triangles[(int)mat];
            list.Add(start); list.Add(start + 1); list.Add(start + 2);
        }

        /// <summary>Nối các vòng tiết diện (xếp theo chiều tăng của trục) và bịt hai đầu.</summary>
        public void Loft(Mat mat, List<Vector3[]> rings)
        {
            int n = rings[0].Length;
            for (int r = 0; r < rings.Count - 1; r++)
            {
                Vector3[] a = rings[r], b = rings[r + 1];
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Triangle(mat, a[i], a[j], b[j]);
                    Triangle(mat, a[i], b[j], b[i]);
                }
            }

            Vector3[] first = rings[0], last = rings[rings.Count - 1];
            for (int i = 1; i < n - 1; i++)
            {
                Triangle(mat, first[0], first[i + 1], first[i]);
                Triangle(mat, last[0], last[i], last[i + 1]);
            }
        }

        public void Cylinder(Mat mat, Vector3 center, float radius, float length, Axis axis)
        {
            // Với trục X, góc bắt đầu PI đặt một đỉnh đúng đáy bánh => bánh chạm đất.
            Vector2[] circle = Ellipse(radius, radius, 16, Mathf.PI);
            Vector3 dir = axis == Axis.X ? Vector3.right : axis == Axis.Y ? Vector3.up : Vector3.forward;
            Loft(mat, new List<Vector3[]>
            {
                ToRing(circle, -length * 0.5f, axis, center),
                ToRing(circle, length * 0.5f, axis, center)
            });
        }

        /// <summary>Tấm chữ nhật bo góc (nhìn từ trước), dày theo trục Z.</summary>
        public void RoundedSlab(Mat mat, Vector3 center, Vector3 size, float radius)
        {
            Vector2[] section = RoundedRect(-size.x * 0.5f, size.x * 0.5f, -size.y * 0.5f, size.y * 0.5f,
                                            radius, radius, 2);
            Loft(mat, new List<Vector3[]>
            {
                ToRing(section, -size.z * 0.5f, Axis.Z, center),
                ToRing(section, size.z * 0.5f, Axis.Z, center)
            });
        }

        public void Box(Mat mat, Vector3 min, Vector3 max)
        {
            Vector2[] section =
            {
                new Vector2(min.x, min.y), new Vector2(max.x, min.y),
                new Vector2(max.x, max.y), new Vector2(min.x, max.y)
            };
            Loft(mat, new List<Vector3[]>
            {
                ToRing(section, min.z, Axis.Z),
                ToRing(section, max.z, Axis.Z)
            });
        }

        /// <summary>Tấm mỏng 4 góc (dùng cho kính), nhô nhẹ khỏi bề mặt theo hướng outward.</summary>
        public void Panel(Mat mat, Vector3 outward, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p3 - p0).normalized;
            if (Vector3.Dot(n, outward) < 0f)
            {
                // Đảo thứ tự đỉnh để pháp tuyến hướng ra ngoài.
                n = -n;
                Vector3 tmp = p1; p1 = p3; p3 = tmp;
            }

            Vector3[] inner = { p0 - n * 0.004f, p1 - n * 0.004f, p2 - n * 0.004f, p3 - n * 0.004f };
            Vector3[] outer = { p0 + n * 0.010f, p1 + n * 0.010f, p2 + n * 0.010f, p3 + n * 0.010f };
            Loft(mat, new List<Vector3[]> { inner, outer });
        }
    }

    // ───────────────────────── Asset ─────────────────────────

    private static Material[] CreateMaterials(Shader shader)
    {
        Material[] result = new Material[System.Enum.GetValues(typeof(Mat)).Length];
        result[(int)Mat.Yellow] = CreateMaterial(shader, Mat.Yellow, "#FFC414", 0.45f);
        result[(int)Mat.Black] = CreateMaterial(shader, Mat.Black, "#1C1C20", 0.20f);
        result[(int)Mat.Glass] = CreateMaterial(shader, Mat.Glass, "#6FC3E8", 0.85f);
        result[(int)Mat.Headlight] = CreateMaterial(shader, Mat.Headlight, "#B5EBFF", 0.80f);
        result[(int)Mat.Gray] = CreateMaterial(shader, Mat.Gray, "#8C8F99", 0.40f);
        result[(int)Mat.DarkGray] = CreateMaterial(shader, Mat.DarkGray, "#42444C", 0.30f);
        result[(int)Mat.LightGray] = CreateMaterial(shader, Mat.LightGray, "#B9BCC5", 0.40f);
        result[(int)Mat.PlateGray] = CreateMaterial(shader, Mat.PlateGray, "#DADDE3", 0.30f);
        AssetDatabase.SaveAssets();
        return result;
    }

    private static Material CreateMaterial(Shader shader, Mat id, string hex, float smoothness)
    {
        string name = "Taxi_" + id;
        string path = MaterialFolder + "/" + name + ".mat";

        // Chạy lại script sẽ cập nhật material cũ, giữ nguyên GUID.
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = shader;
        }

        ColorUtility.TryParseHtmlString(hex, out Color color);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh SaveMesh(MeshBuilder builder)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        else mesh.Clear();

        mesh.name = Path.GetFileNameWithoutExtension(MeshPath);
        mesh.SetVertices(builder.Vertices);
        mesh.SetNormals(builder.Normals);
        mesh.subMeshCount = builder.Triangles.Length;
        for (int i = 0; i < builder.Triangles.Length; i++)
            mesh.SetTriangles(builder.Triangles[i], i);
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, MeshPath);
        else EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        return mesh;
    }

    private static void SavePrefab(Mesh mesh, Material[] materials)
    {
        GameObject root = new GameObject("YellowTaxi");
        try
        {
            root.tag = ObstacleTag;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = materials;

            // Ôm thân xe và bánh xe; không tính 2 gương để va chạm công bằng hơn.
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, TotalHeight * 0.5f, 0f);
            box.size = new Vector3(WheelOuterX * 2f, TotalHeight, 4.2f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
            if (!success)
            {
                Debug.LogError("[YellowTaxi] Lưu prefab thất bại: " + PrefabPath);
                return;
            }

            AssetDatabase.Refresh();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log("[YellowTaxi] Đã tạo prefab: " + PrefabPath, prefab);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static void EnsureTag(string tag)
    {
        if (System.Array.IndexOf(InternalEditorUtility.tags, tag) < 0)
            InternalEditorUtility.AddTag(tag);
    }
}