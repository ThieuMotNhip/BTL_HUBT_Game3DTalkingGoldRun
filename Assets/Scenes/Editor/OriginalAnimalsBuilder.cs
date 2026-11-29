// Đặt file tại: Assets/Editor/OriginalAnimalsBuilder.cs
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class OriginalAnimalsBuilder
{
    private const string MaterialFolder = "Assets/RunnerGame/Materials/Characters";
    private const string PrefabFolder = "Assets/RunnerGame/Prefabs/Characters";
    private const string ShaderName = "Universal Render Pipeline/Lit";
    private const float TargetHeight = 1.6f;

    // Kích thước đầu (bán trục) và tâm đầu so với khớp cổ
    private const float HeadRadiusX = 0.35f;
    private const float HeadRadiusY = 0.31f;
    private const float HeadRadiusZ = 0.31f;
    private const float HeadCenterY = 0.31f;

    private const int Left = -1;
    private const int Right = 1;

    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static Shader litShader;

    private class Rig
    {
        public GameObject Root;
        public Transform Head, Body, LeftArm, RightArm, LeftLeg, RightLeg;
    }

    // =====================================================================
    // MENU
    // =====================================================================
    [MenuItem("Tools/Build Original Game Characters")]
    public static void BuildAll()
    {
        litShader = Shader.Find(ShaderName);
        if (litShader == null)
        {
            EditorUtility.DisplayDialog("Thiếu URP",
                "Không tìm thấy shader '" + ShaderName + "'. Hãy cài và kích hoạt Universal Render Pipeline.", "OK");
            return;
        }

        EnsureFolder(MaterialFolder);
        EnsureFolder(PrefabFolder);
        Materials.Clear();

        int saved = 0;
        saved += SavePrefab(BuildFrogExplorer());
        saved += SavePrefab(BuildRabbitGardener());
        saved += SavePrefab(BuildBearBaker());
        saved += SavePrefab(BuildPenguinPilot());
        saved += SavePrefab(BuildBoarWarden());

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[OriginalAnimalsBuilder] Đã tạo " + saved + "/5 prefab tại " + PrefabFolder);
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Object>(PrefabFolder));
    }

    // =====================================================================
    // 1. ẾCH THÁM HIỂM
    // =====================================================================
    private static Rig BuildFrogExplorer()
    {
        Material skin = Mat("Frog_Skin", "#6CBF4B");
        Material belly = Mat("Frog_Belly", "#D8EFA0");
        Material coat = Mat("Frog_Raincoat", "#F2C230", 0.45f);
        Material pants = Mat("Frog_Pants", "#7A5230");
        Material boots = Mat("Frog_Boots", "#3F5E3A", 0.4f);
        Material scarf = Mat("Frog_Neckerchief", "#E8632C");
        Material pack = Mat("Frog_Backpack", "#A8743F");
        Material roll = Mat("Frog_Bedroll", "#4A8FA8");
        Material white = Mat("Common_White", "#FFFFFF");
        Material dark = Mat("Common_Dark", "#1E1A1A", 0.6f);
        Material blush = Mat("Common_Blush", "#F28C8C");

        Rig rig = CreateBaseRig("FrogExplorer", skin, coat, pants, boots, skin);
        Transform head = rig.Head;
        Transform body = rig.Body;

        // Mắt lồi trên đỉnh đầu
        foreach (int side in new[] { Left, Right })
        {
            Sphere(head, "EyeBump", new Vector3(side * 0.17f, 0.56f, 0.07f), new Vector3(0.23f, 0.23f, 0.21f), skin);
            Sphere(head, "EyeWhite", new Vector3(side * 0.17f, 0.57f, 0.155f), new Vector3(0.16f, 0.17f, 0.08f), white);
            Sphere(head, "Pupil", new Vector3(side * 0.16f, 0.565f, 0.195f), new Vector3(0.075f, 0.095f, 0.035f), dark);
            Sphere(head, "Glint", new Vector3(side * 0.16f + 0.015f, 0.59f, 0.215f), Vector3.one * 0.025f, white);
            Sphere(head, "Cheek", Face(side * 0.22f, -0.07f, -0.008f), new Vector3(0.09f, 0.055f, 0.035f), blush);
            Sphere(head, "Nostril", Face(side * 0.04f, 0.04f, 0f), Vector3.one * 0.022f, dark);
        }
        Smile(head, dark, 0.15f, -0.09f, 0.045f);

        // Áo mưa: nút áo, bụng, khăn quàng
        Sphere(head, "Chin", Face(0f, -0.19f, -0.04f), new Vector3(0.30f, 0.13f, 0.10f), belly);
        Cylinder(body, "Neckerchief", new Vector3(0f, 0.40f, 0f), new Vector3(0.38f, 0.06f, 0.34f), scarf);
        Cube(body, "ScarfKnot", new Vector3(0f, 0.34f, 0.17f), new Vector3(0.09f, 0.09f, 0.04f), scarf, new Vector3(0f, 0f, 45f));
        for (int i = 0; i < 3; i++)
        {
            Sphere(body, "Button", new Vector3(0f, 0.27f - i * 0.07f, 0.158f), Vector3.one * 0.04f, boots);
        }

        // Ba lô và túi ngủ cuộn
        Cube(body, "Backpack", new Vector3(0f, 0.22f, -0.22f), new Vector3(0.32f, 0.30f, 0.16f), pack);
        Cylinder(body, "Bedroll", new Vector3(0f, 0.41f, -0.23f), new Vector3(0.13f, 0.40f, 0.13f), roll, new Vector3(0f, 0f, 90f));
        Cube(body, "PackPocket", new Vector3(0f, 0.16f, -0.31f), new Vector3(0.20f, 0.12f, 0.04f), pants);

        return rig;
    }

    // =====================================================================
    // 2. THỎ LÀM VƯỜN
    // =====================================================================
    private static Rig BuildRabbitGardener()
    {
        Material fur = Mat("Rabbit_Fur", "#F3E3C8");
        Material inner = Mat("Rabbit_InnerEar", "#E8A0A8");
        Material shirt = Mat("Rabbit_Shirt", "#A8DCC0");
        Material overalls = Mat("Rabbit_Overalls", "#7B5BA6");
        Material shoes = Mat("Rabbit_Shoes", "#8C4F3A", 0.4f);
        Material carrot = Mat("Rabbit_Carrot", "#F28127");
        Material leaf = Mat("Rabbit_Leaf", "#4E9E3A");
        Material flower = Mat("Rabbit_Flower", "#FF7FB0");
        Material yellow = Mat("Rabbit_FlowerCenter", "#FFD84A");
        Material white = Mat("Common_White", "#FFFFFF");
        Material dark = Mat("Common_Dark", "#1E1A1A", 0.6f);
        Material blush = Mat("Common_Blush", "#F28C8C");

        Rig rig = CreateBaseRig("RabbitGardener", fur, shirt, overalls, shoes, fur);
        Transform head = rig.Head;
        Transform body = rig.Body;

        // Tai dài
        foreach (int side in new[] { Left, Right })
        {
            Vector3 tilt = new Vector3(0f, 0f, -side * 12f);
            Capsule(head, "Ear", new Vector3(side * 0.15f, 0.68f, -0.02f), new Vector3(0.13f, 0.38f, 0.08f), fur, tilt);
            Capsule(head, "InnerEar", new Vector3(side * 0.15f, 0.69f, 0.018f), new Vector3(0.065f, 0.28f, 0.025f), inner, tilt);
            Sphere(head, "Cheek", Face(side * 0.23f, -0.07f, -0.008f), new Vector3(0.08f, 0.05f, 0.035f), blush);
        }
        AddEyes(head, 0.13f, 0.02f, dark, white);

        // Mõm, mũi, răng cửa
        Sphere(head, "Muzzle", Face(0f, -0.09f, -0.01f), new Vector3(0.22f, 0.14f, 0.11f), white);
        Sphere(head, "Nose", new Vector3(0f, 0.255f, 0.35f), new Vector3(0.07f, 0.045f, 0.035f), inner);
        Cube(head, "ToothLeft", new Vector3(-0.022f, 0.165f, 0.335f), new Vector3(0.038f, 0.055f, 0.02f), white);
        Cube(head, "ToothRight", new Vector3(0.022f, 0.165f, 0.335f), new Vector3(0.038f, 0.055f, 0.02f), white);

        // Hoa cài tai
        Vector3 flowerCenter = new Vector3(0.18f, 0.58f, 0.035f);
        for (int i = 0; i < 5; i++)
        {
            float angle = i * 72f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.05f;
            Sphere(head, "Petal", flowerCenter + offset, new Vector3(0.065f, 0.065f, 0.035f), flower);
        }
        Sphere(head, "FlowerCenter", flowerCenter + new Vector3(0f, 0f, 0.022f), Vector3.one * 0.045f, yellow);

        // Yếm làm vườn
        Cube(body, "Bib", new Vector3(0f, 0.18f, 0.15f), new Vector3(0.25f, 0.22f, 0.05f), overalls);
        Cube(body, "BibPocket", new Vector3(0f, 0.15f, 0.178f), new Vector3(0.13f, 0.08f, 0.015f), shirt);
        foreach (int side in new[] { Left, Right })
        {
            Cube(body, "Strap", new Vector3(side * 0.10f, 0.34f, 0.155f), new Vector3(0.05f, 0.18f, 0.035f), overalls);
            Sphere(body, "StrapButton", new Vector3(side * 0.10f, 0.28f, 0.18f), Vector3.one * 0.04f, yellow);
        }

        // Đuôi bông và củ cà rốt đeo chéo sau lưng
        Sphere(body, "Tail", new Vector3(0f, 0.04f, -0.18f), Vector3.one * 0.14f, white);
        Capsule(body, "Carrot", new Vector3(0.02f, 0.26f, -0.20f), new Vector3(0.12f, 0.36f, 0.11f), carrot, new Vector3(0f, 0f, -35f));
        for (int i = -1; i <= 1; i++)
        {
            Capsule(body, "CarrotLeaf", new Vector3(0.14f + i * 0.035f, 0.45f, -0.21f), new Vector3(0.04f, 0.14f, 0.04f), leaf,
                new Vector3(0f, 0f, -35f - i * 25f));
        }

        return rig;
    }

    // =====================================================================
    // 3. GẤU MẬT ONG LÀM BÁNH
    // =====================================================================
    private static Rig BuildBearBaker()
    {
        Material fur = Mat("Bear_Fur", "#D99A45");
        Material muzzle = Mat("Bear_Muzzle", "#F6DDB0");
        Material shirt = Mat("Bear_Shirt", "#2F8F8B");
        Material pants = Mat("Bear_Pants", "#5A3A2E");
        Material shoes = Mat("Bear_Shoes", "#33272A", 0.4f);
        Material apron = Mat("Bear_Apron", "#FFF4E6");
        Material trim = Mat("Bear_ApronTrim", "#E4575C");
        Material bread = Mat("Bear_Bread", "#C97B2D", 0.35f);
        Material white = Mat("Common_White", "#FFFFFF");
        Material dark = Mat("Common_Dark", "#1E1A1A", 0.6f);
        Material blush = Mat("Common_Blush", "#F28C8C");

        Rig rig = CreateBaseRig("BearBaker", fur, shirt, pants, shoes, fur);
        Transform head = rig.Head;
        Transform body = rig.Body;

        foreach (int side in new[] { Left, Right })
        {
            Sphere(head, "Ear", new Vector3(side * 0.27f, 0.55f, 0f), new Vector3(0.20f, 0.20f, 0.10f), fur);
            Sphere(head, "InnerEar", new Vector3(side * 0.27f, 0.55f, 0.045f), new Vector3(0.11f, 0.11f, 0.04f), muzzle);
            Sphere(head, "Cheek", Face(side * 0.23f, -0.07f, -0.008f), new Vector3(0.08f, 0.05f, 0.035f), blush);
        }
        AddEyes(head, 0.13f, 0.03f, dark, white);

        Sphere(head, "Muzzle", Face(0f, -0.09f, 0f), new Vector3(0.26f, 0.18f, 0.14f), muzzle);
        Sphere(head, "Nose", new Vector3(0f, 0.25f, 0.36f), new Vector3(0.09f, 0.065f, 0.05f), dark);
        Cube(head, "Mouth", new Vector3(0f, 0.185f, 0.364f), new Vector3(0.07f, 0.015f, 0.015f), dark);

        // Mũ đầu bếp
        Cylinder(head, "HatBand", new Vector3(0f, 0.63f, -0.02f), new Vector3(0.30f, 0.12f, 0.30f), apron);
        Sphere(head, "HatPuffCenter", new Vector3(0f, 0.74f, -0.02f), new Vector3(0.26f, 0.20f, 0.26f), white);
        Sphere(head, "HatPuffLeft", new Vector3(-0.11f, 0.72f, -0.02f), new Vector3(0.20f, 0.17f, 0.22f), white);
        Sphere(head, "HatPuffRight", new Vector3(0.11f, 0.72f, -0.02f), new Vector3(0.20f, 0.17f, 0.22f), white);

        // Tạp dề
        Cube(body, "Apron", new Vector3(0f, 0.12f, 0.162f), new Vector3(0.28f, 0.30f, 0.04f), apron);
        Cube(body, "ApronPocket", new Vector3(0f, 0.07f, 0.188f), new Vector3(0.15f, 0.08f, 0.015f), trim);
        Cylinder(body, "ApronBelt", new Vector3(0f, 0.20f, 0f), new Vector3(0.415f, 0.035f, 0.335f), trim);
        Cube(body, "NeckStrap", new Vector3(0f, 0.34f, 0.155f), new Vector3(0.05f, 0.16f, 0.025f), trim);

        // Giỏ bánh mì sau lưng
        Cylinder(body, "Basket", new Vector3(0f, 0.16f, -0.24f), new Vector3(0.24f, 0.24f, 0.18f), pants);
        for (int i = -1; i <= 1; i++)
        {
            Capsule(body, "Baguette", new Vector3(i * 0.065f, 0.34f, -0.24f), new Vector3(0.07f, 0.28f, 0.07f), bread,
                new Vector3(0f, 0f, -i * 15f));
        }
        Sphere(body, "Tail", new Vector3(0f, -0.01f, -0.16f), Vector3.one * 0.11f, fur);

        return rig;
    }

    // =====================================================================
    // 4. CHIM CÁNH CỤT PHI CÔNG
    // =====================================================================
    private static Rig BuildPenguinPilot()
    {
        Material feather = Mat("Penguin_Feather", "#263447", 0.35f);
        Material belly = Mat("Penguin_Belly", "#F7F7F2");
        Material orange = Mat("Penguin_Orange", "#F29A2E", 0.35f);
        Material leather = Mat("Penguin_Leather", "#8B5A2B", 0.4f);
        Material scarf = Mat("Penguin_Scarf", "#D9363E");
        Material metal = Mat("Penguin_Metal", "#B8C0C8", 0.7f, 0.8f);
        Material white = Mat("Common_White", "#FFFFFF");
        Material dark = Mat("Common_Dark", "#1E1A1A", 0.6f);
        Material blush = Mat("Common_Blush", "#F28C8C");

        Rig rig = CreateBaseRig("PenguinPilot", feather, feather, feather, orange, feather);
        Transform head = rig.Head;
        Transform body = rig.Body;

        foreach (int side in new[] { Left, Right })
        {
            Sphere(head, "FacePatch", Face(side * 0.10f, 0f, -0.035f), new Vector3(0.26f, 0.30f, 0.12f), belly);
            Sphere(head, "Cheek", Face(side * 0.20f, -0.08f, 0.04f), new Vector3(0.075f, 0.045f, 0.03f), blush);
        }
        AddEyes(head, 0.11f, 0.03f, dark, white, 0.03f);
        Sphere(head, "Beak", new Vector3(0f, 0.23f, 0.33f), new Vector3(0.16f, 0.08f, 0.16f), orange);

        // Mũ phi công bằng da có che tai
        Sphere(head, "Cap", new Vector3(0f, 0.47f, -0.03f), new Vector3(0.72f, 0.40f, 0.64f), leather);
        foreach (int side in new[] { Left, Right })
        {
            Sphere(head, "EarFlap", new Vector3(side * 0.34f, 0.30f, -0.01f), new Vector3(0.09f, 0.26f, 0.20f), leather);
            Sphere(head, "FlapStud", new Vector3(side * 0.385f, 0.30f, -0.01f), Vector3.one * 0.05f, metal);
        }
        Capsule(head, "CapSeam", new Vector3(0f, 0.665f, -0.03f), new Vector3(0.04f, 0.30f, 0.03f), scarf, new Vector3(90f, 0f, 0f));

        // Bụng trắng và khăn bay
        Sphere(body, "Belly", new Vector3(0f, 0.18f, 0.12f), new Vector3(0.30f, 0.38f, 0.12f), belly);
        Cylinder(body, "ScarfRing", new Vector3(0f, 0.40f, 0f), new Vector3(0.40f, 0.07f, 0.36f), scarf);
        Cube(body, "ScarfTail", new Vector3(0.12f, 0.34f, -0.23f), new Vector3(0.11f, 0.05f, 0.24f), scarf, new Vector3(20f, -20f, 0f));

        // Ba lô cánh quạt
        Cube(body, "EngineBox", new Vector3(0f, 0.18f, -0.20f), new Vector3(0.22f, 0.22f, 0.12f), leather);
        Cylinder(body, "PropellerHub", new Vector3(0f, 0.18f, -0.29f), new Vector3(0.07f, 0.07f, 0.07f), metal, new Vector3(90f, 0f, 0f));
        Capsule(body, "BladeA", new Vector3(0f, 0.18f, -0.32f), new Vector3(0.055f, 0.34f, 0.02f), metal, new Vector3(0f, 0f, 45f));
        Capsule(body, "BladeB", new Vector3(0f, 0.18f, -0.325f), new Vector3(0.055f, 0.34f, 0.02f), metal, new Vector3(0f, 0f, -45f));

        // Chóp cánh
        Sphere(rig.LeftArm, "WingTip", new Vector3(-0.065f, -0.32f, 0f), new Vector3(0.09f, 0.18f, 0.12f), feather);
        Sphere(rig.RightArm, "WingTip", new Vector3(0.065f, -0.32f, 0f), new Vector3(0.09f, 0.18f, 0.12f), feather);

        return rig;
    }

    // =====================================================================
    // 5. HEO RỪNG KIỂM LÂM (nhân vật rượt đuổi)
    // =====================================================================
    private static Rig BuildBoarWarden()
    {
        Material fur = Mat("Boar_Fur", "#8A5A3C");
        Material mane = Mat("Boar_Mane", "#4F3022");
        Material snout = Mat("Boar_Snout", "#D49780");
        Material ivory = Mat("Boar_Tusk", "#FFF3D1", 0.5f);
        Material shirt = Mat("Boar_Shirt", "#D8C38F");
        Material vest = Mat("Boar_Vest", "#6B7F3A");
        Material pants = Mat("Boar_Pants", "#4E4636");
        Material boots = Mat("Boar_Boots", "#2F251F", 0.4f);
        Material cap = Mat("Boar_Cap", "#E8742C");
        Material gold = Mat("Boar_Brass", "#E3B23C", 0.7f, 0.7f);
        Material white = Mat("Common_White", "#FFFFFF");
        Material dark = Mat("Common_Dark", "#1E1A1A", 0.6f);

        Rig rig = CreateBaseRig("BoarWarden", fur, shirt, pants, boots, mane);
        Transform head = rig.Head;
        Transform body = rig.Body;

        AddEyes(head, 0.13f, 0.06f, dark, white);
        foreach (int side in new[] { Left, Right })
        {
            Cube(head, "Brow", Face(side * 0.13f, 0.14f, 0.012f), new Vector3(0.12f, 0.03f, 0.03f), mane,
                new Vector3(0f, side * 20f, side * 18f));
            Vector3 earTilt = new Vector3(0f, 0f, -side * 40f);
            Sphere(head, "Ear", new Vector3(side * 0.30f, 0.54f, -0.02f), new Vector3(0.15f, 0.26f, 0.08f), fur, earTilt);
            Sphere(head, "InnerEar", new Vector3(side * 0.30f, 0.54f, 0.018f), new Vector3(0.08f, 0.16f, 0.03f), snout, earTilt);
            Capsule(head, "Tusk", new Vector3(side * 0.13f, 0.20f, 0.28f), new Vector3(0.045f, 0.14f, 0.045f), ivory,
                new Vector3(15f, 0f, -side * 25f));
        }

        // Mõm tròn
        Cylinder(head, "Snout", new Vector3(0f, 0.22f, 0.31f), new Vector3(0.22f, 0.14f, 0.16f), snout, new Vector3(90f, 0f, 0f));
        foreach (int side in new[] { Left, Right })
        {
            Sphere(head, "Nostril", new Vector3(side * 0.045f, 0.22f, 0.382f), new Vector3(0.04f, 0.055f, 0.015f), dark);
        }

        // Mũ lưỡi trai và bờm sau gáy
        Sphere(head, "CapDome", new Vector3(0f, 0.57f, -0.01f), new Vector3(0.50f, 0.24f, 0.48f), cap);
        Cube(head, "CapBrim", new Vector3(0f, 0.545f, 0.26f), new Vector3(0.32f, 0.035f, 0.18f), cap, new Vector3(-8f, 0f, 0f));
        Sphere(head, "CapBadge", new Vector3(0f, 0.61f, 0.215f), new Vector3(0.08f, 0.08f, 0.04f), gold);
        for (int i = 0; i < 3; i++)
        {
            Sphere(head, "Mane", new Vector3(0f, 0.43f - i * 0.11f, -0.28f + i * 0.005f), new Vector3(0.10f, 0.16f, 0.12f), mane);
        }

        // Áo gi-lê, thắt lưng, còi, đèn lồng
        foreach (int side in new[] { Left, Right })
        {
            Cube(body, "VestFront", new Vector3(side * 0.11f, 0.23f, 0.145f), new Vector3(0.13f, 0.28f, 0.06f), vest);
        }
        Cube(body, "VestBack", new Vector3(0f, 0.23f, -0.145f), new Vector3(0.33f, 0.30f, 0.06f), vest);
        Cylinder(body, "Belt", new Vector3(0f, 0.09f, 0f), new Vector3(0.43f, 0.05f, 0.35f), boots);
        Cube(body, "Buckle", new Vector3(0f, 0.09f, 0.175f), new Vector3(0.08f, 0.06f, 0.02f), gold);
        Cylinder(body, "Whistle", new Vector3(0f, 0.27f, 0.175f), new Vector3(0.05f, 0.08f, 0.05f), gold, new Vector3(0f, 0f, 90f));
        Cube(body, "LanternFrame", new Vector3(0.13f, 0.06f, -0.20f), new Vector3(0.11f, 0.14f, 0.09f), boots);
        Sphere(body, "LanternGlass", new Vector3(0.13f, 0.06f, -0.245f), new Vector3(0.08f, 0.10f, 0.04f), gold);

        return rig;
    }

    // =====================================================================
    // KHUNG XƯƠNG CHIBI DÙNG CHUNG
    // =====================================================================
    private static Rig CreateBaseRig(string name, Material skin, Material shirt, Material pants,
        Material shoes, Material hands)
    {
        Rig rig = new Rig();
        rig.Root = new GameObject(name);
        Transform root = rig.Root.transform;

        // Pivot: cổ, hông, vai, khớp háng (mặt nhân vật hướng +Z)
        rig.Body = Joint(root, "Body", new Vector3(0f, 0.42f, 0f));
        rig.Head = Joint(root, "Head", new Vector3(0f, 0.82f, 0f));
        rig.LeftArm = Joint(root, "LeftArm", new Vector3(-0.23f, 0.74f, 0f));
        rig.RightArm = Joint(root, "RightArm", new Vector3(0.23f, 0.74f, 0f));
        rig.LeftLeg = Joint(root, "LeftLeg", new Vector3(-0.11f, 0.42f, 0f));
        rig.RightLeg = Joint(root, "RightLeg", new Vector3(0.11f, 0.42f, 0f));

        Sphere(rig.Head, "Skull", new Vector3(0f, HeadCenterY, 0f),
            new Vector3(HeadRadiusX * 2f, HeadRadiusY * 2f, HeadRadiusZ * 2f), skin);

        Capsule(rig.Body, "Torso", new Vector3(0f, 0.22f, 0f), new Vector3(0.40f, 0.48f, 0.32f), shirt);
        Sphere(rig.Body, "Hips", new Vector3(0f, 0.06f, 0f), new Vector3(0.41f, 0.22f, 0.33f), pants);

        BuildArm(rig.LeftArm, Left, shirt, hands);
        BuildArm(rig.RightArm, Right, shirt, hands);
        BuildLeg(rig.LeftLeg, pants, shoes);
        BuildLeg(rig.RightLeg, pants, shoes);

        return rig;
    }

    private static void BuildArm(Transform joint, int side, Material sleeve, Material hand)
    {
        Quaternion spread = Quaternion.Euler(0f, 0f, side * 12f);
        Vector3 angles = spread.eulerAngles;

        Capsule(joint, "ArmMesh", spread * new Vector3(0f, -0.14f, 0f), new Vector3(0.13f, 0.34f, 0.13f), sleeve, angles);
        Sphere(joint, "Hand", spread * new Vector3(0f, -0.31f, 0f), Vector3.one * 0.13f, hand);
    }

    private static void BuildLeg(Transform joint, Material pants, Material shoes)
    {
        Capsule(joint, "LegMesh", new Vector3(0f, -0.17f, 0f), new Vector3(0.16f, 0.34f, 0.16f), pants);
        Sphere(joint, "Foot", new Vector3(0f, -0.36f, 0.04f), new Vector3(0.18f, 0.12f, 0.26f), shoes);
    }

    // =====================================================================
    // CHI TIẾT KHUÔN MẶT
    // =====================================================================
    /// Trả về điểm trên mặt trước của đầu. y tính từ tâm đầu, push đẩy ra trước.
    private static Vector3 Face(float x, float y, float push)
    {
        float nx = x / HeadRadiusX;
        float ny = y / HeadRadiusY;
        float z = HeadRadiusZ * Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
        return new Vector3(x, HeadCenterY + y, z + push);
    }

    private static void AddEyes(Transform head, float spacing, float y, Material pupil, Material glint,
        float push = 0f)
    {
        foreach (int side in new[] { Left, Right })
        {
            Vector3 p = Face(side * spacing, y, push);
            Sphere(head, "Eye", p, new Vector3(0.09f, 0.115f, 0.05f), pupil);
            Sphere(head, "Glint", p + new Vector3(0.016f, 0.025f, 0.025f), Vector3.one * 0.028f, glint);
        }
    }

    private static void Smile(Transform head, Material mat, float halfWidth, float y, float curve)
    {
        const int segments = 13;
        for (int i = 0; i < segments; i++)
        {
            float t = Mathf.Lerp(-1f, 1f, i / (segments - 1f));
            Vector3 p = Face(t * halfWidth, y + curve * t * t, 0.002f);
            Sphere(head, "Mouth", p, Vector3.one * 0.028f, mat);
        }
    }

    // =====================================================================
    // KHỐI HÌNH HỌC
    // size = kích thước thật theo mét (rộng, cao, sâu) trước khi xoay
    // =====================================================================
    private static Transform Joint(Transform parent, string name, Vector3 localPosition)
    {
        Transform joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.localPosition = localPosition;
        return joint;
    }

    private static void Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
        Vector3 euler = default)
    {
        Part(PrimitiveType.Sphere, parent, name, pos, size, mat, euler);
    }

    private static void Cube(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
        Vector3 euler = default)
    {
        Part(PrimitiveType.Cube, parent, name, pos, size, mat, euler);
    }

    private static void Capsule(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
        Vector3 euler = default)
    {
        // Capsule mặc định của Unity cao 2 đơn vị
        Part(PrimitiveType.Capsule, parent, name, pos, new Vector3(size.x, size.y * 0.5f, size.z), mat, euler);
    }

    private static void Cylinder(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
        Vector3 euler = default)
    {
        // Cylinder mặc định của Unity cao 2 đơn vị
        Part(PrimitiveType.Cylinder, parent, name, pos, new Vector3(size.x, size.y * 0.5f, size.z), mat, euler);
    }

    private static void Part(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale,
        Material mat, Vector3 euler)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;

        Collider collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);

        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // =====================================================================
    // CHUẨN HÓA CHIỀU CAO VÀ LƯU ASSET
    // =====================================================================
    /// Co giãn để cao đúng TargetHeight, chân chạm y = 0. Các khớp vẫn giữ scale (1,1,1).
    private static void NormalizeHeight(Transform root)
    {
        float minY = float.MaxValue;
        float maxY = float.MinValue;

        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
        {
            Matrix4x4 matrix = filter.transform.localToWorldMatrix;
            foreach (Vector3 vertex in filter.sharedMesh.vertices)
            {
                float y = matrix.MultiplyPoint3x4(vertex).y;
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
            }
        }

        float factor = TargetHeight / (maxY - minY);

        foreach (Transform child in root.GetComponentsInChildren<Transform>())
        {
            if (child == root) continue;
            child.localPosition *= factor;
            if (child.GetComponent<MeshFilter>() != null) child.localScale *= factor;
        }

        foreach (Transform joint in root)
        {
            joint.localPosition += Vector3.down * (minY * factor);
        }
    }

    private static int SavePrefab(Rig rig)
    {
        string path = PrefabFolder + "/" + rig.Root.name + ".prefab";
        try
        {
            NormalizeHeight(rig.Root.transform);
            PrefabUtility.SaveAsPrefabAsset(rig.Root, path, out bool success);
            if (!success) Debug.LogError("[OriginalAnimalsBuilder] Không lưu được " + path);
            return success ? 1 : 0;
        }
        finally
        {
            Object.DestroyImmediate(rig.Root);
        }
    }

    private static Material Mat(string name, string hex, float smoothness = 0.2f, float metallic = 0f)
    {
        if (Materials.TryGetValue(name, out Material cached)) return cached;

        if (!ColorUtility.TryParseHtmlString(hex, out Color color))
        {
            Debug.LogWarning("[OriginalAnimalsBuilder] Mã màu không hợp lệ: " + hex);
            color = Color.magenta;
        }

        string path = MaterialFolder + "/M_" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(litShader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = litShader;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(material);

        Materials[name] = material;
        return material;
    }

    private static void EnsureFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string current = parts[0]; // "Assets"
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }
}