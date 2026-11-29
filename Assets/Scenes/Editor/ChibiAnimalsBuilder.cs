using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Build 5 Chibi Animals
/// Ghép 5 nhân vật chibi từ khối cơ bản, tạo material URP/Lit và xuất prefab cao 1.6m.
/// Quy ước: chân ở y = 0, mặt nhìn về +Z, bên trái của nhân vật là -X.
/// </summary>
public static class ChibiAnimalsBuilder
{
    private const string MaterialFolder = "Assets/GoldRun/Materials/Chibi";
    private const string PrefabFolder = "Assets/GoldRun/Prefabs/Chibi";
    private const string ShaderName = "Universal Render Pipeline/Lit";
    private const float TargetHeight = 1.6f;

    private const PrimitiveType Sphere = PrimitiveType.Sphere;
    private const PrimitiveType Capsule = PrimitiveType.Capsule;
    private const PrimitiveType Cube = PrimitiveType.Cube;
    private const PrimitiveType Cylinder = PrimitiveType.Cylinder;

    private static Shader litShader;
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

    private sealed class Rig
    {
        public Transform root, visual, model;
        public Transform head, body, leftArm, rightArm, leftLeg, rightLeg;
    }

    [MenuItem("Tools/Build 5 Chibi Animals")]
    public static void BuildAll()
    {
        litShader = Shader.Find(ShaderName);
        if (litShader == null)
        {
            EditorUtility.DisplayDialog("Chibi Builder",
                $"Không tìm thấy shader '{ShaderName}'. Hãy kiểm tra project đã cài và bật URP.", "OK");
            return;
        }

        Materials.Clear();
        EnsureFolder(MaterialFolder);
        EnsureFolder(PrefabFolder);

        int saved = 0;
        saved += BuildBunny();
        saved += BuildPenguin();
        saved += BuildPanda();
        saved += BuildFrog();
        saved += BuildKoala();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Chibi Builder: đã lưu {saved}/5 prefab vào {PrefabFolder}");
    }

    // ───────────────────── 5 nhân vật ─────────────────────

    private static int BuildBunny()
    {
        Material fur = Mat("CreamFur", "#F7EFE2");
        Material pink = Mat("SoftPink", "#F4A6B8");
        Material yellow = Mat("RaincoatYellow", "#FFC928");
        Material navy = Mat("ButtonNavy", "#263A63");

        Rig r = CreateRig("YellowRaincoatBunny");
        BuildLimbs(r, yellow, fur, fur, yellow, true);
        BuildTorso(r, yellow);

        Part(Cylinder, "CoatHem", r.body, V(0f, 0.46f, 0f), V(0.54f, 0.07f, 0.46f), yellow);
        Part(Cylinder, "Collar", r.body, V(0f, 0.80f, 0f), V(0.42f, 0.03f, 0.36f), navy);
        Part(Sphere, "ButtonTop", r.body, V(0f, 0.70f, 0.20f), V(0.06f, 0.06f, 0.04f), navy);
        Part(Sphere, "ButtonMid", r.body, V(0f, 0.60f, 0.20f), V(0.06f, 0.06f, 0.04f), navy);
        Part(Sphere, "ButtonLow", r.body, V(0f, 0.48f, 0.232f), V(0.06f, 0.06f, 0.04f), navy);
        Part(Sphere, "Tail", r.body, V(0f, 0.46f, -0.28f), V(0.16f, 0.16f, 0.16f), fur);

        BuildHead(r, fur);
        BuildEyes(r, 0.15f, 1.15f, 0.31f);
        Part(Sphere, "Nose", r.head, V(0f, 1.04f, 0.33f), V(0.08f, 0.055f, 0.05f), pink);
        Part(Cube, "ToothLeft", r.head, V(-0.026f, 0.95f, 0.30f), V(0.045f, 0.07f, 0.03f), Mat("White", "#FFFFFF"));
        Part(Cube, "ToothRight", r.head, V(0.026f, 0.95f, 0.30f), V(0.045f, 0.07f, 0.03f), Mat("White", "#FFFFFF"));

        foreach (float side in new[] { -1f, 1f })
        {
            string s = side < 0 ? "Left" : "Right";
            Vector3 tilt = V(0f, 0f, -side * 12f);
            Part(Capsule, s + "Ear", r.head, V(side * 0.17f, 1.60f, 0f), V(0.15f, 0.24f, 0.09f), fur, tilt);
            Part(Capsule, s + "EarInner", r.head, V(side * 0.17f, 1.60f, 0.04f), V(0.08f, 0.18f, 0.04f), pink, tilt);
            Part(Sphere, s + "Cheek", r.head, V(side * 0.23f, 1.02f, 0.26f), V(0.10f, 0.06f, 0.04f), pink);
        }

        return Finish(r);
    }

