using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Build 5 Game Characters
/// Tạo vật liệu URP/Lit và 5 prefab chibi (cao 1.6m, gốc ở bàn chân, mặt hướng +Z).
/// Cấu trúc: Root (SimpleChibiAnimator) > Rig > Head, Body, LeftArm, RightArm, LeftLeg, RightLeg
/// </summary>
public static class GameCharactersBuilder
{
    private const string RootFolder = "Assets/RunnerGame";
    private const string MaterialFolder = RootFolder + "/Materials/Characters";
    private const string PrefabFolder = RootFolder + "/Prefabs/Characters";
    private const string MeshFolder = RootFolder + "/Meshes/Characters";

    private const float TargetHeight = 1.6f;

    // Vị trí khớp (không gian nhân vật, trước khi scale)
    private const float NeckY = 0.84f;
    private const float HipY = 0.45f;
    private const float ShoulderX = 0.23f;
    private const float ShoulderY = 0.74f;
    private const float HipX = 0.11f;
    private const float ArmSpread = 14f;

    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static Shader litShader;
    private static Mesh coneMesh;

    private class Chibi
    {
        public GameObject root;
        public Transform rig, head, body, leftArm, rightArm, leftLeg, rightLeg;
        public Vector3 headCenter = new Vector3(0f, 1.15f, 0f);
        public Vector3 headRadii = new Vector3(0.38f, 0.34f, 0.35f);

        public Transform Arm(int side) => side < 0 ? leftArm : rightArm;
        public Transform Leg(int side) => side < 0 ? leftLeg : rightLeg;
    }

    private delegate void CharacterRecipe(Chibi c);

    [MenuItem("Tools/Build 5 Game Characters")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Build Characters", "Hãy thoát Play Mode trước.", "OK");
            return;
        }

        litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            EditorUtility.DisplayDialog("Build Characters",
                "Không tìm thấy shader 'Universal Render Pipeline/Lit'. Hãy kiểm tra package URP.", "OK");
            return;
        }

        Materials.Clear();
        EnsureFolder(MaterialFolder);
        EnsureFolder(PrefabFolder);
        EnsureFolder(MeshFolder);
        coneMesh = LoadOrCreateConeMesh();

        int count = 0;
        count += Build("CrowThief", BuildCrowThief);
        count += Build("BunnyMechanic", BuildBunnyMechanic);
        count += Build("FrogRanger", BuildFrogRanger);
        count += Build("RobotScout", BuildRobotScout);
        count += Build("AxolotlDiver", BuildAxolotlDiver);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[GameCharactersBuilder] Đã tạo {count}/5 prefab tại {PrefabFolder}");
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Object>(PrefabFolder));
    }

    // ═════════════════════ 1. QUẠ TRỘM ═════════════════════
    private static void BuildCrowThief(Chibi c)
    {
        Material feather = Mat("Crow_Feather", "#3A2F66", 0.35f);
        Material featherDark = Mat("Crow_FeatherDark", "#261E47", 0.35f);
        Material vest = Mat("Crow_Vest", "#7A2E45");
        Material pants = Mat("Crow_Pants", "#2F3138");
        Material orange = Mat("Crow_Beak", "#F6A021", 0.45f);
        Material scarf = Mat("Crow_Scarf", "#E4572E");
        Material sack = Mat("Crow_Sack", "#B8925A", 0.1f);
        Material gold = Mat("Common_Gold", "#FFC933", 0.7f, 0.8f);
        Material white = Mat("Common_White", "#FAFAF5", 0.4f);
        Material amber = Mat("Crow_Eye", "#C96A00", 0.6f);
        Material black = Mat("Common_Black", "#121216", 0.6f);

        AddTorso(c, vest, pants);
        AddArms(c, feather, featherDark);
        AddLegs(c, pants, orange, new Vector3(0.21f, 0.11f, 0.30f));

        foreach (int s in new[] { -1, 1 })
        {
            Vector3 wing = ArmPoint(s, 0.19f) + new Vector3(s * 0.025f, 0f, -0.01f);
            Part(c.Arm(s), "Wing", PrimitiveType.Sphere, wing,
                new Vector3(0.10f, 0.36f, 0.21f), featherDark, new Vector3(0f, 0f, s * ArmSpread));
        }

        Part(c.head, "Skull", PrimitiveType.Sphere, c.headCenter, c.headRadii * 2f, feather);
        AddEyes(c, 0.15f, 0.05f, 1f, white, amber, black);

        foreach (int s in new[] { -1, 1 })
        {
            Decal(c, "Brow", PrimitiveType.Cube, s * 0.15f, 0.18f, 0.02f,
                new Vector3(0.17f, 0.035f, 0.03f), black, s * 18f);
        }

        Cone(c.head, "Beak", new Vector3(0f, 1.07f, 0.42f),
            new Vector3(0.21f, 0.22f, 0.13f), orange, new Vector3(90f, 0f, 0f));

        Cone(c.head, "CrestMid", new Vector3(0f, 1.53f, -0.03f),
            new Vector3(0.11f, 0.20f, 0.08f), featherDark, new Vector3(-25f, 0f, 0f));
        foreach (int s in new[] { -1, 1 })
        {
            Cone(c.head, "CrestSide", new Vector3(s * 0.08f, 1.49f, -0.03f),
                new Vector3(0.09f, 0.16f, 0.07f), featherDark, new Vector3(-20f, 0f, -s * 28f));
        }

        Part(c.body, "Scarf", PrimitiveType.Cylinder, new Vector3(0f, 0.84f, 0f),
            new Vector3(0.43f, 0.04f, 0.38f), scarf);
        Part(c.body, "ScarfTail", PrimitiveType.Cube, new Vector3(-0.09f, 0.74f, 0.19f),
            new Vector3(0.09f, 0.18f, 0.03f), scarf, new Vector3(0f, 0f, -12f));

        Cone(c.body, "TailFeather", new Vector3(0f, 0.43f, -0.26f),
            new Vector3(0.24f, 0.30f, 0.07f), featherDark, new Vector3(-115f, 0f, 0f));

        // Túi chiến lợi phẩm sau lưng
        Part(c.body, "LootSack", PrimitiveType.Sphere, new Vector3(0.10f, 0.66f, -0.28f),
            new Vector3(0.36f, 0.37f, 0.28f), sack);
        Cone(c.body, "SackKnot", new Vector3(0.18f, 0.86f, -0.28f),
            new Vector3(0.14f, 0.12f, 0.12f), sack, new Vector3(180f, 0f, -25f));
        Part(c.body, "SackCoin", PrimitiveType.Cylinder, new Vector3(0.10f, 0.66f, -0.423f),
            new Vector3(0.14f, 0.008f, 0.14f), gold, new Vector3(90f, 0f, 0f));
    }

    // ═════════════════════ 2. THỎ THỢ MÁY ═════════════════════
    private static void BuildBunnyMechanic(Chibi c)
    {
        Material fur = Mat("Bunny_Fur", "#F3E6D3", 0.1f);
        Material pink = Mat("Bunny_Pink", "#F29BB0");
        Material overalls = Mat("Bunny_Overalls", "#E8812B");
        Material shirt = Mat("Bunny_Shirt", "#6FCBB4");
        Material boot = Mat("Bunny_Boot", "#6B4226", 0.4f);
        Material steel = Mat("Common_Steel", "#AEB8C2", 0.65f, 0.85f);
        Material gold = Mat("Common_Gold", "#FFC933", 0.7f, 0.8f);
        Material white = Mat("Common_White", "#FAFAF5", 0.4f);
        Material violet = Mat("Bunny_Eye", "#6A4BC4", 0.6f);
        Material black = Mat("Common_Black", "#121216", 0.6f);

        AddTorso(c, shirt, overalls);
        AddArms(c, shirt, fur);
        AddLegs(c, overalls, boot, new Vector3(0.21f, 0.14f, 0.29f));

        Part(c.body, "Waist", PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f),
            new Vector3(0.455f, 0.075f, 0.375f), overalls);
        Part(c.body, "Bib", PrimitiveType.Cube, new Vector3(0f, 0.64f, 0.175f),
            new Vector3(0.23f, 0.17f, 0.04f), overalls);
        foreach (int s in new[] { -1, 1 })
        {
            Part(c.body, "Strap", PrimitiveType.Cube, new Vector3(s * 0.095f, 0.76f, 0.165f),
                new Vector3(0.045f, 0.13f, 0.03f), overalls);
            Part(c.body, "Button", PrimitiveType.Sphere, new Vector3(s * 0.085f, 0.70f, 0.198f),
                new Vector3(0.04f, 0.04f, 0.025f), gold);
        }

        // Cờ lê đeo chéo sau lưng
        Vector3 wrenchCenter = new Vector3(0f, 0.67f, -0.205f);
        Quaternion tilt = Quaternion.Euler(0f, 0f, 35f);
        Part(c.body, "WrenchHandle", PrimitiveType.Cylinder, wrenchCenter,
            new Vector3(0.045f, 0.17f, 0.045f), steel, tilt.eulerAngles);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 jaw = wrenchCenter + tilt * new Vector3(s * 0.045f, 0.19f, 0f);
            Part(c.body, "WrenchJaw", PrimitiveType.Cube, jaw,
                new Vector3(0.04f, 0.10f, 0.045f), steel, tilt.eulerAngles);
        }
        Part(c.body, "Tail", PrimitiveType.Sphere, new Vector3(0f, 0.47f, -0.22f),
            Vector3.one * 0.17f, fur);

        Part(c.head, "Skull", PrimitiveType.Sphere, c.headCenter, c.headRadii * 2f, fur);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 rot = new Vector3(0f, 0f, -s * 14f);
            Part(c.head, "Ear", PrimitiveType.Capsule, new Vector3(s * 0.17f, 1.52f, -0.04f),
                new Vector3(0.17f, 0.22f, 0.10f), fur, rot);
            Part(c.head, "EarInner", PrimitiveType.Capsule, new Vector3(s * 0.17f, 1.53f, 0f),
                new Vector3(0.09f, 0.16f, 0.045f), pink, rot);
            Decal(c, "Muzzle", PrimitiveType.Sphere, s * 0.055f, -0.11f, 0.01f,
                new Vector3(0.14f, 0.11f, 0.10f), white);
            Decal(c, "Tooth", PrimitiveType.Cube, s * 0.022f, -0.185f, 0.02f,
                new Vector3(0.04f, 0.06f, 0.02f), white);
        }
        AddEyes(c, 0.14f, 0.04f, 1f, white, violet, black);
        Decal(c, "Nose", PrimitiveType.Sphere, 0f, -0.07f, 0.065f,
            new Vector3(0.08f, 0.055f, 0.05f), pink);
    }

    // ═════════════════════ 3. ẾCH THÁM HIỂM ═════════════════════
    private static void BuildFrogRanger(Chibi c)
    {
        c.headCenter = new Vector3(0f, 1.12f, 0f);
        c.headRadii = new Vector3(0.40f, 0.31f, 0.34f);

        Material skin = Mat("Frog_Skin", "#6DBE45", 0.5f);
        Material belly = Mat("Frog_Belly", "#E6F0A8", 0.4f);
        Material shirt = Mat("Frog_Shirt", "#CBB083", 0.1f);
        Material shorts = Mat("Frog_Shorts", "#765638", 0.1f);
        Material bandana = Mat("Frog_Bandana", "#D64545");
        Material pack = Mat("Frog_Pack", "#3F6C8F");
        Material roll = Mat("Frog_Bedroll", "#E0C34C", 0.1f);
        Material cheek = Mat("Frog_Cheek", "#F08A8A");
        Material white = Mat("Common_White", "#FAFAF5", 0.4f);
        Material black = Mat("Common_Black", "#121216", 0.6f);

        AddTorso(c, shirt, shorts);
        AddArms(c, skin, skin);
        AddLegs(c, skin, skin, new Vector3(0.24f, 0.09f, 0.32f));

        foreach (int s in new[] { -1, 1 })
        {
            Part(c.Arm(s), "Sleeve", PrimitiveType.Sphere, ArmPoint(s, 0.05f),
                new Vector3(0.18f, 0.19f, 0.18f), shirt);
            Part(c.Leg(s), "ShortsLeg", PrimitiveType.Cylinder, new Vector3(s * HipX, 0.37f, 0f),
                new Vector3(0.19f, 0.075f, 0.19f), shorts);
            Part(c.body, "Pocket", PrimitiveType.Cube, new Vector3(s * 0.09f, 0.64f, 0.17f),
                new Vector3(0.10f, 0.09f, 0.03f), shorts);
        }

        Part(c.head, "Skull", PrimitiveType.Sphere, c.headCenter, c.headRadii * 2f, skin);
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * 0.20f;
            Part(c.head, "EyeBulge", PrimitiveType.Sphere, new Vector3(x, 1.39f, 0.09f),
                Vector3.one * 0.27f, skin);
            Part(c.head, "EyeWhite", PrimitiveType.Sphere, new Vector3(x, 1.41f, 0.18f),
                Vector3.one * 0.19f, white);
            Part(c.head, "Pupil", PrimitiveType.Sphere, new Vector3(x, 1.41f, 0.27f),
                new Vector3(0.095f, 0.11f, 0.05f), black);
            Part(c.head, "Glint", PrimitiveType.Sphere, new Vector3(x + 0.02f, 1.435f, 0.295f),
                Vector3.one * 0.03f, white);
            Decal(c, "Cheek", PrimitiveType.Sphere, s * 0.26f, -0.06f, 0f,
                new Vector3(0.09f, 0.06f, 0.025f), cheek);
            Decal(c, "Nostril", PrimitiveType.Sphere, s * 0.045f, 0.03f, 0f,
                new Vector3(0.025f, 0.025f, 0.02f), black);
        }
        Decal(c, "Chin", PrimitiveType.Sphere, 0f, -0.18f, -0.01f,
            new Vector3(0.36f, 0.14f, 0.05f), belly);
        AddSmile(c, 0.17f, -0.09f, 0.05f, 0.028f, black);

        Part(c.body, "Bandana", PrimitiveType.Cylinder, new Vector3(0f, 0.835f, 0f),
            new Vector3(0.43f, 0.032f, 0.37f), bandana);
        Cone(c.body, "BandanaTip", new Vector3(0f, 0.765f, 0.19f),
            new Vector3(0.18f, 0.13f, 0.04f), bandana, new Vector3(180f, 0f, 0f));

        Part(c.body, "Backpack", PrimitiveType.Cube, new Vector3(0f, 0.64f, -0.24f),
            new Vector3(0.32f, 0.32f, 0.15f), pack);
        Part(c.body, "Bedroll", PrimitiveType.Cylinder, new Vector3(0f, 0.84f, -0.25f),
            new Vector3(0.13f, 0.20f, 0.13f), roll, new Vector3(0f, 0f, 90f));
    }

    // ═════════════════════ 4. ROBOT TRINH SÁT ═════════════════════
    private static void BuildRobotScout(Chibi c)
    {
        Material shell = Mat("Robot_Shell", "#EFE8DA", 0.7f, 0.2f);
        Material accent = Mat("Robot_Accent", "#F08A24", 0.65f, 0.25f);
        Material joint = Mat("Robot_Joint", "#4A4E57", 0.5f, 0.6f);
        Material screen = Mat("Robot_Screen", "#101B26", 0.9f);
        Material eye = Mat("Robot_EyeGlow", "#45F0E0", 0.5f, 0f, 2.2f);
        Material core = Mat("Robot_CoreGlow", "#7CFF6B", 0.5f, 0f, 2.0f);
        Material beacon = Mat("Robot_BeaconGlow", "#FF7A30", 0.5f, 0f, 1.8f);

        AddTorso(c, shell, joint);
        AddArms(c, joint, accent);
        AddLegs(c, joint, accent, new Vector3(0.20f, 0.11f, 0.28f), PrimitiveType.Cube);

        foreach (int s in new[] { -1, 1 })
        {
            Part(c.Arm(s), "ShoulderCap", PrimitiveType.Sphere, new Vector3(s * ShoulderX, ShoulderY, 0f),
                Vector3.one * 0.18f, shell);
            Part(c.Leg(s), "KneeRing", PrimitiveType.Cylinder, new Vector3(s * HipX, 0.19f, 0f),
                new Vector3(0.20f, 0.045f, 0.20f), shell);
        }

        Part(c.body, "Belt", PrimitiveType.Cylinder, new Vector3(0f, 0.50f, 0f),
            new Vector3(0.455f, 0.03f, 0.375f), accent);
        Part(c.body, "ChestRing", PrimitiveType.Cylinder, new Vector3(0f, 0.65f, 0.175f),
            new Vector3(0.18f, 0.012f, 0.18f), accent, new Vector3(90f, 0f, 0f));
        Part(c.body, "ChestLight", PrimitiveType.Sphere, new Vector3(0f, 0.65f, 0.19f),
            new Vector3(0.10f, 0.10f, 0.04f), core);
        Part(c.body, "Battery", PrimitiveType.Cube, new Vector3(0f, 0.65f, -0.20f),
            new Vector3(0.24f, 0.26f, 0.10f), accent);

        Part(c.head, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 0.87f, 0f),
            new Vector3(0.18f, 0.05f, 0.18f), joint);
        Part(c.head, "Casing", PrimitiveType.Cube, new Vector3(0f, 1.16f, 0f),
            new Vector3(0.68f, 0.54f, 0.52f), shell);
        Part(c.head, "Screen", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0.265f),
            new Vector3(0.55f, 0.39f, 0.03f), screen);
        foreach (int s in new[] { -1, 1 })
        {
            Part(c.head, "Eye", PrimitiveType.Sphere, new Vector3(s * 0.13f, 1.19f, 0.282f),
                new Vector3(0.10f, 0.13f, 0.025f), eye);
            Part(c.head, "EarDisc", PrimitiveType.Cylinder, new Vector3(s * 0.36f, 1.15f, 0f),
                new Vector3(0.22f, 0.04f, 0.22f), accent, new Vector3(0f, 0f, 90f));
            Part(c.head, "MouthCorner", PrimitiveType.Cube, new Vector3(s * 0.07f, 1.055f, 0.283f),
                new Vector3(0.05f, 0.022f, 0.012f), eye, new Vector3(0f, 0f, s * 35f));
        }
        Part(c.head, "Mouth", PrimitiveType.Cube, new Vector3(0f, 1.04f, 0.283f),
            new Vector3(0.10f, 0.022f, 0.012f), eye);
        Part(c.head, "TopPlate", PrimitiveType.Cube, new Vector3(0f, 1.445f, 0f),
            new Vector3(0.46f, 0.05f, 0.34f), accent);
        Part(c.head, "AntennaRod", PrimitiveType.Cylinder, new Vector3(0f, 1.52f, 0f),
            new Vector3(0.035f, 0.06f, 0.035f), joint);
        Part(c.head, "AntennaBall", PrimitiveType.Sphere, new Vector3(0f, 1.60f, 0f),
            Vector3.one * 0.10f, beacon);
    }

    // ═════════════════════ 5. KỲ GIÔNG THỢ LẶN ═════════════════════
    private static void BuildAxolotlDiver(Chibi c)
    {
        c.headCenter = new Vector3(0f, 1.14f, 0f);
        c.headRadii = new Vector3(0.39f, 0.32f, 0.33f);

        Material skin = Mat("Axolotl_Skin", "#F7A8C4", 0.55f);
        Material gill = Mat("Axolotl_Gill", "#DB4577", 0.4f);
        Material suit = Mat("Axolotl_Suit", "#F4C430", 0.5f);
        Material trim = Mat("Axolotl_Trim", "#1F6F78", 0.5f);
        Material flipper = Mat("Axolotl_Flipper", "#7B4FA3", 0.5f);
        Material steel = Mat("Common_Steel", "#AEB8C2", 0.65f, 0.85f);
        Material white = Mat("Common_White", "#FAFAF5", 0.4f);
        Material black = Mat("Common_Black", "#121216", 0.6f);

        AddTorso(c, suit, trim);
        AddArms(c, suit, skin);
        AddLegs(c, suit, flipper, new Vector3(0.23f, 0.08f, 0.40f));

        foreach (int s in new[] { -1, 1 })
        {
            Part(c.Arm(s), "Cuff", PrimitiveType.Cylinder, ArmPoint(s, 0.26f),
                new Vector3(0.15f, 0.025f, 0.15f), trim, new Vector3(0f, 0f, s * ArmSpread));
            Part(c.body, "TankStrap", PrimitiveType.Cube, new Vector3(s * 0.10f, 0.69f, 0.165f),
                new Vector3(0.04f, 0.22f, 0.03f), trim);
        }
        Part(c.body, "Belt", PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f),
            new Vector3(0.455f, 0.03f, 0.375f), trim);
        Part(c.body, "AirTank", PrimitiveType.Capsule, new Vector3(0f, 0.67f, -0.25f),
            new Vector3(0.18f, 0.20f, 0.18f), steel);
        Part(c.body, "Valve", PrimitiveType.Cylinder, new Vector3(0f, 0.88f, -0.25f),
            new Vector3(0.07f, 0.025f, 0.07f), trim);
        Part(c.body, "Tail", PrimitiveType.Sphere, new Vector3(0f, 0.40f, -0.33f),
            new Vector3(0.08f, 0.20f, 0.40f), skin, new Vector3(-20f, 0f, 0f));

        Part(c.head, "Skull", PrimitiveType.Sphere, c.headCenter, c.headRadii * 2f, skin);
        foreach (int s in new[] { -1, 1 })
        {
            // 3 nhánh mang xòe ra mỗi bên
            for (int i = 0; i < 3; i++)
            {
                float angle = 40f + i * 30f;
                Quaternion rot = Quaternion.Euler(0f, 0f, -s * angle);
                Vector3 start = c.headCenter + new Vector3(s * 0.31f, 0.14f - i * 0.12f, -0.05f);
                Vector3 dir = rot * Vector3.up;
                Part(c.head, "GillStem", PrimitiveType.Capsule, start + dir * 0.13f,
                    new Vector3(0.065f, 0.15f, 0.065f), gill, rot.eulerAngles);
                Part(c.head, "GillTip", PrimitiveType.Sphere, start + dir * 0.27f,
                    Vector3.one * 0.095f, gill);
            }
            Decal(c, "Cheek", PrimitiveType.Sphere, s * 0.23f, -0.07f, 0f,
                new Vector3(0.09f, 0.055f, 0.025f), gill);
        }
        AddEyes(c, 0.17f, 0.03f, 0.9f, null, black, white);
        AddSmile(c, 0.12f, -0.11f, 0.045f, 0.024f, black);
    }

    // ═════════════════════ KHUNG XƯƠNG & BỘ PHẬN CHUNG ═════════════════════
    private static int Build(string characterName, CharacterRecipe recipe)
    {
        Chibi c = new Chibi { root = new GameObject(characterName) };
        try
        {
            c.rig = Joint("Rig", c.root.transform, Vector3.zero);
            c.head = Joint("Head", c.rig, new Vector3(0f, NeckY, 0f));
            c.body = Joint("Body", c.rig, new Vector3(0f, HipY, 0f));
            c.leftArm = Joint("LeftArm", c.rig, new Vector3(-ShoulderX, ShoulderY, 0f));
            c.rightArm = Joint("RightArm", c.rig, new Vector3(ShoulderX, ShoulderY, 0f));
            c.leftLeg = Joint("LeftLeg", c.rig, new Vector3(-HipX, HipY, 0f));
            c.rightLeg = Joint("RightLeg", c.rig, new Vector3(HipX, HipY, 0f));

            recipe(c);

            // Chuẩn hóa chiều cao về đúng 1.6m
            float height = MaxHeight(c.root);
            c.rig.localScale = Vector3.one * (TargetHeight / height);

            BindAnimator(c);

            string path = $"{PrefabFolder}/{characterName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(c.root, path, out bool success);
            if (!success) Debug.LogError($"[GameCharactersBuilder] Không lưu được {path}");
            return success ? 1 : 0;
        }
        finally
        {
            Object.DestroyImmediate(c.root);
        }
    }

    private static void BindAnimator(Chibi c)
    {
        SimpleChibiAnimator animator = c.root.AddComponent<SimpleChibiAnimator>();
        animator.rig = c.rig;
        animator.head = c.head;
        animator.body = c.body;
        animator.leftArm = c.leftArm;
        animator.rightArm = c.rightArm;
        animator.leftLeg = c.leftLeg;
        animator.rightLeg = c.rightLeg;

        // Đo độ nâng cần thiết để tư thế trượt / ngã không chìm xuống đường
        c.head.localRotation = Quaternion.Euler(SimpleChibiAnimator.SlideHeadPitch, 0f, 0f);
        animator.slideLift = LiftFor(c, animator.slideAngle);
        c.head.localRotation = Quaternion.identity;
        animator.deathLift = LiftFor(c, 90f);
    }

    private static float LiftFor(Chibi c, float backAngle)
    {
        c.rig.localRotation = Quaternion.Euler(-backAngle, 0f, 0f);
        float minY = 0f;
        foreach (MeshFilter filter in c.root.GetComponentsInChildren<MeshFilter>())
        {
            foreach (Vector3 v in filter.sharedMesh.vertices)
                minY = Mathf.Min(minY, filter.transform.TransformPoint(v).y);
        }
        c.rig.localRotation = Quaternion.identity;
        return -minY;
    }

    private static float MaxHeight(GameObject root)
    {
        float maxY = 0.01f;
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
        {
            foreach (Vector3 v in filter.sharedMesh.vertices)
                maxY = Mathf.Max(maxY, filter.transform.TransformPoint(v).y);
        }
        return maxY;
    }

    private static void AddTorso(Chibi c, Material top, Material bottom)
    {
        Part(c.body, "Torso", PrimitiveType.Capsule, new Vector3(0f, 0.63f, 0f),
            new Vector3(0.44f, 0.24f, 0.36f), top);
        Part(c.body, "Pelvis", PrimitiveType.Sphere, new Vector3(0f, 0.46f, 0f),
            new Vector3(0.43f, 0.23f, 0.35f), bottom);
    }

    // Điểm nằm dọc cánh tay, cách khớp vai một khoảng 'distance'
    private static Vector3 ArmPoint(int side, float distance)
    {
        Vector3 shoulder = new Vector3(side * ShoulderX, ShoulderY, 0f);
        return shoulder + Quaternion.Euler(0f, 0f, side * ArmSpread) * Vector3.down * distance;
    }

    private static void AddArms(Chibi c, Material arm, Material hand)
    {
        foreach (int s in new[] { -1, 1 })
        {
            Part(c.Arm(s), "UpperArm", PrimitiveType.Capsule, ArmPoint(s, 0.15f),
                new Vector3(0.13f, 0.18f, 0.13f), arm, new Vector3(0f, 0f, s * ArmSpread));
            Part(c.Arm(s), "Hand", PrimitiveType.Sphere, ArmPoint(s, 0.33f),
                Vector3.one * 0.15f, hand);
        }
    }

    private static void AddLegs(Chibi c, Material leg, Material foot, Vector3 footSize,
        PrimitiveType footShape = PrimitiveType.Sphere)
    {
        foreach (int s in new[] { -1, 1 })
        {
            Part(c.Leg(s), "Limb", PrimitiveType.Capsule, new Vector3(s * HipX, 0.26f, 0f),
                new Vector3(0.17f, 0.20f, 0.17f), leg);
            Part(c.Leg(s), "Foot", footShape, new Vector3(s * HipX, footSize.y * 0.5f, 0.05f),
                footSize, foot);
        }
    }

    // ───────────── Chi tiết khuôn mặt (bám theo bề mặt elip của đầu) ─────────────
    private static void FaceSurface(Chibi c, float x, float dy, out Vector3 point, out Quaternion rotation)
    {
        Vector3 r = c.headRadii;
        float k = 1f - (x * x) / (r.x * r.x) - (dy * dy) / (r.y * r.y);
        float z = r.z * Mathf.Sqrt(Mathf.Max(0f, k));
        Vector3 normal = new Vector3(x / (r.x * r.x), dy / (r.y * r.y), z / (r.z * r.z)).normalized;
        point = c.headCenter + new Vector3(x, dy, z);
        rotation = Quaternion.LookRotation(normal, Vector3.up);
    }

    private static void Decal(Chibi c, string name, PrimitiveType type, float x, float dy, float lift,
        Vector3 scale, Material mat, float roll = 0f)
    {
        FaceSurface(c, x, dy, out Vector3 point, out Quaternion rotation);
        Quaternion final = rotation * Quaternion.Euler(0f, 0f, roll);
        Part(c.head, name, type, point + rotation * Vector3.forward * lift, scale, mat, final.eulerAngles);
    }

    /// <param name="white">null = mắt tròn một màu, không có lòng trắng</param>
    private static void AddEyes(Chibi c, float x, float dy, float size,
        Material white, Material iris, Material detail)
    {
        foreach (int s in new[] { -1, 1 })
        {
            FaceSurface(c, s * x, dy, out Vector3 point, out Quaternion rotation);
            Vector3 n = rotation * Vector3.forward;
            Vector3 angles = rotation.eulerAngles;

            if (white != null)
                Part(c.head, "EyeWhite", PrimitiveType.Sphere, point,
                    new Vector3(0.17f, 0.20f, 0.07f) * size, white, angles);

            Part(c.head, "Iris", PrimitiveType.Sphere, point + n * (0.028f * size),
                new Vector3(0.10f, 0.12f, 0.045f) * size, iris, angles);

            // Mắt có lòng trắng: detail là con ngươi tối. Mắt một màu: detail chỉ dùng cho đốm sáng.
            if (white != null)
                Part(c.head, "Pupil", PrimitiveType.Sphere, point + n * (0.045f * size),
                    new Vector3(0.055f, 0.07f, 0.025f) * size, detail, angles);

            Material glint = white != null ? white : detail;
            Vector3 offset = rotation * new Vector3(0.018f, 0.025f, 0f) * size;
            Part(c.head, "Glint", PrimitiveType.Sphere, point + n * (0.056f * size) + offset,
                Vector3.one * (0.028f * size), glint);
        }
    }

    private static void AddSmile(Chibi c, float halfWidth, float dy, float curve, float thickness, Material mat)
    {
        const int segments = 14;
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments * 2f - 1f; // -1 → 1
            Decal(c, "Smile", PrimitiveType.Sphere, t * halfWidth, dy + curve * (t * t - 0.5f), 0.002f,
                new Vector3(thickness * 1.3f, thickness, thickness * 0.7f), mat);
        }
    }

    // ═════════════════════ TIỆN ÍCH ═════════════════════
    private static Transform Joint(string name, Transform parent, Vector3 position)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = position;
        return t;
    }

    // position / euler theo không gian nhân vật (root đặt tại gốc tọa độ)
    private static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 position,
        Vector3 scale, Material mat, Vector3 euler = default)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>()); // collider do PlayerController quản lý
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(euler));
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private static void Cone(Transform parent, string name, Vector3 position, Vector3 scale,
        Material mat, Vector3 euler)
    {
        GameObject go = Part(parent, name, PrimitiveType.Cube, position, scale, mat, euler);
        go.GetComponent<MeshFilter>().sharedMesh = coneMesh;
    }

    private static Material Mat(string name, string hex, float smoothness = 0.25f,
        float metallic = 0f, float emission = 0f)
    {
        if (Materials.TryGetValue(name, out Material cached)) return cached;

        string path = $"{MaterialFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(litShader);
            AssetDatabase.CreateAsset(mat, path);
        }

        ColorUtility.TryParseHtmlString(hex, out Color color);
        mat.shader = litShader;
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        mat.enableInstancing = true;

        if (emission > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetColor("_EmissionColor", color.linear * emission);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(mat);
        Materials[name] = mat;
        return mat;
    }

    // Hình nón: đáy bán kính 0.5 tại y = -0.5, đỉnh tại y = +0.5. Lưu thành asset để prefab giữ tham chiếu.
    private static Mesh LoadOrCreateConeMesh()
    {
        string path = $"{MeshFolder}/ChibiCone.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "ChibiCone" };

        const int segments = 20;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        Vector3 apex = new Vector3(0f, 0.5f, 0f);
        Vector3 center = new Vector3(0f, -0.5f, 0f);

        for (int i = 0; i < segments; i++)
        {
            float a0 = i * Mathf.PI * 2f / segments;
            float a1 = (i + 1) * Mathf.PI * 2f / segments;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);

            int n = vertices.Count;
            vertices.AddRange(new[] { apex, p1, p0, center, p0, p1 });
            for (int k = 0; k < 6; k++) triangles.Add(n + k);
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
    }
}