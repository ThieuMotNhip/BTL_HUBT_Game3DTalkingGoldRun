using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu: Tools > Build PowerUp 3D Models
/// Tạo Material URP/Lit, Mesh low-poly và 3 Prefab vật phẩm.
/// Mặt trước của mọi model hướng về -Z (về phía camera nhìn theo +Z).
/// Chạy lại sẽ cập nhật asset cũ tại chỗ, giữ nguyên tham chiếu (GUID).
/// </summary>
public static class PowerUpModelBuilder
{
    private const string MaterialDir = "Assets/GoldRun/Materials/PowerUps";
    private const string PrefabDir = "Assets/GoldRun/Prefabs/PowerUps";
    private const string MeshDir = "Assets/GoldRun/Meshes/PowerUps";
    private const string ShaderName = "Universal Render Pipeline/Lit";

    private static Shader litShader;

    [MenuItem("Tools/Build PowerUp 3D Models")]
    public static void Build()
    {
        litShader = Shader.Find(ShaderName);
        if (litShader == null)
        {
            EditorUtility.DisplayDialog("PowerUp Builder",
                "Không tìm thấy shader '" + ShaderName + "'.\nHãy cài Universal Render Pipeline trước.", "OK");
            return;
        }

        EnsureFolder(MaterialDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(MeshDir);

        BuildMagnet();
        BuildDoubleGold();
        BuildHelmet();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Object folder = AssetDatabase.LoadAssetAtPath<Object>(PrefabDir);
        Selection.activeObject = folder;
        EditorGUIUtility.PingObject(folder);
        Debug.Log("[PowerUp Builder] Đã tạo 3 prefab tại " + PrefabDir);
    }

    // =====================================================================
    // 1. NAM CHÂM CHỮ U
    // =====================================================================
    private static void BuildMagnet()
    {
        Material red = GetMaterial("Magnet_Red", Hex("#F5232D"), 0.15f, 0.65f, 0.12f);
        Material silver = GetMaterial("Magnet_Silver", Hex("#EEF3F8"), 0.75f, 0.85f, 0.18f);

        const float bendRadius = 0.32f;  // bán kính đường cong chữ U
        const float tubeRadius = 0.17f;  // độ dày thân
        const float legTop = 0.26f;      // nơi thân đỏ kết thúc
        const float tipTop = 0.50f;      // đỉnh đầu cực

        // Thân đỏ: chân trái đi xuống -> nửa vòng tròn -> chân phải đi lên
        var path = new List<Vector2> { new Vector2(-bendRadius, legTop) };
        const int bendSegments = 10;
        for (int i = 0; i <= bendSegments; i++)
        {
            float a = Mathf.PI + Mathf.PI * i / bendSegments; // 180° -> 360°
            path.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * bendRadius);
        }
        path.Add(new Vector2(bendRadius, legTop));

        var body = new MeshBuilder();
        body.Tube(path, tubeRadius, 8);

        // Đầu cực bạc, to hơn thân một chút cho rõ khối
        var tip = new MeshBuilder();
        tip.Tube(new List<Vector2> { new Vector2(0f, legTop), new Vector2(0f, tipTop) }, tubeRadius * 1.08f, 8);

        GameObject root = CreateRoot("MagnetItem", out Transform model);
        model.localRotation = Quaternion.Euler(0f, 0f, -28f);

        CreatePart(model, "Body", SaveMesh("Magnet_Body", body), red, Vector3.zero, Quaternion.identity);
        Mesh tipMesh = SaveMesh("Magnet_Tip", tip);
        CreatePart(model, "Tip_Left", tipMesh, silver, new Vector3(-bendRadius, 0f, 0f), Quaternion.identity);
        CreatePart(model, "Tip_Right", tipMesh, silver, new Vector3(bendRadius, 0f, 0f), Quaternion.identity);

        SavePrefab(root);
    }

