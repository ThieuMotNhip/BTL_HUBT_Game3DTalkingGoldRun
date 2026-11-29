using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class ShopAutoLinker : EditorWindow
{
    [MenuItem("Tools/Auto Setup Character Shop")]
    public static void SetupShop()
    {
        GameObject playerObj = GameObject.Find("Player");
        GameObject canvasObj = GameObject.Find("GoldRunCanvas");

        if (playerObj == null || canvasObj == null)
        {
            Debug.LogError("Không tìm thấy Player hoặc GoldRunCanvas!");
            return;
        }

        // 1. Lấy danh sách tất cả nhân vật con có gắn SimpleChibiAnimator trong Player
        List<GameObject> charModels = new List<GameObject>();
        foreach (Transform child in playerObj.transform)
        {
            if (child.GetComponent(typeof(SimpleChibiAnimator)) != null)
            {
                charModels.Add(child.gameObject);
            }
        }

        if (charModels.Count == 0)
        {
            Debug.LogError("Chưa có nhân vật nào trong Player được gắn SimpleChibiAnimator!");
            return;
        }

        // 2. Gắn hoặc lấy CharacterShopManager trên GoldRunCanvas
        CharacterShopManager shopMgr = (CharacterShopManager)canvasObj.GetComponent(typeof(CharacterShopManager));
        if (shopMgr == null) shopMgr = (CharacterShopManager)canvasObj.AddComponent(typeof(CharacterShopManager));

        shopMgr.playerController = (PlayerController)playerObj.GetComponent(typeof(PlayerController));

        // Tìm TotalGoldText để đồng bộ hiển thị vàng
        Transform totalGoldT = FindDeep(canvasObj.transform, "TotalGoldText");
        if (totalGoldT != null) shopMgr.bankGoldText = (TMP_Text)totalGoldT.GetComponent(typeof(TMP_Text));

        // 3. Tự động tạo danh sách ShopSlot và nối với các nút Btn_Char_0, 1, 2...
        shopMgr.characterSlots = new CharacterShopManager.ShopSlot[charModels.Count];

        for (int i = 0; i < charModels.Count; i++)
        {
            // Bật nhân vật 0 (gốc), tắt các nhân vật còn lại
            charModels[i].SetActive(i == 0);

            Transform btnT = FindDeep(canvasObj.transform, "Btn_Char_" + i);
            Button btn = btnT != null ? (Button)btnT.GetComponent(typeof(Button)) : null;
            TMP_Text lbl = btnT != null ? (TMP_Text)btnT.GetComponentInChildren(typeof(TMP_Text)) : null;

            shopMgr.characterSlots[i] = new CharacterShopManager.ShopSlot
            {
                characterName = FormatVietnameseName(charModels[i].name),
                characterModel = charModels[i],
                price = i * 200, // Nhân vật 0 giá 0, sau đó tăng dần 200, 400, 600...
                actionButton = btn,
                buttonLabel = lbl
            };

            if (lbl != null)
            {
                lbl.text = i == 0
                    ? shopMgr.characterSlots[i].characterName + "\n[ ĐANG DÙNG ]"
                    : shopMgr.characterSlots[i].characterName + "\n" + (i * 200) + " VÀNG";
            }
        }

        EditorUtility.SetDirty(canvasObj);
        EditorUtility.SetDirty(playerObj);
        Debug.Log($"Đã tự động kết nối thành công {charModels.Count} nhân vật vào Cửa hàng!");
    }

    private static string FormatVietnameseName(string rawName)
    {
        switch (rawName)
        {
            case "RabbitGardener": return "Thỏ Làm Vườn";
            case "GreenScarfPenguin": return "Chim Cánh Cụt";
            case "FrogRanger": return "Ếch Kiểm Lâm";
            case "RedSweaterBunny": return "Thỏ Áo Đỏ";
            case "PurpleOverallsFrog": return "Ếch Yếm Tím";
            case "YellowRaincoatBunny": return "Thỏ Áo Mưa";
            case "ArcticBear": return "Gấu Bắc Cực";
            case "BrownBear": return "Gấu Nâu";
            case "DeerWarden": return "Hươu Rừng";
            case "FoxMechanic": return "Cáo Thợ Máy";
            case "FrogExplorer": return "Ếch Thám Hiểm";
            case "FrogRanger2": return "Ếch Chiến Binh";
            case "PenguinPilot": return "Phi Công Cánh Cụt";
            case "RaccoonScout": return "Gấu Mèo Trinh Sát";
            default: return rawName;
        }
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
