using TMPro;
using UnityEngine;
using UnityEngine.UI; // Image 사용

public class EquipmentPanel : MonoBehaviour {
    [Header("장비 슬롯 이미지 연결")]
    public Image hairSlotImage;
    public Image headSlotImage;
    public Image bodySlotImage;
    public Image weaponSlotImage;
    public Image leftWeaponImage;
    public Image leftHandImage;

    [Header("장비 슬롯 기본 배경 이미지 연결")]
    public GameObject hairBaseImage;
    public GameObject headBaseImage;
    public GameObject bodyBaseImage;
    public GameObject weaponBaseImage;
    public GameObject leftWeaponBaseImage;
    public GameObject leftHandBaseImage;

    [Header("스탯 텍스트 연결")]
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI damageText;
    [SerializeField] private TextMeshProUGUI defenseText;
    [SerializeField] private TextMeshProUGUI attackSpeedText;
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI rangeText;




    void OnEnable() {
        UpdateEquipmentDisplay();
    }



    public void UpdateEquipmentDisplay() {
        if (ItemDataManager.Instance == null) {
            Debug.LogError("ItemDataManager.Instance가 없습니다!");
            return;
        }
        // 아이콘 업데이트
        UpdateSlotIcon("hair", hairSlotImage, hairBaseImage);
        UpdateSlotIcon("head", headSlotImage, headBaseImage);
        UpdateSlotIcon("body", bodySlotImage, bodyBaseImage);
        UpdateSlotIcon("righthand", weaponSlotImage, weaponBaseImage);
        UpdateSlotIcon("leftweapon", leftWeaponImage, leftWeaponBaseImage);
        UpdateSlotIcon("lefthand", leftHandImage, leftHandBaseImage);

        // 스탯 계산 로직, PlayerStatManager.cs 참조중
        // 기본 스탯 로드
        float baseHealth = PlayerPrefs.GetFloat(PrefKeys.Health, 100);
        float baseDamage = PlayerPrefs.GetFloat(PrefKeys.Damage, 10);
        float baseDefense = PlayerPrefs.GetFloat(PrefKeys.Defense, 5);
        float baseAttackSpeed = PlayerPrefs.GetFloat(PrefKeys.AttackSpeed, 1f);
        float baseSpeed = PlayerPrefs.GetFloat(PrefKeys.Speed, 3f);
        float baseRange = PlayerPrefs.GetFloat(PrefKeys.Range, 1.5f);

        // 장비 스탯 합산
        float bonusHealth = 0;
        float bonusDamage = 0;
        int weaponIndex = PlayerPrefs.GetInt(PrefKeys.RightHand, -1);


        if (weaponIndex > 0) {
            string weaponSkinName = ItemDataManager.Instance.GetSkinNameByIndex("righthand", weaponIndex);
            if (weaponSkinName != null) {
                var weaponData = ItemDataManager.Instance.GetManualData(weaponSkinName);
                if (weaponData != null) {
                    ItemGrade grade = ItemDataManager.Instance.GetGradeForSkin(weaponSkinName);
                    bonusDamage += weaponData.StatDamage;
                    bonusHealth += weaponData.StatHealth;
                }
            }
        }
        // (2) 갑옷(Body) 스탯 합산
        int bodyIndex = PlayerPrefs.GetInt(PrefKeys.Body, -1);
        if (bodyIndex > 0) {
            string bodySkinName = ItemDataManager.Instance.GetSkinNameByIndex("body", bodyIndex);
            if (bodySkinName != null) {
                var bodyData = ItemDataManager.Instance.GetManualData(bodySkinName);
                if (bodyData != null) {
                    ItemGrade grade = ItemDataManager.Instance.GetGradeForSkin(bodySkinName);
                    bonusDamage += bodyData.StatDamage;
                    bonusHealth += bodyData.StatHealth;
                }
            }
        }

        // 4. '최종 스탯' 합산
        float finalHealth = baseHealth + bonusHealth;
        float finalDamage = baseDamage + bonusDamage;
        float finalDefense = baseDefense;
        float finalAttackSpeed = baseAttackSpeed;
        float finalSpeed = baseSpeed;
        float finalRange = baseRange;

        // --- (C) (신규) 텍스트 UI 업데이트 ---
        if (healthText != null) healthText.text = finalHealth.ToString("F0");
        if (damageText != null) damageText.text = finalDamage.ToString("F0");
        if (defenseText != null) defenseText.text = finalDefense.ToString("F0");
        if (attackSpeedText != null) attackSpeedText.text = finalAttackSpeed.ToString("F1"); // 소수점 1자리
        if (speedText != null) speedText.text = finalSpeed.ToString("F1");
        if (rangeText != null) rangeText.text = finalRange.ToString("F1");
    }

    // 특정 슬롯의 아이콘을 업데이트하는 내부 함수
    public void UpdateSlotIcon(string categoryName, Image targetImage, GameObject baseImage) {
        // 필수 요소 체크
        if (targetImage == null || baseImage == null) {
            Debug.LogWarning($"카테고리 '{categoryName}'의 targetImage 또는 baseImage가 연결되지 않았습니다.");
            return;
        }

        string prefKey = GetPrefKeyForCategory(categoryName);
        if (string.IsNullOrEmpty(prefKey)) return;

        int equippedIndex = PlayerPrefs.GetInt(prefKey, 0);
        var categoryData = ItemDataManager.Instance.GetAllCategoryData()
                            .Find(c => c.categoryName.ToLower() == categoryName.ToLower());

        Sprite iconToShow = null; // 아이콘 로드 성공 시 여기에 할당됨

        // 데이터 로드 시도 (카테고리가 있고, 인덱스가 유효할 때)
        if (categoryData != null && equippedIndex > 0 && equippedIndex <= categoryData.availableSkins.Length) {
            string skinName = categoryData.availableSkins[equippedIndex - 1];
            iconToShow = ItemDataManager.Instance.GetIconForSkin(categoryName, skinName); // 수동 아이콘
            if (iconToShow == null) {
                iconToShow = ItemDataManager.Instance.GenerateSpriteFromSkin(skinName); // 자동 생성
            }
        }

        // 아이콘 로드 성공 여부에 따라 UI 상태 변경
        if (iconToShow != null) {
            // 데이터 있음: 아이콘 이미지 보이기, 기본 이미지 숨기기
            targetImage.sprite = iconToShow;
            targetImage.gameObject.SetActive(true); // 아이콘 이미지 GameObject 활성화
            baseImage.SetActive(false);             // 기본 이미지 GameObject 비활성화
        } else {
            // 데이터 없음: 아이콘 이미지 숨기기, 기본 이미지 보이기
            targetImage.gameObject.SetActive(false); // 아이콘 이미지 GameObject 비활성화
            baseImage.SetActive(true);              // 기본 이미지 GameObject 활성화
            // targetImage.sprite = null; // 선택적: 스프라이트 참조 제거
        }
    }

    // 카테고리 이름에 맞는 PlayerPrefs 키 반환 함수
    private string GetPrefKeyForCategory(string categoryName) {
        switch (categoryName.ToLower()) {
            case "hair": return PrefKeys.Hair;
            case "head": return PrefKeys.Head;
            case "body": return PrefKeys.Body;
            case "righthand": return PrefKeys.RightHand;
            case "leftweapon": return PrefKeys.LeftHand;
            case "lefthand": return PrefKeys.LeftHand;
            default:
                Debug.LogError($"알 수 없는 카테고리 이름입니다: {categoryName}");
                return null;
        }
    }
}