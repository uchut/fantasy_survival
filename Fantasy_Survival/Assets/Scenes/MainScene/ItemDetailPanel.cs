using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 아이템 세부 정보 패널을 관리합니다.
/// 이 스크립트를 'itemSelectPanel' 프리팹/오브젝트에 붙여주세요.
/// </summary>
public class ItemDetailPanel : MonoBehaviour {
    [Header("UI 연결 (패널 내부)")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private Image gradeFrame;
    [SerializeField] private Image background;
    [SerializeField] private TextMeshProUGUI itemCountText;
    [SerializeField] private TextMeshProUGUI itemPrice;
    [SerializeField] private TextMeshProUGUI itemName;
    [SerializeField] private TextMeshProUGUI itemStatLabel;
    [SerializeField] private TextMeshProUGUI itemStatValue;
    [SerializeField] private Button equipButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Button sellButton;


    private SpineCombineSkins_ManualIconMapping currentItemData;
    private SpineCombineSkins playerSpine;

    private InventoryUI inventoryUIRef;
    private bool isEquipping = false;
    private ItemGrade currentItemGrade;

    [Header("외부 패널 연결")]
    [Tooltip("장착 상태를 실시간으로 업데이트할 EquipmentPanel")]
    [SerializeField] private EquipmentPanel equipmentPanel;

    // (필요시 아이콘 이미지, 등급 프레임 등도 여기에 추가)
    void Start() {
        if (equipButton != null)
            equipButton.onClick.AddListener(OnClickEquipButton);
        if (exitButton != null)
            exitButton.onClick.AddListener(OnClickExitBtn);
        if (sellButton != null)
            sellButton.onClick.AddListener(OnClickSellButton);
        playerSpine = FindFirstObjectByType<SpineCombineSkins>();
        if (equipmentPanel == null) {
            equipmentPanel = FindFirstObjectByType<EquipmentPanel>();
        }
        if (equipmentPanel == null) {
            Debug.LogWarning("ItemDetailPanel에 EquipmentPanel이 연결되지 않았습니다. 장착 아이콘이 실시간 갱신되지 않습니다.");
        }
    }


    /// <summary>
    /// InventoryUI가 호출: 아이템 데이터를 받아와 패널을 켭니다.
    /// </summary>
    public void ShowPanel(string itemSkinName, int itemCount, Color bgColor, InventoryUI inventoryUI) {
        this.inventoryUIRef = inventoryUI;

        // (1. ItemDataManager에서 데이터 가져오기)
        SpineCombineSkins_ManualIconMapping manualData = FindManualData(itemSkinName);
        if (manualData == null) {
            manualData = new SpineCombineSkins_ManualIconMapping { skinName = itemSkinName };
        }
        this.currentItemData = manualData;
        ItemGrade grade = ItemDataManager.Instance.GetGradeForSkin(itemSkinName);
        JobType job = ItemDataManager.Instance.GetJobForSkin(itemSkinName);
        this.currentItemGrade = grade;
        // (2. 아이콘/프레임 가져오기)
        string category = ItemDataManager.GetCategoryFromSkinName(itemSkinName);
        Sprite icon = ItemDataManager.Instance.GetIconForSkin(category, itemSkinName);
        Sprite frame = ItemDataManager.Instance.GetFrameForGrade(grade);
        if (icon == null) icon = ItemDataManager.Instance.GenerateSpriteFromSkin(itemSkinName);

        // (3. 데이터로 UI 채우기 - 수정됨)
        itemName.text = manualData.GetDisplayName(itemSkinName);
        itemPrice.text = manualData.GetPrice(grade).ToString();
        itemStatLabel.text = manualData.GetStatLabel(grade, job);
        itemStatValue.text = manualData.GetStatValueText(grade, job);

        // (신규) 아이콘, 프레임, 배경색, 개수 적용
        if (itemIcon != null) { itemIcon.sprite = icon; itemIcon.enabled = (icon != null); }
        if (gradeFrame != null) { gradeFrame.sprite = frame; gradeFrame.enabled = (frame != null); }
        if (background != null) { background.color = bgColor; }
        if (itemCountText != null) { itemCountText.text = itemCount.ToString(); }

        // (4. "Equip" 버튼 활성화/비활성화)
        if (equipButton != null) {
            JobType playerJob = (JobType)PlayerPrefs.GetInt(PrefKeys.Job, (int)JobType.Warrior);
            bool canEquip = (job == JobType.All || job == playerJob);
            equipButton.interactable = canEquip;
        }

        gameObject.SetActive(true);
    }


    public void OnClickEquipButton() {
        if (isEquipping) return;
        if (playerSpine == null) {
            playerSpine = FindFirstObjectByType<SpineCombineSkins>();
            if (playerSpine == null) {
                Debug.LogError("씬에서 'SpineCombineSkins'를 찾을 수 없습니다!");
                return;
            }
        }
        if (currentItemData == null || InventoryManager.Instance == null || inventoryUIRef == null) return;

        isEquipping = true;
        string newItemSkinName = currentItemData.skinName;
        string itemCategory = GetCategoryFromSkinName(newItemSkinName);
        string oldItemSkinName = playerSpine.GetEquippedSkinName(itemCategory);

        // 1. (데이터) 인벤토리에서 새 아이템 1개 '데이터' 제거
        InventoryManager.Instance.RemoveItem(newItemSkinName, 1);

        // 2. (UI) 인벤토리 UI에서 새 아이템 '슬롯' 제거
        inventoryUIRef.ManuallyRemoveSlot(newItemSkinName);

        if (!string.IsNullOrEmpty(oldItemSkinName)) {
            // 3. (데이터) 인벤토리에 이전 아이템 1개 '데이터' 추가
            InventoryManager.Instance.AddItem(oldItemSkinName, 1);

            // 4. (UI) 인벤토리 UI에 이전 아이템 '슬롯' 추가
            // (InventoryManager에서 최신 데이터를 다시 가져옴)
            InventoryItemData oldItemData = InventoryManager.Instance.playerInventory.Find(item => item.skinName == oldItemSkinName);
            if (oldItemData != null) {
                inventoryUIRef.ManuallyAddItemSlot(oldItemData);
            }
        }

        // 캐릭터 스킨 적용 및 UI 업데이트
        playerSpine.ApplySkin(newItemSkinName);
        if (equipmentPanel != null) {
            equipmentPanel.UpdateEquipmentDisplay();
        }
        // 패널 닫기
        OnClickExitBtn();

        Invoke(nameof(ResetEquipLock), 0.5f);
    }

    private void ResetEquipLock() {
        isEquipping = false;
    }

    public void OnClickExitBtn() {
        gameObject.SetActive(false);
        if (inventoryUIRef != null) {
            inventoryUIRef.RefreshInventoryUI();
        }
    }

    public void OnClickSellButton() {
        // (장착 중이거나, 필요한 매니저가 없으면 중단)
        if (isEquipping || currentItemData == null || InventoryManager.Instance == null) {
            return;
        }

        // 1. 아이템의 자동 계산된 가격을 가져옴
        int sellPrice = currentItemData.GetPrice(this.currentItemGrade);
        string skinName = currentItemData.skinName;

        // 2. (직접 수정) PlayerPrefs에서 골드 가져오기
        int currentGold = PlayerPrefs.GetInt(PrefKeys.Gold, 0);

        // 3. (직접 수정) 골드 추가 및 저장
        currentGold += sellPrice;
        PlayerPrefs.SetInt(PrefKeys.Gold, currentGold);
        PlayerPrefs.Save();

        // 4. (직접 갱신) ControlText UI 갱신 (PlayerStatManager가 없으므로)
        if (ControlText.Instance != null) {
            ControlText.Instance.UpdateAllText();
        }

        // 5. 인벤토리에서 아이템 1개 제거
        InventoryManager.Instance.RemoveItem(skinName, 1);

        Debug.Log($"아이템 판매: {skinName}, +{sellPrice} Gold. (총 골드: {currentGold})");
        OnClickExitBtn();
    }

    private SpineCombineSkins_ManualIconMapping FindManualData(string skinName) {
        foreach (var category in ItemDataManager.Instance.GetAllCategoryData()) {
            foreach (var mapping in category.manualIcons) {
                if (mapping.skinName == skinName) {
                    return mapping;
                }
            }
        }
        return null;
    }

    private string GetCategoryFromSkinName(string skinName) {
        if (skinName.StartsWith("HAIR/", System.StringComparison.OrdinalIgnoreCase)) return "hair";
        if (skinName.StartsWith("HEAD/", System.StringComparison.OrdinalIgnoreCase)) return "head";
        if (skinName.StartsWith("BODY/", System.StringComparison.OrdinalIgnoreCase)) return "body";
        if (skinName.StartsWith("RIGHTHAND/", System.StringComparison.OrdinalIgnoreCase)) return "righthand";
        return "unknown";
    }


}