    // =====================================================================
    // 2. THỎI VÀNG x2
    // =====================================================================
    private static void BuildDoubleGold()
    {
        Material gold = GetMaterial("Gold_Bar", Hex("#FFB81C"), 0.65f, 0.72f, 0.18f);
        Material textYellow = GetMaterial("Gold_TextYellow", Hex("#FFF04A"), 0.05f, 0.6f, 0.35f);
        Material textOrange = GetMaterial("Gold_TextOrange", Hex("#F26A0F"), 0.05f, 0.5f, 0.15f);

        const float height = 0.52f;
        const float bevel = 0.05f;
        const float bottomW = 1.15f, bottomD = 0.62f;
        const float topW = 0.88f, topD = 0.40f;
        float h = height * 0.5f;

        // Hình thang vát cạnh: 4 vòng bát giác xếp chồng
        var bar = new MeshBuilder();
        bar.Loft(new[]
        {
            ChamferedRect(bottomW - bevel * 2f, bottomD - bevel * 2f, bevel, -h),
            ChamferedRect(bottomW, bottomD, bevel, -h + bevel),
            ChamferedRect(topW, topD, bevel, h - bevel),
            ChamferedRect(topW - bevel * 2f, topD - bevel * 2f, bevel, h),
        });

        GameObject root = CreateRoot("DoubleGoldItem", out Transform model);
        model.localRotation = Quaternion.Euler(-12f, 0f, 8f);

        CreatePart(model, "Ingot", SaveMesh("Gold_Ingot", bar), gold, Vector3.zero, Quaternion.identity);

        // Chữ "x2": toạ độ thiết kế rộng 1.38, cao 1.0, sau đó co về kích thước thật
        Vector2[] glyphX = Poly(
            0f, 0f, 0.22f, 0f, 0.31f, 0.17f, 0.40f, 0f, 0.62f, 0f, 0.43f, 0.34f,
            0.62f, 0.68f, 0.40f, 0.68f, 0.31f, 0.51f, 0.22f, 0.68f, 0f, 0.68f, 0.19f, 0.34f);
        Vector2[] glyph2 = Poly(
            0f, 0f, 0.66f, 0f, 0.66f, 0.22f, 0.34f, 0.22f, 0.57f, 0.44f, 0.66f, 0.60f,
            0.66f, 0.76f, 0.58f, 0.91f, 0.43f, 1f, 0.22f, 1f, 0.07f, 0.91f, 0f, 0.76f,
            0f, 0.68f, 0.23f, 0.68f, 0.26f, 0.76f, 0.33f, 0.79f, 0.40f, 0.76f, 0.43f, 0.69f,
            0.39f, 0.60f, 0f, 0.22f);

        const float textScale = 0.36f;
        const float outline = 0.032f;
        var face = new MeshBuilder();
        var border = new MeshBuilder();
        foreach (Vector2[] glyph in new[] { Place(glyphX, 0f, textScale), Place(glyph2, 0.74f, textScale) })
        {
            // Trục Z âm là phía trước
            face.Extrude(glyph, -0.090f, -0.030f);
            border.Extrude(glyph, -0.050f, 0.010f);
            for (int i = 0; i < glyph.Length; i++)
                border.Extrude(Capsule(glyph[i], glyph[(i + 1) % glyph.Length], outline), -0.050f, 0.010f);
        }

        // Đặt chữ áp lên mặt trước đang nghiêng của thỏi vàng
        float slope = Mathf.Atan2((bottomD - topD) * 0.5f, height - bevel * 2f);
        Quaternion tilt = Quaternion.Euler(slope * Mathf.Rad2Deg, 0f, 0f);
        var faceCenter = new Vector3(0f, 0f, -(bottomD + topD) * 0.25f);

        CreatePart(model, "Text_x2", SaveMesh("Gold_TextFace", face), textYellow, faceCenter, tilt);
        CreatePart(model, "Text_x2_Border", SaveMesh("Gold_TextBorder", border), textOrange, faceCenter, tilt);

        SavePrefab(root);
    }

