using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu: Tools/Build Gold Run Game
/// Tự động tạo Tag, Material URP, 4 Prefab đường, Player, Camera, nhà 5 tầng và toàn bộ UI.
/// </summary>
public static class AutoProjectBuilder
{
    private const string RootFolder = "Assets/GoldRun";
    private const string MaterialFolder = RootFolder + "/Materials";
    private const string PrefabFolder = RootFolder + "/Prefabs";

    private const string ObstacleTag = "Obstacle";
    private const float SegmentLength = 30f;
    private const float LaneDistance = 2.5f;
    private const int HouseFloors = 5;
    private const float FloorHeight = 1.3f;

    // Anchors dùng cho UI (pivot luôn bằng anchor).
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // Materials
    private static Material matRoad;
    private static Material matLine;
    private static Material matGrass;
    private static Material matObstacleLow;
    private static Material matObstacleWall;
    private static Material matObstacleBar;
    private static Material matGold;
    private static Material matMagnet;
    private static Material matShield;
    private static Material matDouble;
    private static Material matPlayer;
    private static Material matWallA;
    private static Material matWallB;
    private static Material matRoof;
    private static Material matWindow;
    private static Material matDoor;

    // ------------------------------------------------------------------
    // Menu
    // ------------------------------------------------------------------

    [MenuItem("Tools/Build Gold Run Game")]
    public static void BuildGoldRunGame()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Build Gold Run Game", "Hãy thoát Play Mode trước khi chạy công cụ này.", "OK");
            return;
        }

        if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog(
                "Thiếu TextMeshPro Essentials",
                "Vào Window > TextMeshPro > Import TMP Essential Resources, sau đó chạy lại công cụ.",
                "OK");
            return;
        }

        bool confirm = EditorUtility.DisplayDialog(
            "Build Gold Run Game",
            "Công cụ sẽ tạo Tag, Material, Prefab trong Assets/GoldRun và dựng lại các object: GameManager, Player, TrackManager, House, GoldRunCanvas trong scene hiện tại (object cũ trùng tên sẽ bị thay thế).\n\nTiếp tục?",
            "Build",
            "Hủy");
        if (!confirm)
        {
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("Gold Run", "Tạo Tag, thư mục, Material...", 0.15f);
            EnsureTag(ObstacleTag);
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);
            CreateMaterials();

            EditorUtility.DisplayProgressBar("Gold Run", "Tạo Prefab đoạn đường...", 0.4f);
            GameObject[] prefabs = CreateTrackPrefabs();

            EditorUtility.DisplayProgressBar("Gold Run", "Dựng scene và UI...", 0.75f);
            BuildScene(prefabs);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorUtility.DisplayDialog(
            "Gold Run",
            "Hoàn tất! Hãy lưu scene (Ctrl+S) rồi nhấn Play.\n\nPlayer hiện là capsule tạm: hãy đặt model nhân vật có Animator làm con của Player.",
            "OK");
    }

    // ------------------------------------------------------------------
    // Tag, thư mục
    // ------------------------------------------------------------------

    private static void EnsureTag(string tag)
    {
        foreach (string existing in UnityEditorInternal.InternalEditorUtility.tags)
        {
            if (existing == tag)
            {
                return;
            }
        }

        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogError("Không đọc được ProjectSettings/TagManager.asset. Hãy tự tạo tag '" + tag + "'.");
            return;
        }

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");

        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag)
            {
                return;
            }
        }

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string folderName = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }

    // ------------------------------------------------------------------
    // Material (Universal Render Pipeline/Lit)
    // ------------------------------------------------------------------

    private static void CreateMaterials()
    {
        matRoad = CreateMaterial("Road", new Color(0.18f, 0.18f, 0.21f), 0f, 0.25f);
        matLine = CreateMaterial("LaneLine", new Color(0.92f, 0.92f, 0.92f), 0f, 0.2f);
        matGrass = CreateMaterial("Grass", new Color(0.30f, 0.68f, 0.30f), 0f, 0.1f);
        matObstacleLow = CreateMaterial("ObstacleLow", new Color(0.86f, 0.25f, 0.20f), 0f, 0.3f);
        matObstacleWall = CreateMaterial("ObstacleWall", new Color(0.55f, 0.20f, 0.60f), 0f, 0.3f);
        matObstacleBar = CreateMaterial("ObstacleBar", new Color(0.97f, 0.55f, 0.10f), 0f, 0.3f);
        matGold = CreateMaterial("Gold", new Color(1f, 0.78f, 0.12f), 1f, 0.85f, new Color(0.6f, 0.4f, 0f));
        matMagnet = CreateMaterial("PowerMagnet", new Color(0.90f, 0.20f, 0.20f), 0f, 0.8f, new Color(0.5f, 0.05f, 0.05f));
        matShield = CreateMaterial("PowerShield", new Color(0.20f, 0.60f, 1f), 0f, 0.8f, new Color(0.05f, 0.25f, 0.55f));
        matDouble = CreateMaterial("PowerDoubleGold", new Color(0.70f, 0.30f, 1f), 0f, 0.8f, new Color(0.30f, 0.10f, 0.55f));
        matPlayer = CreateMaterial("Player", new Color(0.95f, 0.72f, 0.32f), 0f, 0.4f);
        matWallA = CreateMaterial("HouseWallA", new Color(0.96f, 0.91f, 0.80f), 0f, 0.2f);
        matWallB = CreateMaterial("HouseWallB", new Color(0.86f, 0.76f, 0.60f), 0f, 0.2f);
        matRoof = CreateMaterial("HouseRoof", new Color(0.70f, 0.20f, 0.18f), 0f, 0.3f);
        matWindow = CreateMaterial("HouseWindow", new Color(0.40f, 0.72f, 1f), 0.2f, 0.9f, new Color(0.10f, 0.25f, 0.45f));
        matDoor = CreateMaterial("HouseDoor", new Color(0.42f, 0.26f, 0.12f), 0f, 0.2f);
    }

    private static Material CreateMaterial(string materialName, Color color, float metallic, float smoothness, Color? emission = null)
    {
        string path = MaterialFolder + "/" + materialName + ".mat";

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogWarning("Không tìm thấy shader 'Universal Render Pipeline/Lit', dùng 'Standard' thay thế.");
            shader = Shader.Find("Standard");
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ------------------------------------------------------------------
    // Helper tạo object
    // ------------------------------------------------------------------

    private static float LaneX(int lane)
    {
        return (lane - 1) * LaneDistance;
    }

    private static void RemoveCollider(GameObject go)
    {
        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }
    }

    private static GameObject CreatePrimitive(PrimitiveType type, string objectName, Transform parent,
        Vector3 localPosition, Vector3 localScale, Material material, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = objectName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = localScale;

        if (material != null)
        {
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        if (!keepCollider)
        {
            RemoveCollider(go);
        }

        return go;
    }

    // ------------------------------------------------------------------
    // Prefab đoạn đường
    // ------------------------------------------------------------------

    private static GameObject[] CreateTrackPrefabs()
    {
        GameObject[] prefabs = new GameObject[4];
        prefabs[0] = SaveTrackPrefab(BuildTrack0(), "Track_0");
        prefabs[1] = SaveTrackPrefab(BuildTrack1(), "Track_1");
        prefabs[2] = SaveTrackPrefab(BuildTrack2(), "Track_2");
        prefabs[3] = SaveTrackPrefab(BuildTrack3(), "Track_3");
        return prefabs;
    }

    private static GameObject SaveTrackPrefab(GameObject root, string prefabName)
    {
        string path = PrefabFolder + "/" + prefabName + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildTrackBase(string trackName)
    {
        GameObject root = new GameObject(trackName);
        float halfLength = SegmentLength * 0.5f;

        CreatePrimitive(PrimitiveType.Cube, "Road", root.transform,
            new Vector3(0f, -0.5f, halfLength), new Vector3(8f, 1f, SegmentLength), matRoad, true);

        CreatePrimitive(PrimitiveType.Cube, "Ground", root.transform,
            new Vector3(0f, -0.55f, halfLength), new Vector3(60f, 1f, SegmentLength), matGrass, false);

        CreatePrimitive(PrimitiveType.Cube, "LaneLine_Left", root.transform,
            new Vector3(-1.25f, 0.01f, halfLength), new Vector3(0.08f, 0.02f, SegmentLength), matLine, false);

        CreatePrimitive(PrimitiveType.Cube, "LaneLine_Right", root.transform,
            new Vector3(1.25f, 0.01f, halfLength), new Vector3(0.08f, 0.02f, SegmentLength), matLine, false);

        return root;
    }

    // Đoạn 0: đường trống an toàn, chỉ có dãy vàng.
    private static GameObject BuildTrack0()
    {
        GameObject root = BuildTrackBase("Track_0");
        Transform t = root.transform;

        AddGoldRow(t, 1, 6f, 10, 2f, 0.8f);
        return root;
    }

    // Đoạn 1: vật cản thấp + tường, dãy vàng, nam châm.
    private static GameObject BuildTrack1()
    {
        GameObject root = BuildTrackBase("Track_1");
        Transform t = root.transform;

        AddLowObstacle(t, 0, 8f);
        AddWallObstacle(t, 2, 14f);
        AddLowObstacle(t, 1, 24f);

        AddGoldRow(t, 1, 3f, 8, 2f, 0.8f);
        AddGoldRow(t, 0, 12f, 5, 2f, 0.8f);
        AddGoldRow(t, 2, 18f, 4, 1.5f, 0.8f);

        CreatePowerUp(t, PowerUpType.Magnet, new Vector3(LaneX(2), 1f, 28f));
        return root;
    }

    // Đoạn 2: thanh chắn cần trượt, vật cản cần nhảy, vòng cung vàng, x2 vàng.
    private static GameObject BuildTrack2()
    {
        GameObject root = BuildTrackBase("Track_2");
        Transform t = root.transform;

        AddOverheadBar(t, 1, 10f);
        AddGoldRow(t, 1, 8f, 5, 1f, 0.5f);

        AddLowObstacle(t, 0, 18f);
        AddLowObstacle(t, 2, 18f);
        AddGoldRow(t, 1, 16f, 3, 2f, 0.8f);

        AddLowObstacle(t, 1, 26f);
        AddGoldArc(t, 1, 26f, 5, 1.4f, 0.8f, 2.4f);

        CreatePowerUp(t, PowerUpType.DoubleGold, new Vector3(LaneX(0), 1f, 28f));
        return root;
    }

    // Đoạn 3: khiên, tường hai bên, thanh chắn, vật cản cuối đoạn.
    private static GameObject BuildTrack3()
    {
        GameObject root = BuildTrackBase("Track_3");
        Transform t = root.transform;

        AddGoldRow(t, 1, 3f, 2, 2f, 0.8f);
        CreatePowerUp(t, PowerUpType.Shield, new Vector3(LaneX(1), 1f, 8f));

        AddWallObstacle(t, 0, 12f);
        AddWallObstacle(t, 2, 12f);
        AddGoldRow(t, 1, 10f, 7, 1.5f, 0.8f);

        AddOverheadBar(t, 1, 22f);
        AddGoldRow(t, 1, 20f, 5, 1f, 0.5f);

        AddLowObstacle(t, 0, 27f);
        AddLowObstacle(t, 2, 27f);
        AddGoldRow(t, 1, 27f, 3, 1f, 0.8f);
        return root;
    }

    private static void AddLowObstacle(Transform parent, int lane, float z)
    {
        CreateObstacle(parent, "Obstacle_Low",
            new Vector3(LaneX(lane), 0.5f, z), new Vector3(2f, 1f, 1f), matObstacleLow);
    }

    private static void AddWallObstacle(Transform parent, int lane, float z)
    {
        CreateObstacle(parent, "Obstacle_Wall",
            new Vector3(LaneX(lane), 1.2f, z), new Vector3(2f, 2.4f, 1f), matObstacleWall);
    }

    // Thanh chắn lơ lửng: đáy cao 1.0m, nhân vật phải trượt để chui qua.
    private static void AddOverheadBar(Transform parent, int lane, float z)
    {
        CreateObstacle(parent, "Obstacle_Overhead",
            new Vector3(LaneX(lane), 1.5f, z), new Vector3(2.4f, 1f, 0.8f), matObstacleBar);
    }

    private static void CreateObstacle(Transform parent, string objectName, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject obstacle = CreatePrimitive(PrimitiveType.Cube, objectName, parent, localPosition, localScale, material, true);
        obstacle.tag = ObstacleTag;
    }

    private static void AddGoldRow(Transform parent, int lane, float startZ, int count, float spacing, float y)
    {
        for (int i = 0; i < count; i++)
        {
            CreateGoldBar(parent, new Vector3(LaneX(lane), y, startZ + i * spacing));
        }
    }

    private static void AddGoldArc(Transform parent, int lane, float centerZ, int count, float spacing, float baseY, float peakY)
    {
        for (int i = 0; i < count; i++)
        {
            float t = count > 1 ? (i / (float)(count - 1)) * 2f - 1f : 0f;
            float y = baseY + (peakY - baseY) * (1f - t * t);
            float z = centerZ + (i - (count - 1) * 0.5f) * spacing;
            CreateGoldBar(parent, new Vector3(LaneX(lane), y, z));
        }
    }

    private static void CreateGoldBar(Transform parent, Vector3 localPosition)
    {
        GameObject root = new GameObject("GoldBar");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPosition;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = Vector3.one;

        GameObject mesh = CreatePrimitive(PrimitiveType.Cube, "Mesh", root.transform,
            Vector3.zero, new Vector3(0.7f, 0.22f, 0.4f), matGold, false);

        GoldBar bar = root.AddComponent<GoldBar>();
        bar.Configure(1, mesh.transform);
    }

    private static void CreatePowerUp(Transform parent, PowerUpType type, Vector3 localPosition)
    {
        Material mat = matDouble;
        if (type == PowerUpType.Magnet) mat = matMagnet;
        else if (type == PowerUpType.Shield) mat = matShield;

        GameObject root = new GameObject("PowerUp_" + type);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPosition;

        SphereCollider col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.7f;

        GameObject visual = CreatePrimitive(PrimitiveType.Sphere, "Visual", root.transform,
            Vector3.zero, Vector3.one * 0.8f, mat, false);

        PowerUp powerUp = root.AddComponent<PowerUp>();
        powerUp.Configure(type, -1f, visual.transform);
    }

    // ------------------------------------------------------------------
    // Scene
    // ------------------------------------------------------------------

    private static void BuildScene(GameObject[] prefabs)
    {
        CleanupOldObjects();
        EnsureLight();

        GameObject gmObject = new GameObject("GameManager");
        GameManager gm = gmObject.AddComponent<GameManager>();

        GameObject player = CreatePlayer();
        SetupCamera(player);
        CreateTrackManager(prefabs, player);
        HouseView house = CreateHouse();
        BuildUI(gm, house);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = gmObject;
    }

    private static void CleanupOldObjects()
    {
        // Tách camera khỏi Player cũ để không bị xóa theo.
        Camera cam = Camera.main;
        if (cam != null && cam.transform.parent != null && cam.transform.parent.name == "Player")
        {
            cam.transform.SetParent(null, true);
        }

        string[] names = { "GameManager", "TrackManager", "Player", "House", "GoldRunCanvas" };
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            for (int n = 0; n < names.Length; n++)
            {
                if (roots[i] != null && roots[i].name == names[n])
                {
                    Object.DestroyImmediate(roots[i]);
                    break;
                }
            }
        }
    }

    private static void EnsureLight()
    {
        if (Object.FindFirstObjectByType<Light>() != null)
        {
            return;
        }

        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static GameObject CreatePlayer()
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0.1f, 0f);

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.stepOffset = 0.3f;

        CreatePrimitive(PrimitiveType.Capsule, "Model", player.transform,
            new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), matPlayer, false);

        player.AddComponent<PlayerController>();
        return player;
    }

    private static void SetupCamera(GameObject player)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camObject.tag = "MainCamera";
            cam = camObject.GetComponent<Camera>();
        }

        cam.transform.SetParent(player.transform, false);
        cam.transform.localPosition = new Vector3(0f, 3.6f, -6f);
        cam.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
        cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.53f, 0.81f, 0.92f);
    }

    private static void CreateTrackManager(GameObject[] prefabs, GameObject player)
    {
        GameObject managerObject = new GameObject("TrackManager");
        TrackManager manager = managerObject.AddComponent<TrackManager>();

        SerializedObject so = new SerializedObject(manager);

        SerializedProperty array = so.FindProperty("trackPrefabs");
        if (array != null)
        {
            array.arraySize = prefabs.Length;
            for (int i = 0; i < prefabs.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
            }
        }

        SetRef(so, "player", player.transform);
        SetFloat(so, "segmentLength", SegmentLength);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------
    // Ngôi nhà 5 tầng
    // ------------------------------------------------------------------

    private static HouseView CreateHouse()
    {
        GameObject root = new GameObject("House");
        root.transform.position = new Vector3(7f, 0f, 4f);

        float half = 1.8f;
        GameObject[] floors = new GameObject[HouseFloors];

        for (int i = 0; i < HouseFloors; i++)
        {
            GameObject floor = new GameObject("Floor" + (i + 1));
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, (i + 0.5f) * FloorHeight, 0f);

            CreatePrimitive(PrimitiveType.Cube, "Body", floor.transform,
                Vector3.zero, new Vector3(3.6f, FloorHeight, 3.6f), i % 2 == 0 ? matWallA : matWallB, false);

            for (int s = -1; s <= 1; s += 2)
            {
                CreatePrimitive(PrimitiveType.Cube, "Window_X", floor.transform,
                    new Vector3(-half - 0.01f, 0.05f, s * 0.85f), new Vector3(0.06f, 0.5f, 0.55f), matWindow, false);

                if (i > 0)
                {
                    CreatePrimitive(PrimitiveType.Cube, "Window_Z", floor.transform,
                        new Vector3(s * 0.85f, 0.05f, -half - 0.01f), new Vector3(0.55f, 0.5f, 0.06f), matWindow, false);
                }
            }

            if (i == 0)
            {
                CreatePrimitive(PrimitiveType.Cube, "Door", floor.transform,
                    new Vector3(0f, -FloorHeight * 0.5f + 0.55f, -half - 0.01f), new Vector3(0.8f, 1.1f, 0.06f), matDoor, false);
            }

            floors[i] = floor;
        }

        GameObject roof = new GameObject("Roof");
        roof.transform.SetParent(root.transform, false);
        roof.transform.localPosition = new Vector3(0f, FloorHeight, 0f);

        CreatePrimitive(PrimitiveType.Cube, "RoofBase", roof.transform,
            new Vector3(0f, 0.15f, 0f), new Vector3(4.3f, 0.3f, 4.3f), matRoof, false);
        CreatePrimitive(PrimitiveType.Cube, "RoofTop", roof.transform,
            new Vector3(0f, 0.45f, 0f), new Vector3(3f, 0.3f, 3f), matRoof, false);
        CreatePrimitive(PrimitiveType.Cube, "Chimney", roof.transform,
            new Vector3(1f, 0.75f, 0.8f), new Vector3(0.4f, 0.7f, 0.4f), matDoor, false);

        HouseView view = root.AddComponent<HouseView>();
        view.Configure(floors, roof.transform, FloorHeight);
        return view;
    }

    // ------------------------------------------------------------------
    // UI
    // ------------------------------------------------------------------

    private static void BuildUI(GameManager gm, HouseView house)
    {
        GameObject canvasObject = new GameObject("GoldRunCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();

        Color gold = new Color(1f, 0.82f, 0.2f);
        Color white = Color.white;

        // ---------------- StartPanel ----------------
        GameObject startPanel = CreatePanel("StartPanel", canvasObject.transform, null);

        CreateText("TitleText", startPanel.transform, "GOLD RUN", 150f, gold, TextAlignmentOptions.Center,
            TopCenter, new Vector2(0f, -180f), new Vector2(1000f, 200f));
        CreateText("TotalGoldLabel", startPanel.transform, "VÀNG HIỆN CÓ", 44f, white, TextAlignmentOptions.Center,
            TopCenter, new Vector2(0f, -420f), new Vector2(800f, 60f));
        TextMeshProUGUI totalGoldText = CreateText("TotalGoldText", startPanel.transform, "0", 100f, gold,
            TextAlignmentOptions.Center, TopCenter, new Vector2(0f, -480f), new Vector2(800f, 120f));
        TextMeshProUGUI houseLevelText = CreateText("HouseLevelText", startPanel.transform, "Nhà cấp 1", 64f, white,
            TextAlignmentOptions.Center, TopCenter, new Vector2(0f, -620f), new Vector2(800f, 90f));
        TextMeshProUGUI messageText = CreateText("MessageText", startPanel.transform, string.Empty, 46f,
            new Color(1f, 0.6f, 0.2f), TextAlignmentOptions.Center, BottomCenter, new Vector2(0f, 540f), new Vector2(1000f, 100f));

        TextMeshProUGUI buildLabel;
        Button buildButton = CreateButton("BuildHouseButton", startPanel.transform, "XÂY NHÀ", 48f,
            new Color(0.95f, 0.55f, 0.10f), BottomCenter, new Vector2(0f, 330f), new Vector2(620f, 170f), out buildLabel);

        TextMeshProUGUI playLabel;
        Button playButton = CreateButton("PlayButton", startPanel.transform, "CHƠI", 80f,
            new Color(0.20f, 0.70f, 0.30f), BottomCenter, new Vector2(0f, 120f), new Vector2(620f, 170f), out playLabel);

        // ---------------- HUD ----------------
        GameObject hudPanel = CreatePanel("HUDPanel", canvasObject.transform, null);

        CreateText("ScoreLabel", hudPanel.transform, "ĐIỂM", 36f, white, TextAlignmentOptions.Left,
            TopLeft, new Vector2(40f, -40f), new Vector2(400f, 50f));
        TextMeshProUGUI scoreText = CreateText("ScoreText", hudPanel.transform, "0", 90f, white,
            TextAlignmentOptions.Left, TopLeft, new Vector2(40f, -90f), new Vector2(500f, 110f));

        CreateText("GoldLabel", hudPanel.transform, "VÀNG", 36f, gold, TextAlignmentOptions.Right,
            TopRight, new Vector2(-40f, -40f), new Vector2(400f, 50f));
        TextMeshProUGUI goldText = CreateText("GoldText", hudPanel.transform, "0", 90f, gold,
            TextAlignmentOptions.Right, TopRight, new Vector2(-40f, -90f), new Vector2(500f, 110f));

        TextMeshProUGUI magnetText = CreateText("MagnetText", hudPanel.transform, "Nam châm", 40f,
            new Color(1f, 0.45f, 0.45f), TextAlignmentOptions.Left, TopLeft, new Vector2(40f, -230f), new Vector2(500f, 56f));
        TextMeshProUGUI shieldText = CreateText("ShieldText", hudPanel.transform, "Khiên", 40f,
            new Color(0.45f, 0.75f, 1f), TextAlignmentOptions.Left, TopLeft, new Vector2(40f, -290f), new Vector2(500f, 56f));
        TextMeshProUGUI doubleGoldText = CreateText("DoubleGoldText", hudPanel.transform, "x2 Vàng", 40f,
            new Color(0.80f, 0.55f, 1f), TextAlignmentOptions.Left, TopLeft, new Vector2(40f, -350f), new Vector2(500f, 56f));

        magnetText.gameObject.SetActive(false);
        shieldText.gameObject.SetActive(false);
        doubleGoldText.gameObject.SetActive(false);

        // ---------------- GameOverPanel ----------------
        GameObject gameOverPanel = CreatePanel("GameOverPanel", canvasObject.transform, new Color(0f, 0f, 0f, 0.65f));

        CreateText("GameOverTitle", gameOverPanel.transform, "GAME OVER", 130f, new Color(1f, 0.3f, 0.3f),
            TextAlignmentOptions.Center, Center, new Vector2(0f, 520f), new Vector2(1000f, 200f));
        TextMeshProUGUI finalScoreText = CreateText("FinalScoreText", gameOverPanel.transform, "Điểm: 0", 70f, white,
            TextAlignmentOptions.Center, Center, new Vector2(0f, 300f), new Vector2(1000f, 100f));
        TextMeshProUGUI finalGoldText = CreateText("FinalGoldText", gameOverPanel.transform, "Vàng: 0", 70f, gold,
            TextAlignmentOptions.Center, Center, new Vector2(0f, 190f), new Vector2(1000f, 100f));
        TextMeshProUGUI highScoreText = CreateText("HighScoreText", gameOverPanel.transform, "Kỷ lục: 0", 60f, white,
            TextAlignmentOptions.Center, Center, new Vector2(0f, 80f), new Vector2(1000f, 100f));

        TextMeshProUGUI retryLabel;
        Button retryButton = CreateButton("RetryButton", gameOverPanel.transform, "CHƠI LẠI", 64f,
            new Color(0.20f, 0.70f, 0.30f), Center, new Vector2(0f, -130f), new Vector2(620f, 170f), out retryLabel);

        TextMeshProUGUI menuLabel;
        Button menuButton = CreateButton("MenuButton", gameOverPanel.transform, "MENU", 64f,
            new Color(0.45f, 0.45f, 0.50f), Center, new Vector2(0f, -340f), new Vector2(620f, 170f), out menuLabel);

        // ---------------- Kết nối sự kiện ----------------
        UnityEventTools.AddPersistentListener(playButton.onClick, gm.StartGame);
        UnityEventTools.AddPersistentListener(buildButton.onClick, house.OnBuildButtonClicked);
        UnityEventTools.AddPersistentListener(retryButton.onClick, gm.RestartGame);
        UnityEventTools.AddPersistentListener(menuButton.onClick, gm.ReturnToMenu);

        house.SetTexts(buildLabel, messageText);

        // ---------------- Gán tham chiếu cho GameManager ----------------
        SerializedObject so = new SerializedObject(gm);

        SetRef(so, "startPanel", startPanel);
        SetRef(so, "hudPanel", hudPanel);
        SetRef(so, "gameOverPanel", gameOverPanel);

        SetRef(so, "scoreText", scoreText);
        SetRef(so, "goldText", goldText);
        SetRef(so, "totalGoldText", totalGoldText);
        SetRef(so, "houseLevelText", houseLevelText);
        SetRef(so, "magnetText", magnetText);
        SetRef(so, "shieldText", shieldText);
        SetRef(so, "doubleGoldText", doubleGoldText);

        SetRef(so, "finalScoreText", finalScoreText);
        SetRef(so, "finalGoldText", finalGoldText);
        SetRef(so, "highScoreText", highScoreText);

        SetInt(so, "maxHouseLevel", HouseFloors);
        SetInt(so, "upgradeCostPerLevel", 50);
        so.ApplyModifiedPropertiesWithoutUndo();

        // Chỉ StartPanel hiển thị ban đầu (GameManager sẽ bật/tắt khi chạy).
        hudPanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));