    private static int BuildPenguin()
    {
        Material navy = Mat("PenguinNavy", "#26324A");
        Material white = Mat("White", "#FFFFFF");
        Material orange = Mat("BeakOrange", "#FF8A1F");
        Material green = Mat("ScarfGreen", "#2FA45A");

        Rig r = CreateRig("GreenScarfPenguin");
        BuildLimbs(r, navy, navy, orange, orange, false);
        BuildTorso(r, navy);

        Part(Sphere, "Belly", r.body, V(0f, 0.58f, 0.13f), V(0.36f, 0.42f, 0.18f), white);
        Part(Cylinder, "Scarf", r.body, V(0f, 0.80f, 0f), V(0.50f, 0.04f, 0.44f), green);
        Part(Cube, "ScarfEnd", r.body, V(0.12f, 0.67f, 0.24f), V(0.11f, 0.24f, 0.04f), green, V(0f, 0f, 8f));
        Part(Cube, "Tail", r.body, V(0f, 0.43f, -0.22f), V(0.16f, 0.07f, 0.14f), navy, V(-25f, 0f, 0f));

        BuildHead(r, navy);
        Part(Sphere, "FaceLeft", r.head, V(-0.11f, 1.11f, 0.27f), V(0.30f, 0.34f, 0.14f), white);
        Part(Sphere, "FaceRight", r.head, V(0.11f, 1.11f, 0.27f), V(0.30f, 0.34f, 0.14f), white);
        BuildEyes(r, 0.13f, 1.15f, 0.325f);
        Part(Cube, "BeakTop", r.head, V(0f, 1.03f, 0.37f), V(0.17f, 0.06f, 0.14f), orange);
        Part(Cube, "BeakBottom", r.head, V(0f, 0.975f, 0.35f), V(0.12f, 0.04f, 0.10f), orange);
        Part(Sphere, "Tuft", r.head, V(0f, 1.47f, 0f), V(0.09f, 0.16f, 0.09f), navy, V(0f, 0f, -20f));

        return Finish(r);
    }

    private static int BuildPanda()
    {
        Material white = Mat("White", "#FFFFFF");
        Material black = Mat("InkBlack", "#1B1B1F");
        Material orange = Mat("VestOrange", "#F2761F");
        Material cream = Mat("ShirtCream", "#F3E3BF");
        Material brown = Mat("LeatherBrown", "#7A4E2D");

        Rig r = CreateRig("OrangeVestPanda");
        BuildLimbs(r, black, black, brown, black, true);
        BuildTorso(r, orange);

        Part(Cube, "ShirtFront", r.body, V(0f, 0.63f, 0.19f), V(0.11f, 0.28f, 0.04f), cream);
        Part(Cube, "PocketLeft", r.body, V(-0.13f, 0.57f, 0.18f), V(0.09f, 0.08f, 0.04f), brown);
        Part(Cube, "PocketRight", r.body, V(0.13f, 0.57f, 0.18f), V(0.09f, 0.08f, 0.04f), brown);
        Part(Capsule, "Shorts", r.body, V(0f, 0.45f, 0f), V(0.50f, 0.12f, 0.42f), brown);
        Part(Cube, "Backpack", r.body, V(0f, 0.63f, -0.25f), V(0.30f, 0.28f, 0.16f), brown);
        Part(Cylinder, "BedRoll", r.body, V(0f, 0.80f, -0.27f), V(0.11f, 0.18f, 0.11f), cream, V(0f, 0f, 90f));

        BuildHead(r, white);
        foreach (float side in new[] { -1f, 1f })
        {
            string s = side < 0 ? "Left" : "Right";
            Part(Sphere, s + "Ear", r.head, V(side * 0.28f, 1.43f, 0f), V(0.24f, 0.24f, 0.14f), black);
            Part(Sphere, s + "EyePatch", r.head, V(side * 0.15f, 1.14f, 0.285f), V(0.21f, 0.25f, 0.10f), black,
                V(0f, 0f, side * 28f));
        }
        BuildEyes(r, 0.14f, 1.15f, 0.335f, 0.7f);
        Part(Sphere, "Muzzle", r.head, V(0f, 0.98f, 0.28f), V(0.22f, 0.14f, 0.13f), white);
        Part(Sphere, "Nose", r.head, V(0f, 1.01f, 0.345f), V(0.08f, 0.05f, 0.04f), black);

        return Finish(r);
    }

