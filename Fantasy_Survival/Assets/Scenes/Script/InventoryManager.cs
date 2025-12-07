using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;

// ItemType Enum 정의 (별도 파일 권장)
public enum ItemType { All, Weapon, Armor, Consumable, Etc }

// 인벤토리 아이템 데이터 구조체 (별도 파일 권장)
[System.Serializable]
public class InventoryItemData {
    public string skinName;
    public int count = 1;
    public ItemType itemType;
}

// JSON 저장을 위한 래퍼 클래스
[System.Serializable]
public class InventoryWrapper {
    public List<InventoryItemData> items;
}

public class InventoryManager : MonoBehaviour {
    // --- 싱글톤 설정 ---
    public static InventoryManager Instance { get; private set; }

    [Header("인벤토리 데이터")]
    public List<InventoryItemData> playerInventory;
    //private ItemType currentFilterType = ItemType.All;
    [HideInInspector] public int defaultMaxInventorySpace = 200;
    private const string InventorySaveKey = "PlayerInventoryData";

    void Awake() {
        // --- 싱글톤 설정 ---
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadInventory();
        } else {
            Destroy(gameObject);
        }
    }

    // --- 데이터 관리 함수들 ---

    public void SaveInventory() {
        InventoryWrapper wrapper = new InventoryWrapper();
        wrapper.items = playerInventory;
        string jsonString = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(InventorySaveKey, jsonString);
        PlayerPrefs.Save();
        Debug.Log("인벤토리 데이터 저장 완료!");
    }

    public void LoadInventory() {
        if (PlayerPrefs.HasKey(InventorySaveKey)) {
            string jsonString = PlayerPrefs.GetString(InventorySaveKey);
            InventoryWrapper wrapper = JsonUtility.FromJson<InventoryWrapper>(jsonString);
            if (wrapper != null && wrapper.items != null) {
                playerInventory = wrapper.items;
                Debug.Log("저장된 인벤토리 데이터 로드 완료.");
                return;
            }
        }

        string playerName = PlayerPrefs.GetString(PrefKeys.PlayerName, "");
        // 이름이 "Debug"일 때 임시 아이템 생성
        
        /*if (playerName == "Debug")
        {
            Debug.Log("저장된 인벤토리 데이터 없음. 'Debug' 이름 확인. 임시 데이터를 생성합니다.");
            CreateTemporaryInventoryData();
            Debug.Log("'Debug' 이름 확인. 골드와 젬을 99999로 설정합니다.");
            PlayerPrefs.SetInt(PrefKeys.Gold, 99999);
            PlayerPrefs.SetInt(PrefKeys.Gem, 99999);
            PlayerPrefs.Save();
        }
        else
        {
            Debug.Log("저장된 인벤토리 데이터 없음. 새 빈 인벤토리를 생성합니다.");
            playerInventory = new List<InventoryItemData>();
        }*/

        // Debug.Log("저장된 인벤토리 데이터 없음. 새 빈 인벤토리를 생성합니다.");
        playerInventory = new List<InventoryItemData>();


    }
    public void RemoveItem(string skinNameOfItem, int amountToRemove) {

        // skinName을 기준으로 리스트에서 '인덱스(index)'를 검색
        //    (Find(객체) 대신 FindIndex(n번째)를 사용)
        int itemIndex = playerInventory.FindIndex(item => item.skinName == skinNameOfItem);

        // 인덱스를 찾았는지 확인 (-1이 아니면 찾았다는 뜻)
        if (itemIndex != -1) {
            // (중요) 리스트에서 '원본 데이터'의 참조를 가져옴
            //    (InventoryItemData가 class이므로 이것은 '복사본'이 아닌 '원본 참조'
            InventoryItemData existingItem = playerInventory[itemIndex];

            existingItem.count -= amountToRemove;
            Debug.Log($"아이템 수량 감소: {skinNameOfItem}, {amountToRemove}개 제거. (남은 수량: {existingItem.count}개)");

            // 수량이 0개 이하가 되었는지 확인
            if (existingItem.count <= 0) {
                // 'index'를 사용해 리스트에서 '원본'을 강제 제거
                playerInventory.RemoveAt(itemIndex);
                Debug.Log($"아이템 제거: {skinNameOfItem} (수량 0)");
            }
            SaveInventory();
            OnInventoryChanged?.Invoke(); // UI 갱신 알림
        } else {
            // '유령 클릭' 등으로 인해 itemIndex가 -1일 때
            Debug.LogWarning($"제거하려는 아이템({skinNameOfItem})을(를) 인벤토리에서 찾을 수 없습니다.");
        }
    }

    public void AddItem(string skinNameOfItem, int amountToAdd) {
        if (ItemDataManager.Instance == null) {
            Debug.LogError("ItemDataManager가 준비되지 않았습니다!");
            return;
        }

        InventoryItemData existingItem = playerInventory.Find(item => item.skinName == skinNameOfItem);

        if (existingItem != null) {
            existingItem.count += amountToAdd;
            Debug.Log($"아이템 수량 증가: {skinNameOfItem}, {amountToAdd}개 추가. (총: {existingItem.count}개)");
        } else {
            ItemType type = GetItemTypeFromSkinName(skinNameOfItem);
            InventoryItemData newItem = new InventoryItemData {
                skinName = skinNameOfItem,
                count = amountToAdd,
                itemType = type
            };
            playerInventory.Add(newItem);
            Debug.Log($"새 아이템 추가: {skinNameOfItem}, {amountToAdd}개");
        }

        SaveInventory();
        // OnInventoryChanged?.Invoke();
    }

    // --- UI 새로고침을 위한 이벤트 ---
    public event Action OnInventoryChanged;


    // --- 헬퍼 함수들 ---

    private void CreateTemporaryInventoryData() {
        playerInventory = new List<InventoryItemData>();

        // --- 임시 아이템 ---
        AddItemToTempInventory("RIGHTHAND/Sword_OneHand_Legendary2", 1);
        AddItemToTempInventory("BODY/warrior_common1", 10);
        AddItemToTempInventory("BODY/warrior_uncommon1", 10);
        AddItemToTempInventory("BODY/warrior_rare1", 10);
        AddItemToTempInventory("BODY/warrior_epic1", 10);
        AddItemToTempInventory("BODY/warrior_legendary1", 10);
        AddItemToTempInventory("RIGHTHAND/Sword_OneHand_Common1", 1);
        AddItemToTempInventory("RIGHTHAND/Sword_OneHand_Uncommon1", 1);
        AddItemToTempInventory("RIGHTHAND/Sword_OneHand_Rare1", 1);
        AddItemToTempInventory("RIGHTHAND/Sword_OneHand_Epic1", 1);
        AddItemToTempInventory("RIGHTHAND/Sword_OneHand_Legendary1", 1);
        
        Debug.Log("임시 인벤토리 데이터를 생성했습니다.");
    }

    private void AddItemToTempInventory(string skinName, int count) {
        playerInventory.Add(new InventoryItemData {
            skinName = skinName,
            count = count,
            itemType = GetItemTypeFromSkinName(skinName)
        });
    }

    private ItemType GetItemTypeFromSkinName(string skinName) {
        string lowerSkinName = skinName.ToLower();
        if (lowerSkinName.StartsWith("righthand/") || lowerSkinName.StartsWith("lefthand/")) return ItemType.Weapon;
        else if (lowerSkinName.StartsWith("body/")) return ItemType.Armor;
        // else if (lowerSkinName.StartsWith("consumable/")) return ItemType.Consumable;
        else return ItemType.Etc;
    }
}