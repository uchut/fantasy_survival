using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using static Spine.Unity.Examples.MixAndMatchSkinsExample;
using System.Linq;
using System.Collections;

public class InventoryUI : MonoBehaviour {
    [Header("공용 데이터베이스")]
    [SerializeField] private ItemDatabase itemDatabase;

    [Header("UI 연결")]
    public GameObject itemSlotPrefab;
    public Transform gridContentParent;
    public TMP_Text totalItemCountText;

    [Header("아이템 정보 패널 연결")]
    [SerializeField] private Button selectButton;
    [SerializeField] private ItemDetailPanel detailPanel;
    
    private Dictionary<ItemGrade, Color> gradeColors;
    private Color defaultSlotColor;
    private ItemType currentFilterType = ItemType.All;

    private List<ItemSlot> spawnedSlots = new List<ItemSlot>();
    private ItemSlot currentlySelectedSlot = null;
    private string currentlySelectedSkinName = null;

    private bool isRefreshing = false;

    void Awake() {
        InitializeGradeColors(); // 색상 초기화

        if (itemSlotPrefab == null || gridContentParent == null) {
            Debug.LogError("ItemSlot Prefab 또는 Grid Content Parent가 연결되지 않았습니다!");
            this.enabled = false;
            return;
        }
        if (selectButton != null) {
            selectButton.onClick.AddListener(OnSelectButtonPressed);
            selectButton.interactable = false; // 처음에는 비활성화
        }
        if (detailPanel != null) {
            detailPanel.gameObject.SetActive(false); // ⬅️ 패널이 켜져있으면 끈다
        }
    }

    void OnEnable() {
        // 패널이 켜질 때마다 인벤토리 UI를 새로고침
        RefreshInventoryUI();
    }

    void OnDisable() {
        // 패널이 꺼질 때 이벤트 구독 해제 (메모리 누수 방지)
        if (InventoryManager.Instance != null) {
            InventoryManager.Instance.OnInventoryChanged -= RefreshInventoryUI;
        }
    }
    public void ManuallyRemoveSlot(string skinName) {
        // 1. 파괴할 슬롯 찾기
        ItemSlot slotToDestroy = spawnedSlots.Find(s => s.ItemData != null && s.ItemData.skinName == skinName);

        if (slotToDestroy != null) {
            // 2. 리스트에서 제거
            spawnedSlots.Remove(slotToDestroy);

            // 3. 오브젝트 파괴
            Destroy(slotToDestroy.gameObject);

            // 4. 빈 슬롯 1개 추가
            AddOneEmptySlot();

            // 5. 아이템 카운트 즉시 갱신
            UpdateTotalItemCount();
        }
    }
    // --- ▲ ---

    // --- ▼ 2. 외부에서 슬롯을 '추가'할 때 호출하는 새 함수 ▼ ---
    /// <summary>
    /// ItemDetailPanel이 호출: 장착 해제된 아이템을 UI에 즉시 추가합니다.
    /// (이 함수는 PopulateInventoryGrid의 일부 로직을 가져옴)
    /// </summary>
    public void ManuallyAddItemSlot(InventoryItemData itemData) {
        if (itemData == null) return;

        // (필터링 로직: 현재 필터와 맞지 않으면 UI에 추가하지 않음)
        if (currentFilterType != ItemType.All && itemData.itemType != currentFilterType) {
            // 필터와 맞지 않으므로 UI에는 추가하지 않지만, 카운트는 갱신
            UpdateTotalItemCount();
            return;
        }

        // 1. 빈 슬롯이 있는지 확인
        ItemSlot emptySlot = spawnedSlots.Find(s => s.ItemData == null);

        if (emptySlot != null) {
            // 2. 빈 슬롯이 있다면, 그 슬롯을 재활용 (오브젝트 파괴/생성 안 함)
            UpdateSlotUI(emptySlot, itemData);
        } else {
            // 3. 빈 슬롯이 없다면, 새 슬롯을 생성
            // (이 경우는 PopulateInventoryGrid의 빈 슬롯 채우기 로직이 잘못되었을 때 발생)
            GameObject slotGO = Instantiate(itemSlotPrefab, gridContentParent);
            ItemSlot itemSlotScript = slotGO.GetComponent<ItemSlot>();
            itemSlotScript.Initialize(itemData, this);
            spawnedSlots.Add(itemSlotScript);
            UpdateSlotUI(itemSlotScript, itemData); // ⬅️ UI 업데이트
        }

        // 4. 아이템 카운트 즉시 갱신
        UpdateTotalItemCount();
    }
    // --- ▲ ---