    // =====================================================================
    // 3. MŨ BẢO HIỂM SIÊU ANH HÙNG
    // =====================================================================
    private static void BuildHelmet()
    {
        Material blue = GetMaterial("Helmet_Blue", Hex("#1648C8"), 0.25f, 0.75f, 0.12f);
        Material visorDark = GetMaterial("Helmet_Visor", Hex("#101A33"), 0.4f, 0.93f, 0f);
        Material yellow = GetMaterial("Helmet_Yellow", Hex("#FFD21F"), 0.3f, 0.7f, 0.28f);

        // Góc: azimuth 0° = chính diện, elevation 90° = đỉnh mũ
        var dome = new MeshBuilder();
        dome.Shell(0.93f, 1f, -180f, 180f, 16, 6,
            az => -34f + 6f * Mathf.Cos(az * Mathf.Deg2Rad), // trước cao, sau thấp
            az => 90f);

        var visor = new MeshBuilder();
        visor.Shell(1.03f, 1.075f, -68f, 68f, 8, 3,
            az => -22f + 8f * Sq(az / 68f),
            az => 15f - 6f * Sq(az / 68f));

        var vTrim = new MeshBuilder();
        vTrim.Shell(1.02f, 1.07f, -44f, 44f, 10, 1,
            az => 19f + 27f * Mathf.Abs(az) / 44f,
            az => 33f + 21f * Mathf.Abs(az) / 44f);

        // Cánh tia chớp (trục X của hình 2D = hướng ra sau mũ)
        var wing = new MeshBuilder();
        wing.Extrude(Poly(
            -0.08f, -0.08f, 0.14f, -0.06f, 0.10f, 0.02f, 0.30f, 0.07f, 0.24f, 0.14f,
            0.50f, 0.36f, 0.14f, 0.25f, 0.18f, 0.18f, -0.02f, 0.12f, -0.09f, 0.04f),
            -0.025f, 0.025f);

        var ear = new MeshBuilder();
        ear.Extrude(RegularPolygon(8, 0.12f), -0.04f, 0.04f);

        GameObject root = CreateRoot("HelmetShieldItem", out Transform model);
        model.localPosition = new Vector3(0f, -0.08f, 0f);

        CreatePart(model, "Dome", SaveMesh("Helmet_Dome", dome), blue, Vector3.zero, Quaternion.identity);
        CreatePart(model, "Visor", SaveMesh("Helmet_VisorGlass", visor), visorDark, Vector3.zero, Quaternion.identity);
        CreatePart(model, "Trim_V", SaveMesh("Helmet_TrimV", vTrim), yellow, Vector3.zero, Quaternion.identity);

        Mesh wingMesh = SaveMesh("Helmet_Wing", wing);
        Mesh earMesh = SaveMesh("Helmet_Ear", ear);
        for (int side = -1; side <= 1; side += 2)
        {
            string suffix = side < 0 ? "_Left" : "_Right";
            Quaternion sideways = Quaternion.Euler(0f, -90f, 0f);
            CreatePart(model, "Ear" + suffix, earMesh, blue,
                new Vector3(side * 0.50f, -0.01f, 0f), sideways);
            // Xoè đuôi cánh ra ngoài 22° để nhìn từ phía trước vẫn thấy
            CreatePart(model, "Wing" + suffix, wingMesh, yellow,
                new Vector3(side * 0.555f, 0f, 0f), Quaternion.Euler(0f, side * 22f, 0f) * sideways);
        }

        SavePrefab(root);
    }

    // =====================================================================
    // HÌNH 2D
    // =====================================================================
    private static float Sq(float v) => v * v;

    private static Vector2[] Poly(params float[] xy)
    {
        var points = new Vector2[xy.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
        return points;
    }

    // Dời glyph sang phải, canh giữa khối "x2" (rộng 1.40, cao 1.0) rồi co giãn
    private static Vector2[] Place(Vector2[] glyph, float offsetX, float scale)
    {
        var result = new Vector2[glyph.Length];
        for (int i = 0; i < glyph.Length; i++)
            result[i] = (glyph[i] + new Vector2(offsetX - 0.70f, -0.50f)) * scale;
        return result;
    }

    private static Vector2[] RegularPolygon(int sides, float radius)
    {
        var points = new Vector2[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = Mathf.PI * 2f * (i + 0.5f) / sides;
            points[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }
        return points;
    }

    // Đoạn thẳng bo tròn hai đầu, dùng để tạo viền chữ
    private static Vector2[] Capsule(Vector2 a, Vector2 b, float radius)
    {
        const int steps = 4;
        float baseAngle = Mathf.Atan2(b.y - a.y, b.x - a.x) - Mathf.PI * 0.5f;
        var points = new Vector2[(steps + 1) * 2];
        for (int i = 0; i <= steps; i++)
        {
            float t = baseAngle + Mathf.PI * i / steps;
            points[i] = b + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * radius;
            points[steps + 1 + i] = a - new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * radius;
        }
        return points;
    }

    // Hình chữ nhật vát 4 góc, nằm ngang tại độ cao y
    private static Vector3[] ChamferedRect(float width, float depth, float cut, float y)
    {
        float x = width * 0.5f, z = depth * 0.5f;
        return new[]
        {
            new Vector3(-x + cut, y, -z), new Vector3(x - cut, y, -z),
            new Vector3(x, y, -z + cut), new Vector3(x, y, z - cut),
            new Vector3(x - cut, y, z), new Vector3(-x + cut, y, z),
            new Vector3(-x, y, z - cut), new Vector3(-x, y, -z + cut),
        };
    }

    // =====================================================================
    // DỰNG MESH (flat shading: mỗi tam giác có đỉnh riêng)
    // =====================================================================
    private class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> triangles = new List<int>();

        // 'outward' chỉ hướng mặt ngoài, thứ tự đỉnh được tự sửa cho đúng
        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-12f) return; // bỏ tam giác suy biến

            if (Vector3.Dot(normal, outward) < 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
            }

            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Triangle(a, b, c, outward);
            Triangle(a, c, d, outward);
        }