    private static int BuildFrog()
    {
        Material green = Mat("FrogGreen", "#7BC443");
        Material purple = Mat("OverallsPurple", "#7247B5");
        Material cream = Mat("ShirtCream", "#F3E3BF");
        Material yellow = Mat("ButtonYellow", "#FFD23F");
        Material white = Mat("White", "#FFFFFF");
        Material black = Mat("InkBlack", "#1B1B1F");
        Material pink = Mat("SoftPink", "#F4A6B8");

        Rig r = CreateRig("PurpleOverallsFrog");
        BuildLimbs(r, cream, green, purple, green, true);
        BuildTorso(r, cream);

        Part(Capsule, "OverallsBase", r.body, V(0f, 0.48f, 0f), V(0.50f, 0.15f, 0.42f), purple);
        Part(Cube, "Bib", r.body, V(0f, 0.63f, 0.19f), V(0.27f, 0.19f, 0.05f), purple);
        foreach (float side in new[] { -1f, 1f })
        {
            string s = side < 0 ? "Left" : "Right";
            Part(Cube, s + "Strap", r.body, V(side * 0.11f, 0.76f, 0.17f), V(0.05f, 0.13f, 0.05f), purple);
            Part(Sphere, s + "Button", r.body, V(side * 0.11f, 0.70f, 0.215f), V(0.05f, 0.05f, 0.03f), yellow);
        }

        BuildHead(r, green);
        foreach (float side in new[] { -1f, 1f })
        {
            string s = side < 0 ? "Left" : "Right";
            Part(Sphere, s + "EyeBulb", r.head, V(side * 0.20f, 1.42f, 0.12f), V(0.27f, 0.27f, 0.27f), green);
            Part(Sphere, s + "EyeWhite", r.head, V(side * 0.20f, 1.44f, 0.22f), V(0.17f, 0.17f, 0.12f), white);
            Part(Sphere, s + "Pupil", r.head, V(side * 0.20f, 1.44f, 0.28f), V(0.08f, 0.10f, 0.04f), black);
            Part(Sphere, s + "Glint", r.head, V(side * 0.20f - 0.015f, 1.465f, 0.30f), V(0.028f, 0.028f, 0.02f), white);
            Part(Sphere, s + "Cheek", r.head, V(side * 0.25f, 1.05f, 0.24f), V(0.11f, 0.07f, 0.05f), pink);
            Part(Sphere, s + "Nostril", r.head, V(side * 0.045f, 1.15f, 0.34f), V(0.025f, 0.025f, 0.02f), black);
        }
        Part(Cube, "Mouth", r.head, V(0f, 1.01f, 0.325f), V(0.24f, 0.025f, 0.025f), black);

        return Finish(r);
    }