    // --- ▼ 3. 슬롯 UI를 갱신하는 헬퍼 함수 (신규/분리) ▼ ---
    /// <summary>
    /// 특정 슬롯의 UI를 itemData 기준으로 갱신합니다.
    /// </summary>
    private void UpdateSlotUI(ItemSlot slot, InventoryItemData itemData) {
        // (PopulateInventoryGrid에 있던 UI 갱신 로직을 그대로 가져옴)
        string skinName = itemData.skinName;
        ItemGrade grade = ItemDataManager.Instance.GetGradeForSkin(skinName);
        Sprite frameSprite = ItemDataManager.Instance.GetFrameForGrade(grade);
        Sprite iconSprite = ItemDataManager.Instance.GetIconForSkin(ItemDataManager.GetCategoryFromSkinName(skinName), skinName);
        if (iconSprite == null) { iconSprite = ItemDataManager.Instance.GenerateSpriteFromSkin(skinName); }

        if (iconSprite != null) { slot.itemIconImage.sprite = iconSprite; slot.itemIconImage.enabled = true; } else { slot.itemIconImage.enabled = false; }
        if (frameSprite != null) { slot.gradeFrameImage.sprite = frameSprite; slot.gradeFrameImage.enabled = true; } else { slot.gradeFrameImage.enabled = false; }
        if (slot.slotBackgroundImage != null) { slot.slotBackgroundImage.color = GetColorForGrade(grade); }
        if (itemData.count > 1) { slot.countText.text = itemData.count.ToString(); slot.countText.enabled = true; } else { slot.countText.enabled = false; }

        // (중요) 슬롯의 데이터도 갱신
        slot.Initialize(itemData, this);
    }
    // --- ▲ ---

    // --- ▼ 4. 빈 슬롯 1개만 추가하는 헬퍼 함수 (신규) ▼ ---
    private void AddOneEmptySlot() {
        Sprite defaultFrameSprite = ItemDataManager.Instance.itemDatabase?.defaultFrame;
        Color emptySlotColor = defaultSlotColor;

        GameObject emptySlotGO = Instantiate(itemSlotPrefab, gridContentParent);
        ItemSlot itemSlotScript = emptySlotGO.GetComponent<ItemSlot>();

        if (itemSlotScript != null) {
            itemSlotScript.Initialize(null, this); // 빈 데이터(null)로 초기화
            spawnedSlots.Add(itemSlotScript);
        }

        // (빈 슬롯 UI 설정)
        if (itemSlotScript.gradeFrameImage != null) { itemSlotScript.gradeFrameImage.sprite = defaultFrameSprite; itemSlotScript.gradeFrameImage.enabled = (defaultFrameSprite != null); }
        if (itemSlotScript.itemIconImage != null) { itemSlotScript.itemIconImage.enabled = false; }
        if (itemSlotScript.countText != null) { itemSlotScript.countText.enabled = false; }
        if (itemSlotScript.slotBackgroundImage != null) { itemSlotScript.slotBackgroundImage.color = emptySlotColor; }
    }


    // --- UI 새로고침 통합 함수 ---
    public void RefreshInventoryUI() {
        if (isRefreshing) {
            return;
        }
        StartCoroutine(PopulateInventoryGridCoroutine());
        UpdateTotalItemCount();
    }

    public void FilterByType(int typeIndex) {
        if (System.Enum.IsDefined(typeof(ItemType), typeIndex)) {
            currentFilterType = (ItemType)typeIndex;
            StartCoroutine(PopulateInventoryGridCoroutine());
            Debug.Log($"Inventory filtered by: {currentFilterType}");
        }
    }

