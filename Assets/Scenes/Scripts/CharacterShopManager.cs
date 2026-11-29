using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CharacterShopManager : MonoBehaviour
{
    [Serializable]
    public class ShopSlot
    {
        public string characterName;
        public GameObject characterModel;
        public int price;
        public Button actionButton;
        public TMP_Text buttonLabel;
    }

    [Header("Shop Config")]
    public ShopSlot[] characterSlots;
    public TMP_Text bankGoldText;
    public PlayerController playerController;

    [Header("Main Action Button")]
    public Button mainActionButton;
    public TMP_Text mainActionLabel;
    public TMP_Text previewNameText;

    private int equippedIndex = 0;
    private int previewIndex = 0;
    private GameObject currentPreviewClone;

    private void Start()
    {
        PlayerPrefs.SetInt("UnlockedChar_0", 1);
        equippedIndex = PlayerPrefs.GetInt("SelectedCharIndex", 0);
        previewIndex = equippedIndex;

        for (int i = 0; i != characterSlots.Length; i++)
        {
            int index = i;
            if (characterSlots[i].actionButton != null)
            {
                characterSlots[i].actionButton.onClick.RemoveAllListeners();
                characterSlots[i].actionButton.onClick.AddListener(() => SelectToPreview(index));
            }
        }

        if (mainActionButton != null)
        {
            mainActionButton.onClick.RemoveAllListeners();
            mainActionButton.onClick.AddListener(OnMainActionClicked);
        }

        EquipCharacter(equippedIndex);
        SelectToPreview(equippedIndex);
    }

    private void Update()
    {
        if (currentPreviewClone != null)
        {
            currentPreviewClone.transform.Rotate(0f, 45f * Time.unscaledDeltaTime, 0f);
        }
    }

    public void SelectToPreview(int index)
    {
        previewIndex = index;
        Show3DPreview(characterSlots[index].characterModel);
        UpdateShopUI();
    }

    public void OnMainActionClicked()
    {
        bool unlocked = PlayerPrefs.GetInt("UnlockedChar_" + previewIndex, 0) == 1;

        if (unlocked)
        {
            equippedIndex = previewIndex;
            PlayerPrefs.SetInt("SelectedCharIndex", equippedIndex);
            PlayerPrefs.Save();
            EquipCharacter(equippedIndex);
            UpdateShopUI();
        }
        else
        {
            int price = characterSlots[previewIndex].price;
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.TrySpendGold(price))
                {
                    PlayerPrefs.SetInt("UnlockedChar_" + previewIndex, 1);
                    equippedIndex = previewIndex;
                    PlayerPrefs.SetInt("SelectedCharIndex", equippedIndex);
                    PlayerPrefs.Save();
                    EquipCharacter(equippedIndex);
                    UpdateShopUI();
                }
            }
        }
    }

    private void EquipCharacter(int index)
    {
        for (int i = 0; i != characterSlots.Length; i++)
        {
            if (characterSlots[i].characterModel != null)
            {
                characterSlots[i].characterModel.SetActive(i == index);
            }
        }

        if (playerController != null)
        {
            playerController.RefreshCharacterVisual();
        }
    }

    private void Show3DPreview(GameObject sourceModel)
    {
        if (currentPreviewClone != null)
        {
            Destroy(currentPreviewClone);
        }

        GameObject stage = GameObject.Find("CharacterPreviewStage");
        if (stage == null) return;
        if (sourceModel == null) return;

        currentPreviewClone = Instantiate(sourceModel, stage.transform);
        currentPreviewClone.SetActive(true);
        currentPreviewClone.transform.localPosition = Vector3.zero;
        currentPreviewClone.transform.localRotation = Quaternion.identity;

        SimpleChibiAnimator anim = (SimpleChibiAnimator)currentPreviewClone.GetComponent(typeof(SimpleChibiAnimator));
        if (anim != null)
        {
            anim.enabled = false;
        }
    }

    public void UpdateShopUI()
    {
        int goldNow = 0;
        if (GameManager.Instance != null)
        {
            goldNow = GameManager.Instance.TotalGold;
        }

        if (bankGoldText != null)
        {
            bankGoldText.text = goldNow.ToString();
        }

        for (int i = 0; i != characterSlots.Length; i++)
        {
            bool unlocked = PlayerPrefs.GetInt("UnlockedChar_" + i, 0) == 1;
            TMP_Text lbl = characterSlots[i].buttonLabel;
            Image btnImg = null;
            if (characterSlots[i].actionButton != null)
            {
                btnImg = (Image)characterSlots[i].actionButton.GetComponent(typeof(Image));
            }

            if (lbl == null) continue;

            string status = characterSlots[i].price + " VÀNG";
            if (i == equippedIndex)
            {
                status = "[ ĐANG DÙNG ]";
            }
            else if (unlocked)
            {
                status = "[ ĐÃ SỞ HỮU ]";
            }

            lbl.text = characterSlots[i].characterName + Environment.NewLine + status;

            if (btnImg != null)
            {
                if (i == previewIndex)
                {
                    btnImg.color = new UnityEngine.Color(0.25f, 0.45f, 0.75f, 1f);
                }
                else if (i == equippedIndex)
                {
                    btnImg.color = new UnityEngine.Color(0.14f, 0.52f, 0.30f, 1f);
                }
                else
                {
                    btnImg.color = new UnityEngine.Color(0.14f, 0.20f, 0.34f, 1f);
                }
            }
        }

        ShopSlot current = characterSlots[previewIndex];
        bool isCurrentUnlocked = PlayerPrefs.GetInt("UnlockedChar_" + previewIndex, 0) == 1;

        if (previewNameText != null)
        {
            previewNameText.text = current.characterName;
        }

        if (mainActionLabel == null) return;
        if (mainActionButton == null) return;

        Image mainImg = (Image)mainActionButton.GetComponent(typeof(Image));

        if (previewIndex == equippedIndex)
        {
            mainActionLabel.text = "ĐANG SỬ DỤNG";
            mainActionButton.interactable = false;
            if (mainImg != null) mainImg.color = new UnityEngine.Color(0.25f, 0.32f, 0.42f, 1f);
        }
        else if (isCurrentUnlocked)
        {
            mainActionLabel.text = "CHỌN NHÂN VẬT NÀY";
            mainActionButton.interactable = true;
            if (mainImg != null) mainImg.color = new UnityEngine.Color(0.15f, 0.65f, 0.95f, 1f);
        }
        else
        {
            bool canAfford = Mathf.Max(goldNow, current.price) == goldNow;
            if (canAfford)
            {
                mainActionLabel.text = "MUA NGAY (" + current.price + " VÀNG)";
                mainActionButton.interactable = true;
                if (mainImg != null) mainImg.color = new UnityEngine.Color(0.15f, 0.78f, 0.36f, 1f);
            }
            else
            {
                mainActionLabel.text = "KHÔNG ĐỦ VÀNG (" + current.price + ")";
                mainActionButton.interactable = false;
                if (mainImg != null) mainImg.color = new UnityEngine.Color(0.55f, 0.22f, 0.22f, 1f);
            }
        }
    }
}