    private static int BuildKoala()
    {
        Material fur = Mat("KoalaGray", "#A9ADB8");
        Material light = Mat("EarCream", "#EFE6E4");
        Material pink = Mat("SweaterPink", "#EF6F9A");
        Material darkPink = Mat("SweaterTrim", "#C94C7A");
        Material teal = Mat("PantsTeal", "#285E61");
        Material black = Mat("InkBlack", "#1B1B1F");

        Rig r = CreateRig("PinkSweaterKoala");
        BuildLimbs(r, pink, fur, teal, fur, true);
        BuildTorso(r, pink);

        Part(Capsule, "Pants", r.body, V(0f, 0.44f, 0f), V(0.49f, 0.11f, 0.41f), teal);
        Part(Cylinder, "SweaterHem", r.body, V(0f, 0.52f, 0f), V(0.51f, 0.025f, 0.43f), darkPink);
        Part(Cylinder, "Collar", r.body, V(0f, 0.80f, 0f), V(0.40f, 0.03f, 0.34f), darkPink);
        Part(Cube, "ChestStripe", r.body, V(0f, 0.66f, 0.19f), V(0.26f, 0.05f, 0.04f), light);

        BuildHead(r, fur);
        foreach (float side in new[] { -1f, 1f })
        {
            string s = side < 0 ? "Left" : "Right";
            Part(Sphere, s + "Ear", r.head, V(side * 0.38f, 1.35f, 0f), V(0.34f, 0.34f, 0.14f), fur);
            Part(Sphere, s + "EarInner", r.head, V(side * 0.39f, 1.36f, 0.05f), V(0.21f, 0.21f, 0.08f), light);
        }
        BuildEyes(r, 0.18f, 1.15f, 0.30f, 0.75f);
        Part(Sphere, "Nose", r.head, V(0f, 1.06f, 0.335f), V(0.14f, 0.20f, 0.09f), black);
        Part(Cube, "Mouth", r.head, V(0f, 0.91f, 0.27f), V(0.09f, 0.022f, 0.03f), black);

        return Finish(r);
    }

    // ───────────────────── Khung xương chung ─────────────────────

    private static Rig CreateRig(string characterName)
    {
        var r = new Rig();
        r.root = new GameObject(characterName).transform;
        r.visual = Group("Visual", r.root, Vector3.zero);   // animator di chuyển node này
        r.model = Group("Model", r.visual, Vector3.zero);   // chuẩn hoá chiều cao

        r.body = Group("Body", r.model, V(0f, 0.40f, 0f));
        r.head = Group("Head", r.model, V(0f, 0.80f, 0f));           // tâm ở cổ
        r.leftArm = Group("LeftArm", r.model, V(-0.27f, 0.73f, 0f)); // tâm ở vai
        r.rightArm = Group("RightArm", r.model, V(0.27f, 0.73f, 0f));
        r.leftLeg = Group("LeftLeg", r.model, V(-0.13f, 0.40f, 0f)); // tâm ở hông
        r.rightLeg = Group("RightLeg", r.model, V(0.13f, 0.40f, 0f));
        return r;
    }

    private static void BuildTorso(Rig r, Material mat)
    {
        Part(Capsule, "Torso", r.body, V(0f, 0.60f, 0f), V(0.48f, 0.25f, 0.40f), mat);
    }

    private static void BuildHead(Rig r, Material mat)
    {
        Part(Sphere, "Skull", r.head, V(0f, 1.12f, 0f), V(0.78f, 0.68f, 0.68f), mat);
    }

    private static void BuildLimbs(Rig r, Material sleeve, Material hand, Material leg, Material foot, bool hasHands)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            Transform arm = side < 0 ? r.leftArm : r.rightArm;
            Transform legJoint = side < 0 ? r.leftLeg : r.rightLeg;

            // Không có bàn tay: tay dẹt dạng cánh.
            Vector3 armScale = hasHands ? V(0.13f, 0.19f, 0.13f) : V(0.09f, 0.21f, 0.18f);
            Part(Capsule, "ArmMesh", arm, V(side * 0.28f, 0.56f, 0f), armScale, sleeve);
            if (hasHands)
                Part(Sphere, "Hand", arm, V(side * 0.28f, 0.38f, 0f), V(0.14f, 0.14f, 0.14f), hand);