#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.UI.InputSystemUIInputModule module =
            eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

        // Gán Input Actions mặc định cho UI (dùng reflection để tránh phụ thuộc phiên bản package).
        System.Reflection.MethodInfo assign = typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule).GetMethod(
            "AssignDefaultActions",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (assign != null)
        {
            assign.Invoke(module, null);
        }
#else
        eventSystem.AddComponent<StandaloneInputModule>();
#endif
    }

    private static GameObject CreatePanel(string panelName, Transform parent, Color? background)
    {
        GameObject panel = new GameObject(panelName, typeof(RectTransform));
        panel.transform.SetParent(parent, false);
        StretchRect(panel.GetComponent<RectTransform>());

        if (background.HasValue)
        {
            Image image = panel.AddComponent<Image>();
            image.color = background.Value;
        }

        return panel;
    }

    private static void StretchRect(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI CreateText(string objectName, Transform parent, string text, float fontSize,
        Color color, TextAlignmentOptions alignment, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateButton(string objectName, Transform parent, string label, float fontSize, Color color,
        Vector2 anchor, Vector2 anchoredPosition, Vector2 size, out TextMeshProUGUI labelText)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.color = color;
        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
        }

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;

        labelText = CreateText("Label", go.transform, label, fontSize, Color.white, TextAlignmentOptions.Center,
            Center, Vector2.zero, size);
        StretchRect(labelText.GetComponent<RectTransform>());

        return button;
    }

    // ------------------------------------------------------------------
    // SerializedObject helper
    // ------------------------------------------------------------------

    private static void SetRef(SerializedObject so, string propertyName, Object value)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogWarning("AutoProjectBuilder: không tìm thấy field '" + propertyName + "' trong " + so.targetObject.GetType().Name);
            return;
        }

        property.objectReferenceValue = value;
    }

    private static void SetInt(SerializedObject so, string propertyName, int value)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogWarning("AutoProjectBuilder: không tìm thấy field '" + propertyName + "' trong " + so.targetObject.GetType().Name);
            return;
        }

        property.intValue = value;
    }

    private static void SetFloat(SerializedObject so, string propertyName, float value)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogWarning("AutoProjectBuilder: không tìm thấy field '" + propertyName + "' trong " + so.targetObject.GetType().Name);
            return;
        }

        property.floatValue = value;
    }
}
