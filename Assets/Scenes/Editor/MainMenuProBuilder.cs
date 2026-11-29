using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class MainMenuProBuilder : EditorWindow
{
    [MenuItem("Tools/Build Pro Main Menu & Shop")]
    public static void BuildProUI()
    {
        GameObject canvasObj = GameObject.Find("GoldRunCanvas");
        if (canvasObj == null)
        {
            Debug.LogError("Không tìm thấy GoldRunCanvas!");
            return;
        }

        // 1. CẤU HÌNH CANVAS CHUẨN MÀN HÌNH DỌC (1080x1920)
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
        }

        Transform hudPanel = canvasObj.transform.Find("HUDPanel");
        if (hudPanel != null) hudPanel.gameObject.SetActive(false);

        // 2. MÀN HÌNH MENU ĐỘC LẬP (CHE KÍN 100% MÀN CHƠI PHÍA SAU)
        Transform startPanel = canvasObj.transform.Find("StartPanel");
        if (startPanel != null)
        {
            startPanel.gameObject.SetActive(true);
            RectTransform spRect = startPanel.GetComponent<RectTransform>();
            spRect.anchorMin = Vector2.zero;
            spRect.anchorMax = Vector2.one;
            spRect.offsetMin = Vector2.zero;
            spRect.offsetMax = Vector2.zero;

            // Đảm bảo StartPanel có Image nền đục 100% (Alpha = 1f) để tách biệt khỏi màn chơi
            Image spImg = startPanel.GetComponent<Image>();
            if (spImg == null) spImg = startPanel.gameObject.AddComponent<Image>();
            spImg.sprite = null; // Xóa sprite trong suốt mặc định nếu có
            spImg.color = new Color(0.08f, 0.14f, 0.28f, 1f); // Nền xanh dương hoàng gia kín 100%

            // Trang trí dải sáng ở giữa nền cho sang trọng
            CreateBanner(startPanel, "CenterGlowBg", new Vector2(0, 150), new Vector2(1080, 1100), new Color(0.12f, 0.21f, 0.40f, 1f));

            // Thanh trạng thái trên cùng (Vàng trái - Nhà phải)
            CreateBanner(startPanel, "TopHeaderBar", new Vector2(0, 840), new Vector2(980, 150), new Color(0.04f, 0.08f, 0.18f, 1f));
            AddOutlineAndShadow(startPanel.Find("TopHeaderBar").gameObject, new Color(0.25f, 0.45f, 0.8f, 0.6f), 3f);

            StyleText(startPanel.Find("TotalGoldLabel"), new Vector2(-260, 872), new Vector2(420, 50), 32, new Color(0.7f, 0.85f, 1f), "VÀNG HIỆN CÓ");
            StyleText(startPanel.Find("TotalGoldText"), new Vector2(-260, 812), new Vector2(420, 75), 58, new Color(1f, 0.86f, 0.15f), null);

            StyleText(startPanel.Find("HouseLevelText"), new Vector2(260, 842), new Vector2(420, 85), 48, new Color(0.35f, 0.96f, 0.85f), null);

            // Logo Game nổi bật có viền bóng 3D
            Transform titleT = startPanel.Find("TitleText");
            StyleText(titleT, new Vector2(0, 540), new Vector2(960, 220), 138, new Color(1f, 0.84f, 0.12f), "GOLD RUN");
            if (titleT != null) AddOutlineAndShadow(titleT.gameObject, new Color(0.55f, 0.25f, 0.02f, 1f), 6f);

            StyleText(startPanel.Find("MessageText"), new Vector2(0, 380), new Vector2(900, 80), 40, new Color(1f, 0.45f, 0.45f), null);

            // Xóa khung nền thừa HouseCardBg cũ nếu làm rối bố cục
            Transform oldCard = startPanel.Find("HouseCardBg");
            if (oldCard != null) DestroyImmediate(oldCard.gameObject);

            // --- CỤM 3 NÚT BẤM PHONG CÁCH GAME 3D NỔI KHỐI ---
            // 1. Nút XÂY NHÀ (Cam rực rỡ, căn giữa chữ hoàn hảo)
            StyleProButton(startPanel.Find("BuildHouseButton"), new Vector2(0, 80), new Vector2(740, 145),
                new Color(0.98f, 0.55f, 0.10f), new Color(0.65f, 0.28f, 0.02f), null, 46);

            // 2. Nút CỬA HÀNG & CHỌN NHÂN VẬT (Xanh dương ngọc)
            StyleProButton(startPanel.Find("OpenShopButton"), new Vector2(0, -115), new Vector2(740, 145),
                new Color(0.14f, 0.56f, 0.96f), new Color(0.05f, 0.25f, 0.55f), "CỬA HÀNG & NHÂN VẬT", 44);

            // 3. Nút CHƠI NGAY (To nhất, Xanh lá tươi nổi bật ở dưới cùng)
            StyleProButton(startPanel.Find("PlayButton"), new Vector2(0, -350), new Vector2(820, 195),
                new Color(0.15f, 0.82f, 0.36f), new Color(0.05f, 0.42f, 0.15f), "CHƠI NGAY", 72);
        }

        // 3. THIẾT KẾ LẠI SHOP PANEL (2 CỘT CÓ THANH CUỘN & NÚT ĐẸP)
        Transform shopPanel = canvasObj.transform.Find("ShopPanel");
        if (shopPanel != null)
        {
            RectTransform shopRect = shopPanel.GetComponent<RectTransform>();
            shopRect.anchorMin = Vector2.zero;
            shopRect.anchorMax = Vector2.one;
            shopRect.offsetMin = Vector2.zero;
            shopRect.offsetMax = Vector2.zero;

            Image shopBg = shopPanel.GetComponent<Image>();
            if (shopBg == null) shopBg = shopPanel.gameObject.AddComponent<Image>();
            shopBg.sprite = null;
            shopBg.color = new Color(0.06f, 0.10f, 0.20f, 1f);

            GridLayoutGroup oldGrid = shopPanel.GetComponent<GridLayoutGroup>();
            if (oldGrid != null) DestroyImmediate(oldGrid);

            Transform shopTitle = shopPanel.Find("ShopTitle");
            if (shopTitle == null)
            {
                GameObject tObj = new GameObject("ShopTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                tObj.transform.SetParent(shopPanel, false);
                shopTitle = tObj.transform;
            }
            shopTitle.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
            StyleText(shopTitle, new Vector2(-50, 830), new Vector2(780, 110), 56, new Color(1f, 0.85f, 0.2f), "CỬA HÀNG NHÂN VẬT");

            Transform closeBtn = shopPanel.Find("CloseShopButton");
            if (closeBtn != null)
            {
                LayoutElement le = closeBtn.GetComponent<LayoutElement>();
                if (le != null) DestroyImmediate(le);
                StyleProButton(closeBtn, new Vector2(430, 830), new Vector2(115, 115),
                    new Color(0.92f, 0.22f, 0.25f), new Color(0.5f, 0.08f, 0.1f), "X", 52);
            }

            Transform scrollArea = shopPanel.Find("ScrollArea");
            Transform content = null;
            if (scrollArea == null)
            {
                GameObject saObj = new GameObject("ScrollArea", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
                saObj.transform.SetParent(shopPanel, false);
                RectTransform saRect = saObj.GetComponent<RectTransform>();
                saRect.anchorMin = new Vector2(0.5f, 0.5f);
                saRect.anchorMax = new Vector2(0.5f, 0.5f);
                saRect.anchoredPosition = new Vector2(0, -60);
                saRect.sizeDelta = new Vector2(960, 1580);
                saObj.GetComponent<Image>().color = new Color(1, 1, 1, 0.04f);
                saObj.GetComponent<Mask>().showMaskGraphic = false;

                GameObject cObj = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
                cObj.transform.SetParent(saObj.transform, false);
                RectTransform cRect = cObj.GetComponent<RectTransform>();
                cRect.anchorMin = new Vector2(0.5f, 1f);
                cRect.anchorMax = new Vector2(0.5f, 1f);
                cRect.pivot = new Vector2(0.5f, 1f);
                cRect.anchoredPosition = Vector2.zero;
                cRect.sizeDelta = new Vector2(940, 1580);

                ScrollRect sr = saObj.GetComponent<ScrollRect>();
                sr.content = cRect;
                sr.horizontal = false;
                sr.vertical = true;
                sr.scrollSensitivity = 40f;
                content = cObj.transform;
            }
            else
            {
                content = scrollArea.Find("Content");
            }

            GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(440, 160);
            grid.spacing = new Vector2(26, 26);
            grid.padding = new RectOffset(15, 15, 20, 20);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (int i = 0; i < 20; i++)
            {
                Transform btn = shopPanel.Find("Btn_Char_" + i);
                if (btn == null && content != null) btn = content.Find("Btn_Char_" + i);
                if (btn != null)
                {
                    btn.SetParent(content, false);
                    Image btnImg = btn.GetComponent<Image>();
                    if (btnImg != null)
                    {
                        btnImg.sprite = null;
                        btnImg.color = new Color(0.16f, 0.26f, 0.48f, 1f);
                    }
                    AddOutlineAndShadow(btn.gameObject, new Color(0.06f, 0.11f, 0.22f, 1f), 4f);

                    TMP_Text lbl = btn.GetComponentInChildren<TMP_Text>();
                    if (lbl != null)
                    {
                        RectTransform lRect = lbl.GetComponent<RectTransform>();
                        lRect.anchorMin = Vector2.zero;
                        lRect.anchorMax = Vector2.one;
                        lRect.offsetMin = new Vector2(15, 10);
                        lRect.offsetMax = new Vector2(-15, -10);
                        lbl.alignment = TextAlignmentOptions.Center;
                        lbl.fontSize = 36;
                        lbl.color = Color.white;
                        lbl.fontStyle = FontStyles.Bold;
                    }
                }
            }

            shopPanel.gameObject.SetActive(false);
        }
        EditorUtility.SetDirty(canvasObj);
        Debug.Log("Đã cập nhật giao diện Menu tách biệt hoàn toàn & Nút bấm 3D!");
    }
    private static void CreateBanner(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            obj.transform.SetAsFirstSibling();
            t = obj.transform;
        }
        RectTransform rt = (RectTransform)t.GetComponent(typeof(RectTransform));
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = (Image)t.GetComponent(typeof(Image));
        img.sprite = null;
        img.color = color;
    }

    private static void StyleText(Transform t, Vector2 pos, Vector2 size, float fontSize, Color color, string overrideText)
    {
        if (t == null) return;
        RectTransform rt = (RectTransform)t.GetComponent(typeof(RectTransform));
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TMP_Text tmp = (TMP_Text)t.GetComponent(typeof(TMP_Text));
        if (tmp != null)
        {
            if (overrideText != null) tmp.text = overrideText;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
        }
    }

    private static void StyleProButton(Transform t, Vector2 pos, Vector2 size, Color bgColor, Color borderColor, string overrideText, float fontSize)
    {
        if (t == null) return;
        RectTransform rt = (RectTransform)t.GetComponent(typeof(RectTransform));
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = (Image)t.GetComponent(typeof(Image));
        if (img != null)
        {
            img.sprite = null;
            img.color = bgColor;
        }

        AddOutlineAndShadow(t.gameObject, borderColor, 5f);

        TMP_Text tmp = (TMP_Text)t.GetComponentInChildren(typeof(TMP_Text));
        if (tmp != null)
        {
            RectTransform textRect = (RectTransform)tmp.GetComponent(typeof(RectTransform));
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(20, 10);
            textRect.offsetMax = new Vector2(-20, -10);

            if (overrideText != null) tmp.text = overrideText;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
        }
    }

    private static void AddOutlineAndShadow(GameObject obj, Color borderColor, float thickness)
    {
        Outline outline = (Outline)obj.GetComponent(typeof(Outline));
        if (outline == null) outline = (Outline)obj.AddComponent(typeof(Outline));
        outline.effectColor = borderColor;
        outline.effectDistance = new Vector2(thickness, -thickness);

        Shadow shadow = (Shadow)obj.GetComponent(typeof(Shadow));
        if (shadow == null) shadow = (Shadow)obj.AddComponent(typeof(Shadow));
        shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
        shadow.effectDistance = new Vector2(0f, -10f);
    }
}