            Part(Capsule, "LegMesh", legJoint, V(side * 0.13f, 0.23f, 0f), V(0.17f, 0.17f, 0.17f), leg);
            Part(Cube, "Foot", legJoint, V(side * 0.13f, 0.05f, 0.05f), V(0.19f, 0.10f, 0.26f), foot);
        }
    }

    private static void BuildEyes(Rig r, float spacing, float y, float z, float size = 1f)
    {
        Material white = Mat("White", "#FFFFFF");
        Material black = Mat("InkBlack", "#1B1B1F");

        foreach (float side in new[] { -1f, 1f })
        {
            string s = side < 0 ? "Left" : "Right";
            float x = side * spacing;
            Part(Sphere, s + "EyeWhite", r.head, V(x, y, z), V(0.15f, 0.17f, 0.06f) * size, white);
            Part(Sphere, s + "Pupil", r.head, V(x, y, z + 0.025f), V(0.10f, 0.12f, 0.04f) * size, black);
            Part(Sphere, s + "Glint", r.head, V(x - 0.018f, y + 0.025f, z + 0.042f),
                V(0.032f, 0.032f, 0.02f) * size, white);
        }
    }

    private static int Finish(Rig r)
    {
        // Xoè nhẹ hai tay ở tư thế nghỉ (xoay sau khi đã gắn khối).
        r.leftArm.localRotation = Quaternion.Euler(0f, 0f, -14f);
        r.rightArm.localRotation = Quaternion.Euler(0f, 0f, 14f);

        NormalizeHeight(r);

        var animator = r.root.gameObject.AddComponent<SimpleChibiAnimator>();
        animator.visual = r.visual;
        animator.head = r.head;
        animator.body = r.body;
        animator.leftArm = r.leftArm;
        animator.rightArm = r.rightArm;
        animator.leftLeg = r.leftLeg;
        animator.rightLeg = r.rightLeg;

        string path = $"{PrefabFolder}/{r.root.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(r.root.gameObject, path, out bool success);
        if (!success) Debug.LogError($"Chibi Builder: không lưu được {path}");

        Object.DestroyImmediate(r.root.gameObject);
        return success ? 1 : 0;
    }

    /// <summary>Đo theo đỉnh mesh (chính xác cả khi khối bị xoay), rồi co về đúng 1.6m, chân chạm y = 0.</summary>
    private static void NormalizeHeight(Rig r)
    {
        float min = float.MaxValue;
        float max = float.MinValue;

        foreach (MeshFilter filter in r.model.GetComponentsInChildren<MeshFilter>())
        {
            foreach (Vector3 vertex in filter.sharedMesh.vertices)
            {
                float y = filter.transform.TransformPoint(vertex).y;
                min = Mathf.Min(min, y);
                max = Mathf.Max(max, y);
            }
        }

        float scale = TargetHeight / (max - min);
        r.model.localScale = Vector3.one * scale;
        r.model.localPosition = V(0f, -min * scale, 0f);
    }

    // ───────────────────── Tiện ích ─────────────────────

    private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    private static Transform Group(string name, Transform parent, Vector3 position)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = position;
        return t;
    }

    /// <param name="position">Toạ độ trong không gian nhân vật (gốc ở chân).</param>
    private static void Part(PrimitiveType type, string name, Transform parent, Vector3 position,
        Vector3 scale, Material material, Vector3 euler = default)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());

        Transform t = go.transform;
        t.SetParent(parent, false);
        t.position = position;
        t.rotation = Quaternion.Euler(euler);
        t.localScale = scale;

        go.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Material Mat(string name, string hex)
    {
        if (Materials.TryGetValue(name, out Material cached)) return cached;

        string path = $"{MaterialFolder}/M_Chibi_{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(litShader);
            AssetDatabase.CreateAsset(material, path);
        }

        ColorUtility.TryParseHtmlString(hex, out Color color);
        material.shader = litShader;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(material);

        Materials[name] = material;
        return material;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}