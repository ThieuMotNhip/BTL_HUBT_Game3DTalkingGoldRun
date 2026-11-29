// Đặt file này tại: Assets/Editor/ObstacleModelBuilder.cs
// Menu: Tools > Build Custom Obstacles
//
// Quy ước: 1 unit = 1m, pivot của mỗi prefab nằm ở tâm đáy (y = 0),
// chiều rộng theo trục X, hướng chạy theo trục Z (người chơi chạy về +Z).

using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ObstacleModelBuilder
{
    private const string PrefabFolder = "Assets/GoldRun/Prefabs/CustomObstacles";
    private const string MaterialFolder = "Assets/GoldRun/Materials/Custom";
    private const string ShaderName = "Universal Render Pipeline/Lit";

    private class Palette
    {
        public Material Red;
        public Material White;
        public Material Yellow;
        public Material Black;
        public Material DarkGray;
        public Material WarningLight;
        public Material BusBlue;
        public Material WindowGlass;
        public Material Headlight;
        public Material TailLight;
    }

    [MenuItem("Tools/Build Custom Obstacles")]
    public static void BuildAll()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            EditorUtility.DisplayDialog(
                "Build Custom Obstacles",
                "Không tìm thấy shader \"" + ShaderName + "\".\n" +
                "Hãy cài package Universal RP trong Package Manager rồi chạy lại.",
                "OK");
            return;
        }

        if (GraphicsSettings.currentRenderPipeline == null)
        {
            Debug.LogWarning(
                "[ObstacleModelBuilder] Project chưa gán URP Asset, material có thể bị màu tím. " +
                "Kiểm tra Project Settings > Graphics và Project Settings > Quality.");
        }

        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);

        Palette palette = CreatePalette(shader);

        int saved = 0;
        if (SavePrefab(BuildLowBarrier(palette))) saved++;
        if (SavePrefab(BuildOverheadGate(palette))) saved++;
        if (SavePrefab(BuildStaticBus(palette))) saved++;

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Object>(PrefabFolder));
        Debug.Log("[ObstacleModelBuilder] Đã lưu " + saved + "/3 prefab vào " + PrefabFolder);
    }

    // =====================================================================
    // 1. LowBarrier: rộng 2.0m, cao 1.0m (tính cả đèn) -> nhảy qua
    // =====================================================================
    private static GameObject BuildLowBarrier(Palette p)
    {
        GameObject root = new GameObject("LowBarrier");
        Transform t = root.transform;

        for (int side = -1; side <= 1; side += 2)
        {
            string suffix = side < 0 ? "_L" : "_R";
            float x = side * 0.9f;

            // Chân đế (y: 0 -> 0.08)
            AddCube(t, "Foot" + suffix, new Vector3(x, 0.04f, 0f), new Vector3(0.2f, 0.08f, 0.5f), p.Black);

            // Trụ đứng (y: 0.08 -> 0.85)
            AddCube(t, "Post" + suffix, new Vector3(x, 0.465f, 0f), new Vector3(0.12f, 0.77f, 0.12f), p.White);

            // Đế đèn (y: 0.85 -> 0.88)
            AddCylinder(t, "LampBase" + suffix, new Vector3(x, 0.865f, 0f), 0.18f, 0.03f, p.Black);

            // Đèn cảnh báo vàng (y: 0.88 -> 1.0)
            AddCylinder(t, "WarningLamp" + suffix, new Vector3(x, 0.94f, 0f), 0.16f, 0.12f, p.WarningLight);
        }

        // Thanh ngang sọc đỏ - trắng (y: 0.5 -> 0.8), số sọc lẻ để hai đầu đều là đỏ
        AddStripedBoard(t, "Bar", new Vector3(0f, 0.65f, 0f), new Vector3(2.0f, 0.3f, 0.16f), 7, p.Red, p.White);

        AddBoxCollider(root, new Vector3(0f, 0.5f, 0f), new Vector3(2.0f, 1.0f, 0.3f));
        return root;
    }

    // =====================================================================
    // 2. OverheadGate: cao 2.5m, bảng chắn 1.4m -> 2.2m -> trượt chui qua
    //    Lòng cổng rộng 2.0m, phủ bì 2.4m
    // =====================================================================
    private static GameObject BuildOverheadGate(Palette p)
    {
        GameObject root = new GameObject("OverheadGate");
        Transform t = root.transform;

        for (int side = -1; side <= 1; side += 2)
        {
            string suffix = side < 0 ? "_L" : "_R";
            float x = side * 1.1f;

            // Chân đế (y: 0 -> 0.1)
            AddCube(t, "Base" + suffix, new Vector3(x, 0.05f, 0f), new Vector3(0.2f, 0.1f, 0.5f), p.Black);

            // Cột trụ (y: 0.1 -> 2.4)
            AddCube(t, "Pillar" + suffix, new Vector3(x, 1.25f, 0f), new Vector3(0.2f, 2.3f, 0.2f), p.DarkGray);

            // Mũ cột (y: 2.4 -> 2.5)
            AddCube(t, "Cap" + suffix, new Vector3(x, 2.45f, 0f), new Vector3(0.2f, 0.1f, 0.2f), p.Yellow);

            // Thanh treo nối bảng với xà ngang (y: 2.2 -> 2.32)
            AddCylinder(t, "Hanger" + suffix, new Vector3(side * 0.6f, 2.26f, 0f), 0.06f, 0.12f, p.Black);
        }

        // Xà ngang trên (y: 2.32 -> 2.42)
        AddCube(t, "TopBeam", new Vector3(0f, 2.37f, 0f), new Vector3(2.0f, 0.1f, 0.12f), p.DarkGray);

        // Bảng chắn sọc vàng - đen (y: 1.4 -> 2.2)
        AddStripedBoard(t, "Board", new Vector3(0f, 1.8f, 0f), new Vector3(2.0f, 0.8f, 0.14f), 9, p.Yellow, p.Black);

        // Hai cột
        AddBoxCollider(root, new Vector3(-1.1f, 1.25f, 0f), new Vector3(0.2f, 2.5f, 0.2f));
        AddBoxCollider(root, new Vector3(1.1f, 1.25f, 0f), new Vector3(0.2f, 2.5f, 0.2f));
        // Phần chắn phía trên (y: 1.4 -> 2.5), kín đến đỉnh để không nhảy lọt qua khe
        AddBoxCollider(root, new Vector3(0f, 1.95f, 0f), new Vector3(2.0f, 1.1f, 0.2f));
        return root;
    }

    // =====================================================================
    // 3. StaticBus: rộng 2.0m, cao 2.4m, dài 5.5m. Đầu xe quay về -Z
    // =====================================================================
    private static GameObject BuildStaticBus(Palette p)
    {
        GameObject root = new GameObject("StaticBus");
        Transform t = root.transform;

        // Thân xe (y: 0.35 -> 2.2, z: -2.68 -> 2.68)
        AddCube(t, "Body", new Vector3(0f, 1.275f, 0f), new Vector3(1.88f, 1.85f, 5.36f), p.BusBlue);

        // Nóc trắng (y: 2.2 -> 2.4)
        AddCube(t, "Roof", new Vector3(0f, 2.3f, 0f), new Vector3(1.8f, 0.2f, 5.2f), p.White);

        // Cản trước và sau (mép ngoài z = ±2.75)
        AddCube(t, "Bumper_Front", new Vector3(0f, 0.44f, -2.7f), new Vector3(1.8f, 0.22f, 0.1f), p.DarkGray);
        AddCube(t, "Bumper_Rear", new Vector3(0f, 0.44f, 2.7f), new Vector3(1.8f, 0.22f, 0.1f), p.DarkGray);

        // Kính trước và sau
        AddCube(t, "Windshield", new Vector3(0f, 1.6f, -2.685f), new Vector3(1.65f, 0.8f, 0.02f), p.WindowGlass);
        AddCube(t, "Window_Rear", new Vector3(0f, 1.65f, 2.685f), new Vector3(1.5f, 0.6f, 0.02f), p.WindowGlass);

        for (int side = -1; side <= 1; side += 2)
        {
            string suffix = side < 0 ? "_L" : "_R";

            // 5 ô cửa sổ mỗi bên
            for (int i = 0; i < 5; i++)
            {
                float z = (i - 2) * 0.98f;
                AddCube(t, "Window" + suffix + "_" + (i + 1),
                    new Vector3(side * 0.945f, 1.65f, z), new Vector3(0.02f, 0.6f, 0.78f), p.WindowGlass);
            }

            // Đường viền trắng dọc thân
            AddCube(t, "SideStripe" + suffix,
                new Vector3(side * 0.945f, 1.1f, 0f), new Vector3(0.02f, 0.1f, 5.2f), p.White);

            // Đèn pha và đèn hậu
            AddCube(t, "Headlight" + suffix,
                new Vector3(side * 0.62f, 0.8f, -2.69f), new Vector3(0.28f, 0.18f, 0.04f), p.Headlight);
            AddCube(t, "TailLight" + suffix,
                new Vector3(side * 0.7f, 0.8f, 2.69f), new Vector3(0.2f, 0.26f, 0.04f), p.TailLight);

            // 2 bánh xe mỗi bên, trục bánh nằm theo trục X
            for (int end = -1; end <= 1; end += 2)
            {
                string wheelName = suffix + (end < 0 ? "_Front" : "_Rear");
                float z = end * 1.75f;
                Vector3 axisX = new Vector3(0f, 0f, 90f);

                AddCylinder(t, "Wheel" + wheelName,
                    new Vector3(side * 0.86f, 0.35f, z), 0.7f, 0.24f, p.Black, axisX);
                AddCylinder(t, "Hub" + wheelName,
                    new Vector3(side * 0.99f, 0.35f, z), 0.3f, 0.02f, p.DarkGray, axisX);
            }
        }

        AddBoxCollider(root, new Vector3(0f, 1.2f, 0f), new Vector3(2.0f, 2.4f, 5.5f));
        return root;
    }

    // =====================================================================
    // Material
    // =====================================================================
    private static Palette CreatePalette(Shader shader)
    {
        return new Palette
        {
            Red = CreateMaterial(shader, "M_Obstacle_Red", Hex("#E53935")),
            White = CreateMaterial(shader, "M_Obstacle_White", Hex("#F5F5F5")),
            Yellow = CreateMaterial(shader, "M_Obstacle_Yellow", Hex("#FFC107")),
            Black = CreateMaterial(shader, "M_Obstacle_Black", Hex("#1C1C1C")),
            DarkGray = CreateMaterial(shader, "M_Obstacle_DarkGray", Hex("#55595E")),
            WarningLight = CreateMaterial(shader, "M_Obstacle_WarningLight", Hex("#FFD600"), 0.5f, 1.5f),
            BusBlue = CreateMaterial(shader, "M_Bus_Blue", Hex("#1E6FD9"), 0.35f),
            WindowGlass = CreateMaterial(shader, "M_Bus_WindowGlass", Hex("#17263A"), 0.8f),
            Headlight = CreateMaterial(shader, "M_Bus_Headlight", Hex("#FFF3C4"), 0.5f, 1.0f),
            TailLight = CreateMaterial(shader, "M_Bus_TailLight", Hex("#D50000"), 0.5f, 0.8f)
        };
    }

    // Tạo mới hoặc cập nhật material có sẵn (giữ nguyên GUID, không mất tham chiếu).
    private static Material CreateMaterial(Shader shader, string name, Color color,
        float smoothness = 0.15f, float emission = 0f)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = shader;
        }

        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", smoothness);
        material.enableInstancing = true;

        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    // =====================================================================
    // Helper dựng hình
    // =====================================================================
    private static void AddCube(Transform parent, string name, Vector3 center, Vector3 size, Material material)
    {
        AddPrimitive(PrimitiveType.Cube, parent, name, center, size, Vector3.zero, material);
    }

    // Cylinder mặc định của Unity cao 2 unit, đường kính 1 unit.
    private static void AddCylinder(Transform parent, string name, Vector3 center,
        float diameter, float length, Material material, Vector3 euler = default)
    {
        Vector3 scale = new Vector3(diameter, length * 0.5f, diameter);
        AddPrimitive(PrimitiveType.Cylinder, parent, name, center, scale, euler, material);
    }

    private static void AddPrimitive(PrimitiveType type, Transform parent, string name,
        Vector3 position, Vector3 scale, Vector3 euler, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localEulerAngles = euler;
        part.transform.localScale = scale;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;

        // Bỏ collider của từng khối, va chạm dùng BoxCollider gọn ở object gốc.
        Object.DestroyImmediate(part.GetComponent<Collider>());
    }

    // Ghép bảng sọc dọc từ nhiều khối Cube xen kẽ 2 màu.
    private static void AddStripedBoard(Transform parent, string name, Vector3 center, Vector3 size,
        int stripeCount, Material first, Material second)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = center;

        float stripeWidth = size.x / stripeCount;
        for (int i = 0; i < stripeCount; i++)
        {
            float x = -size.x * 0.5f + stripeWidth * (i + 0.5f);
            AddCube(group, "Stripe_" + (i + 1), new Vector3(x, 0f, 0f),
                new Vector3(stripeWidth, size.y, size.z), i % 2 == 0 ? first : second);
        }
    }

    private static void AddBoxCollider(GameObject target, Vector3 center, Vector3 size)
    {
        BoxCollider box = target.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;
    }

    // =====================================================================
    // Lưu asset
    // =====================================================================
    private static bool SavePrefab(GameObject root)
    {
        string path = PrefabFolder + "/" + root.name + ".prefab";
        try
        {
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success) Debug.LogError("[ObstacleModelBuilder] Không lưu được prefab: " + path);
            return success;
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
}