using TMPro;
using UnityEngine;

/// <summary>
/// Hiển thị ngôi nhà ở màn hình chính: số tầng hiện ra bằng HouseLevel,
/// và xử lý nút "Xây nhà" (gọi GameManager.TryUpgradeHouse).
/// </summary>
public class HouseView : MonoBehaviour
{
    [Header("House")]
    [SerializeField] private GameObject[] floors;
    [SerializeField] private Transform roof;
    [SerializeField] private float floorHeight = 1.3f;

    [Header("UI (tùy chọn)")]
    [SerializeField] private TMP_Text upgradeLabel;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float messageDuration = 2f;

    private int lastLevel = -1;
    private float messageTimer;

    private void Start()
    {
        if (messageText != null)
        {
            messageText.text = string.Empty;
        }

        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            Refresh(gm.HouseLevel);
        }
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.HouseLevel != lastLevel)
        {
            Refresh(gm.HouseLevel);
        }

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f && messageText != null)
            {
                messageText.text = string.Empty;
            }
        }
    }

    /// <summary>Gắn vào onClick của nút "Xây nhà".</summary>
    public void OnBuildButtonClicked()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null)
        {
            return;
        }

        int maxFloors = floors != null ? floors.Length : 1;
        if (gm.HouseLevel >= maxFloors)
        {
            ShowMessage("Nhà đã xây xong!");
            return;
        }

        int cost = gm.GetHouseUpgradeCost();
        if (gm.TryUpgradeHouse())
        {
            ShowMessage("Đã xây nhà lên cấp " + gm.HouseLevel + "!");
            Refresh(gm.HouseLevel);
        }
        else
        {
            ShowMessage("Không đủ vàng! Cần " + cost + " vàng.");
        }
    }

    private void Refresh(int level)
    {
        lastLevel = level;

        int count = floors != null ? floors.Length : 0;
        int built = Mathf.Clamp(level, 1, Mathf.Max(1, count));

        for (int i = 0; i < count; i++)
        {
            if (floors[i] != null)
            {
                floors[i].SetActive(i < built);
            }
        }

        if (roof != null)
        {
            Vector3 position = roof.localPosition;
            position.y = floorHeight * built;
            roof.localPosition = position;
        }

        if (upgradeLabel != null)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || level >= count)
            {
                upgradeLabel.text = "NHÀ ĐÃ XONG";
            }
            else
            {
                upgradeLabel.text = "XÂY NHÀ\n" + gm.GetHouseUpgradeCost() + " vàng";
            }
        }
    }

    private void ShowMessage(string message)
    {
        if (messageText == null)
        {
            return;
        }

        messageText.text = message;
        messageTimer = messageDuration;
    }

    /// <summary>Dùng bởi AutoProjectBuilder.</summary>
    public void Configure(GameObject[] floorObjects, Transform roofTransform, float height)
    {
        floors = floorObjects;
        roof = roofTransform;
        floorHeight = height;
    }

    /// <summary>Dùng bởi AutoProjectBuilder.</summary>
    public void SetTexts(TMP_Text upgradeButtonLabel, TMP_Text message)
    {
        upgradeLabel = upgradeButtonLabel;
        messageText = message;
    }
}