    public void UpdateTotalItemCount() {
        if (totalItemCountText == null) {
            return;
        }
        // 데이터는 InventoryManager.Instance에서 가져옴
        int totalCount = 0;
        if (InventoryManager.Instance != null) {
            foreach (InventoryItemData itemData in InventoryManager.Instance.playerInventory) {
                totalCount += itemData.count;
            }
        }

        int maxSpace = PlayerPrefs.GetInt(PrefKeys.MaxInventorySpace,
            InventoryManager.Instance != null ? InventoryManager.Instance.defaultMaxInventorySpace : 200);
        totalItemCountText.text = $"{totalCount} / {maxSpace}";
    }
    public void OnSlotClicked(ItemSlot clickedSlot, InventoryItemData itemData) {
        DeselectAllSlots();

        if (itemData != null && clickedSlot != null) {
            // 유효한 아이템이 있는 슬롯 클릭
            clickedSlot.Select();
            currentlySelectedSlot = clickedSlot; // ⬅️ 클릭된 슬롯만 기억

            if (selectButton != null) {
                selectButton.interactable = true; // "Select" 버튼 활성화
            }
            Debug.Log($"아이템 선택됨: {itemData.skinName}");
        } else {
            // 빈 슬롯 클릭 (currentlySelectedSlot은 이미 DeselectAllSlots()에서 null이 됨)
            if (selectButton != null) {
                selectButton.interactable = false; // Select 버튼 비활성화
            }
        }
    }




    private void DeselectAllSlots() {
        currentlySelectedSlot = null; // 선택 기록 초기화
        foreach (ItemSlot slot in spawnedSlots) {
            slot.Deselect();
        }
    }

    IEnumerator PopulateInventoryGridCoroutine() { // ⬅️ void에서 IEnumerator로 변경
        isRefreshing = true;
        foreach (Transform child in gridContentParent) {
            Destroy(child.gameObject);
        }
        spawnedSlots.Clear();
        yield return null;
        if (InventoryManager.Instance == null || ItemDataManager.Instance == null) {
            Debug.LogError("매니저(Inventory/ItemData)가 없습니다. UI를 그릴 수 없습니다.");
            yield break;
        }
        int actualItemCount = 0;
        List<InventoryItemData> playerInventory = InventoryManager.Instance.playerInventory;
        IEnumerable<InventoryItemData> filteredList = playerInventory; // 기본은 전체 목록
        if (currentFilterType != ItemType.All) {
            filteredList = playerInventory.Where(item => item.itemType == currentFilterType);
        }

        IEnumerable<InventoryItemData> sortedList = filteredList
            .OrderBy(item => ItemDataManager.Instance.GetGradeForSkin(item.skinName))
            .ThenBy(item => item.skinName); // 정렬


        // 정렬된 리스트를 순회하며 UI 생성
        foreach (InventoryItemData itemData in sortedList) {
            GameObject slotGO = Instantiate(itemSlotPrefab, gridContentParent);
            ItemSlot itemSlotScript = slotGO.GetComponent<ItemSlot>();
            Image slotBackgroundImage = itemSlotScript.slotBackgroundImage;
            Image gradeFrameImage = itemSlotScript.gradeFrameImage;
            Image itemIconImage = itemSlotScript.itemIconImage;
            TextMeshProUGUI countText = itemSlotScript.countText;
            if (itemSlotScript == null || gradeFrameImage == null || itemIconImage == null || countText == null) {
                Debug.LogError("Item 컴포넌트를 찾을 수 없습니다.");
                continue; 
            }
            itemSlotScript.Initialize(itemData, this);
            spawnedSlots.Add(itemSlotScript);
            string skinName = itemData.skinName;
            ItemGrade grade = ItemDataManager.Instance.GetGradeForSkin(skinName);
            Sprite frameSprite = ItemDataManager.Instance.GetFrameForGrade(grade);
            Sprite iconSprite = ItemDataManager.Instance.GetIconForSkin(ItemDataManager.GetCategoryFromSkinName(skinName), skinName);
            if (iconSprite == null) { iconSprite = ItemDataManager.Instance.GenerateSpriteFromSkin(skinName); }
            if (iconSprite != null) { itemIconImage.sprite = iconSprite; itemIconImage.enabled = true; } else { itemIconImage.enabled = false; }
            if (frameSprite != null) { gradeFrameImage.sprite = frameSprite; gradeFrameImage.enabled = true; } else { gradeFrameImage.enabled = false; }
            if (slotBackgroundImage != null) { slotBackgroundImage.color = GetColorForGrade(grade); }
            if (itemData.count > 1) { countText.text = itemData.count.ToString(); countText.enabled = true; } else { countText.enabled = false; }
            actualItemCount++;
        }

        // 빈 슬롯 채우기
        int totalUniqueItems = playerInventory.Count;
        int targetTotalSlots;
        if (totalUniqueItems < 30) {
            targetTotalSlots = 30;
        } else {
            targetTotalSlots = totalUniqueItems;
        }

        int emptySlotsNeeded = targetTotalSlots - actualItemCount;
        if (emptySlotsNeeded > 0) {
            Sprite defaultFrameSprite = ItemDataManager.Instance.itemDatabase?.defaultFrame;
            Color emptySlotColor = defaultSlotColor;
            for (int i = 0; i < emptySlotsNeeded; i++) {
                GameObject emptySlotGO = Instantiate(itemSlotPrefab, gridContentParent);
                ItemSlot itemSlotScript = emptySlotGO.GetComponent<ItemSlot>();
                if (itemSlotScript != null) {
                    itemSlotScript.Initialize(null, this); // 빈 데이터(null)로 초기화
                    spawnedSlots.Add(itemSlotScript); // 빈 슬롯도 리스트에 추가 (클릭 시 포커스 해제용)
                }
                if (itemSlotScript.gradeFrameImage != null) { itemSlotScript.gradeFrameImage.sprite = defaultFrameSprite; itemSlotScript.gradeFrameImage.enabled = (defaultFrameSprite != null); }
                if (itemSlotScript.itemIconImage != null) { itemSlotScript.itemIconImage.enabled = false; }
                if (itemSlotScript.countText != null) { itemSlotScript.countText.enabled = false; }
                if (itemSlotScript.slotBackgroundImage != null) { itemSlotScript.slotBackgroundImage.color = emptySlotColor; }
            }
        }
        isRefreshing = false;
    }