        /// <summary>Nối các vòng điểm của một khối lồi và đậy hai đầu.</summary>
        public void Loft(Vector3[][] rings)
        {
            Vector3 center = Vector3.zero;
            int total = 0;
            foreach (Vector3[] ring in rings)
                foreach (Vector3 p in ring) { center += p; total++; }
            center /= total;

            int n = rings[0].Length;
            for (int r = 0; r < rings.Length - 1; r++)
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector3 a = rings[r][i], b = rings[r][j], c = rings[r + 1][j], d = rings[r + 1][i];
                    Quad(a, b, c, d, (a + b + c + d) * 0.25f - center);
                }

            Vector3[] first = rings[0], last = rings[rings.Length - 1];
            for (int i = 1; i < n - 1; i++)
            {
                Triangle(first[0], first[i], first[i + 1], first[0] - center);
                Triangle(last[0], last[i], last[i + 1], last[0] - center);
            }
        }

        /// <summary>Ống đa giác chạy theo đường dẫn nằm trong mặt phẳng XY.</summary>
        public void Tube(List<Vector2> path, float radius, int sides)
        {
            var rings = new Vector3[path.Count][];
            var tangents = new Vector2[path.Count];
            for (int p = 0; p < path.Count; p++)
            {
                Vector2 next = path[Mathf.Min(p + 1, path.Count - 1)];
                Vector2 prev = path[Mathf.Max(p - 1, 0)];
                Vector2 t = (next - prev).normalized;
                // Hai đầu chân chữ U giữ mặt cắt thẳng đứng theo đoạn kề
                if (p == 0) t = (path[1] - path[0]).normalized;
                if (p == path.Count - 1) t = (path[p] - path[p - 1]).normalized;
                tangents[p] = t;

                var side = new Vector3(-t.y, t.x, 0f);
                rings[p] = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = Mathf.PI * 2f * (i + 0.5f) / sides;
                    rings[p][i] = (Vector3)path[p] + (side * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a)) * radius;
                }
            }

            for (int p = 0; p < path.Count - 1; p++)
            {
                Vector3 axis = (Vector3)(path[p] + path[p + 1]) * 0.5f;
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    Vector3 a = rings[p][i], b = rings[p][j], c = rings[p + 1][j], d = rings[p + 1][i];
                    Quad(a, b, c, d, (a + b + c + d) * 0.25f - axis);
                }
            }

            int end = path.Count - 1;
            for (int i = 1; i < sides - 1; i++)
            {
                Triangle(rings[0][0], rings[0][i], rings[0][i + 1], -(Vector3)tangents[0]);
                Triangle(rings[end][0], rings[end][i], rings[end][i + 1], (Vector3)tangents[end]);
            }
        }

        /// <summary>Đùn một đa giác 2D (cho phép lõm, thứ tự ngược chiều kim đồng hồ) theo trục Z.</summary>
        public void Extrude(Vector2[] polygon, float zFront, float zBack)
        {
            var front = new Vector3(0f, 0f, zFront);
            var back = new Vector3(0f, 0f, zBack);

            // Cắt tai (ear clipping) cho hai mặt trước/sau
            var remaining = new List<int>();
            for (int i = 0; i < polygon.Length; i++) remaining.Add(i);

            while (remaining.Count >= 3)
            {
                bool clipped = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int ia = remaining[(i + remaining.Count - 1) % remaining.Count];
                    int ib = remaining[i];
                    int ic = remaining[(i + 1) % remaining.Count];
                    Vector2 a = polygon[ia], b = polygon[ib], c = polygon[ic];
                    if (Cross(b - a, c - b) <= 0f) continue; // đỉnh lõm

                    bool containsPoint = false;
                    foreach (int k in remaining)
                    {
                        if (k == ia || k == ib || k == ic) continue;
                        Vector2 p = polygon[k];
                        if (Cross(b - a, p - a) >= 0f && Cross(c - b, p - b) >= 0f && Cross(a - c, p - c) >= 0f)
                        {
                            containsPoint = true;
                            break;
                        }
                    }
                    if (containsPoint) continue;

                    Triangle((Vector3)a + front, (Vector3)b + front, (Vector3)c + front, Vector3.back);
                    Triangle((Vector3)a + back, (Vector3)b + back, (Vector3)c + back, Vector3.forward);
                    remaining.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped)
                {
                    Debug.LogWarning("[PowerUp Builder] Đa giác không hợp lệ, không tam giác hoá được.");
                    break;
                }
            }

            // Mặt bên
            for (int i = 0; i < polygon.Length; i++)
            {
                Vector2 a = polygon[i], b = polygon[(i + 1) % polygon.Length];
                var outward = new Vector3(b.y - a.y, a.x - b.x, 0f);
                Quad((Vector3)a + front, (Vector3)b + front, (Vector3)b + back, (Vector3)a + back, outward);
            }
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>Mảnh vỏ cầu có độ dày; mép dưới/trên thay đổi theo azimuth.</summary>
        public void Shell(float inner, float outer, float azMin, float azMax, int azSegments, int elSegments,
            System.Func<float, float> bottom, System.Func<float, float> top)
        {
            Vector3 Point(float radius, int i, float v)
            {
                float az = Mathf.Lerp(azMin, azMax, (float)i / azSegments);
                float el = Mathf.Lerp(bottom(az), top(az), v) * Mathf.Deg2Rad;
                float a = az * Mathf.Deg2Rad;
                // Ellipsoid bán kính cơ sở 0.5, hơi dẹt theo chiều cao
                return new Vector3(
                    Mathf.Cos(el) * Mathf.Sin(a) * 0.50f,
                    Mathf.Sin(el) * 0.48f,
                    -Mathf.Cos(el) * Mathf.Cos(a) * 0.52f) * radius;
            }

            for (int i = 0; i < azSegments; i++)
                for (int e = 0; e < elSegments; e++)
                {
                    float v0 = (float)e / elSegments, v1 = (float)(e + 1) / elSegments;
                    foreach (float r in new[] { outer, inner })
                    {
                        Vector3 a = Point(r, i, v0), b = Point(r, i + 1, v0);
                        Vector3 c = Point(r, i + 1, v1), d = Point(r, i, v1);
                        Vector3 radial = a + b + c + d;
                        Quad(a, b, c, d, r == outer ? radial : -radial);
                    }
                }

            // Mép dưới và mép trên
            for (int i = 0; i < azSegments; i++)
            {
                for (int edge = 0; edge <= 1; edge++)
                {
                    float v = edge, insideV = edge == 0 ? 0.1f : 0.9f;
                    Vector3 outward = Point(outer, i, v) - Point(outer, i, insideV);
                    Quad(Point(inner, i, v), Point(inner, i + 1, v),
                         Point(outer, i + 1, v), Point(outer, i, v), outward);
                }
            }

            // Mép hai bên (không cần khi vỏ khép kín 360°)
            if (azMax - azMin >= 359.9f) return;
            for (int e = 0; e < elSegments; e++)
            {
                float v0 = (float)e / elSegments, v1 = (float)(e + 1) / elSegments;
                foreach (int i in new[] { 0, azSegments })
                {
                    int neighbor = i == 0 ? 1 : azSegments - 1;
                    Vector3 outward = Point(outer, i, v0) - Point(outer, neighbor, v0);
                    Quad(Point(inner, i, v0), Point(outer, i, v0),
                         Point(outer, i, v1), Point(inner, i, v1), outward);
                }
            }
        }

        public void CopyTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }

    // =====================================================================
    // ASSET & PREFAB
    // =====================================================================
    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    private static Material GetMaterial(string name, Color color, float metallic, float smoothness, float glow)
    {
        string path = MaterialDir + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(litShader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = litShader;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);

        // Phát sáng nhẹ để màu vẫn tươi khi scene thiếu ánh sáng / reflection probe
        if (glow > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.SetColor("_EmissionColor", color * glow);
        }
        else
        {
            material.DisableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            material.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh SaveMesh(string name, MeshBuilder builder)
    {
        string path = MeshDir + "/" + name + ".asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = name };

        builder.CopyTo(mesh);

        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // Cấu trúc: Root (trigger) > Visual (tự xoay) > Model (độ nghiêng) > các mảnh
    private static GameObject CreateRoot(string name, out Transform model)
    {
        var root = new GameObject(name);
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.65f;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.AddComponent<PowerUpSpinner>();

        model = new GameObject("Model").transform;
        model.SetParent(visual.transform, false);
        return root;
    }

    private static void CreatePart(Transform parent, string name, Mesh mesh, Material material,
        Vector3 position, Quaternion rotation)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = rotation;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void SavePrefab(GameObject root)
    {
        string path = PrefabDir + "/" + root.name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
        if (!success) Debug.LogError("[PowerUp Builder] Không lưu được prefab: " + path);
        Object.DestroyImmediate(root);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}