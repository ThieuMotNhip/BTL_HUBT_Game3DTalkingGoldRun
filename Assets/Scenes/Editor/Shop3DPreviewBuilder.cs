using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class Shop3DPreviewBuilder : EditorWindow
{
    [MenuItem("Tools/Setup 3D Character Preview & PC Layout")]
    public static void BuildPreviewAndPCUI()
    {
        GameObject canvasObj = GameObject.Find("GoldRunCanvas");
        if (canvasObj == null) return;

        // 1. TẠO RENDER TEXTURE & SÂN KHẤU 3D
        if (!AssetDatabase.IsValidFolder("Assets/GoldRun/UI"))
        {
            if (!AssetDatabase.IsValidFolder("Assets/GoldRun")) AssetDatabase.CreateFolder("Assets", "GoldRun");
            AssetDatabase.CreateFolder("Assets/GoldRun", "UI");
        }

        string rtPath = "Assets/GoldRun/UI/CharacterPreviewRT.renderTexture";
        RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
        if (rt == null)
        {
            rt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            AssetDatabase.CreateAsset(rt, rtPath);
        }

        GameObject stage = GameObject.Find("CharacterPreviewStage");
        if (stage == null) stage = new GameObject("CharacterPreviewStage");
        stage.transform.position = new Vector3(0, -50f, 0);

        Transform camT = stage.transform.Find("PreviewCamera");
        if (camT == null)
        {
            GameObject camObj = new GameObject("PreviewCamera", typeof(Camera));
            camObj.transform.SetParent(stage.transform, false);
            camT = camObj.transform;
        }
        // Đặt camera lùi ra 3.2m để nhìn trọn từ đầu đến chân nhân vật
        camT.localPosition = new Vector3(0f, 0.9f, 3.2f);
        camT.localRotation = Quaternion.Euler(5f, 180f, 0f);

        Camera previewCam = (Camera)camT.GetComponent(typeof(Camera));
        previewCam.clearFlags = CameraClearFlags.SolidColor;
        previewCam.backgroundColor = new Color(0.08f, 0.14f, 0.28f, 1f);
        previewCam.targetTexture = rt;

        Transform lightT = stage.transform.Find("PreviewLight");
        if (lightT == null)
        {
            GameObject lObj = new GameObject("PreviewLight", typeof(Light));
            lObj.transform.SetParent(stage.transform, false);
            lightT = lObj.transform;
        }
        Light previewLight = (Light)lightT.GetComponent(typeof(Light));
        previewLight.type = LightType.Directional;
        previewLight.intensity = 1.4f;
        lightT.localRotation = Quaternion.Euler(30f, -150f, 0f);

        // 2. DỰNG KHUNG XEM TRƯỚC + TÊN + NÚT MUA BÊN TRÁI SHOP PANEL
        Transform shopPanel = canvasObj.transform.Find("ShopPanel");
        if (shopPanel != null)
        {
            // Khung ảnh 3D thu gọn chiều cao để chừa chỗ cho Tên và nút MUA ở dưới
            Transform previewBox = shopPanel.Find("Preview3DBox");
            if (previewBox == null)
            {
                GameObject pbObj = new GameObject("Preview3DBox", typeof(RectTransform), typeof(RawImage), typeof(Outline));
                pbObj.transform.SetParent(shopPanel, false);
                previewBox = pbObj.transform;
            }
            RectTransform pbRect = (RectTransform)previewBox;
            pbRect.anchorMin = new Vector2(0.5f, 0.5f);
            pbRect.anchorMax = new Vector2(0.5f, 0.5f);
            pbRect.anchoredPosition = new Vector2(-560, 55);
            pbRect.sizeDelta = new Vector2(540, 520);

            RawImage rawImg = (RawImage)previewBox.GetComponent(typeof(RawImage));
            rawImg.texture = rt;

            // Dòng tên nhân vật đang xem trước
            Transform pNameT = shopPanel.Find("PreviewCharName");
            if (pNameT == null)
            {
                GameObject nObj = new GameObject("PreviewCharName", typeof(RectTransform), typeof(TextMeshProUGUI));
                nObj.transform.SetParent(shopPanel, false);
                pNameT = nObj.transform;
            }
            RectTransform nRect = (RectTransform)pNameT;
            nRect.anchorMin = new Vector2(0.5f, 0.5f);
            nRect.anchorMax = new Vector2(0.5f, 0.5f);
            nRect.anchoredPosition = new Vector2(-560, -245);
            nRect.sizeDelta = new Vector2(540, 60);
            TMP_Text nTmp = (TMP_Text)pNameT.GetComponent(typeof(TMP_Text));
            nTmp.alignment = TextAlignmentOptions.Center;
            nTmp.fontSize = 38;
            nTmp.color = new Color(1f, 0.88f, 0.25f);
            nTmp.fontStyle = FontStyles.Bold;

            // Nút MUA / CHỌN chính nằm dưới cùng bên trái
            Transform mainBtnT = shopPanel.Find("MainShopActionButton");
            if (mainBtnT == null)
            {
                GameObject bObj = new GameObject("MainShopActionButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
                bObj.transform.SetParent(shopPanel, false);
                mainBtnT = bObj.transform;

                GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtObj.transform.SetParent(mainBtnT, false);
            }
            RectTransform bRect = (RectTransform)mainBtnT;
            bRect.anchorMin = new Vector2(0.5f, 0.5f);
            bRect.anchorMax = new Vector2(0.5f, 0.5f);
            bRect.anchoredPosition = new Vector2(-560, -340);
            bRect.sizeDelta = new Vector2(540, 105);

            TMP_Text bTmp = (TMP_Text)mainBtnT.GetComponentInChildren(typeof(TMP_Text));
            if (bTmp != null)
            {
                RectTransform tr = (RectTransform)bTmp.GetComponent(typeof(RectTransform));
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = Vector2.zero;
                tr.offsetMax = Vector2.zero;
                bTmp.alignment = TextAlignmentOptions.Center;
                bTmp.fontSize = 34;
                bTmp.color = Color.white;
                bTmp.fontStyle = FontStyles.Bold;
            }

            // Tự động nối vào CharacterShopManager
            CharacterShopManager shopMgr = (CharacterShopManager)canvasObj.GetComponent(typeof(CharacterShopManager));
            if (shopMgr != null)
            {
                shopMgr.mainActionButton = (Button)mainBtnT.GetComponent(typeof(Button));
                shopMgr.mainActionLabel = bTmp;
                shopMgr.previewNameText = nTmp;
            }
        }

        EditorUtility.SetDirty(canvasObj);
        AssetDatabase.SaveAssets();
        Debug.Log("Đã cập nhật khung Xem Trước 3D & Nút Mua riêng biệt!");
    }
}