    public void OnSelectButtonPressed() {
        // (1) 현재 선택된 '슬롯'과 그 '데이터'가 유효한지 확인
        if (currentlySelectedSlot != null && currentlySelectedSlot.ItemData != null && detailPanel != null) {

            // (2) '슬롯'에서 직접 skinName과 count를 가져옴
            string skinName = currentlySelectedSlot.ItemData.skinName;
            int itemCount = currentlySelectedSlot.ItemData.count;

            // (3) 등급과 배경색 계산
            ItemGrade grade = ItemDataManager.Instance.GetGradeForSkin(skinName);
            Color bgColor = GetColorForGrade(grade); // ⬅️ (InventoryUI의 헬퍼 함수)

            // (4) 패널 호출 (skinName, count, bgColor, 'this' 참조 전달)
            detailPanel.ShowPanel(skinName, itemCount, bgColor, this);
        }
    }

    private SpineCombineSkins_ManualIconMapping FindItemData(string skinName) {
        if (itemDatabase == null) {
            Debug.LogError("ItemDatabase가 InventoryUI에 연결되지 않았습니다!");
            return null;
        }

        foreach (var category in itemDatabase.gridCategories) {
            foreach (var mapping in category.manualIcons) {
                if (mapping.skinName == skinName) {
                    return mapping;
                }
            }
        }
        Debug.LogWarning($"ItemDatabase에서 {skinName}을(를) 찾을 수 없습니다.");
        return null;
    }

    void InitializeGradeColors() {
        defaultSlotColor = new Color(66f / 255f, 53f / 255f, 70f / 255f);
        // 66 53 70 ?
        gradeColors = new Dictionary<ItemGrade, Color>
        {
            // 보라 : 34 13 53
            // RGB 값을 255로 나누어 0~1 범위의 Color 값으로 변환
            { ItemGrade.Common,    new Color(38f/255f, 34f/255f, 28f/255f) },
            { ItemGrade.Uncommon,  new Color(46f/255f, 28f/255f, 22f/255f) },
            { ItemGrade.Rare,      new Color(38f/255f, 13f/255f, 13f/255f) },
            { ItemGrade.Epic,      new Color(0f/255f,  22f/255f, 53f/255f) },
            { ItemGrade.Legendary, new Color(22f/255f, 46f/255f, 34f/255f) },
            { ItemGrade.Skin,      new Color(38f/255f, 34f/255f, 28f/255f) },
            // Default는 별도 키보다는 Skin 키를 사용하거나 GetColorForGrade 함수에서 처리
        };
    }

    Color GetColorForGrade(ItemGrade grade) {
        if (gradeColors.TryGetValue(grade, out Color color)) {
            return color;
        }
        return defaultSlotColor;
    }
}