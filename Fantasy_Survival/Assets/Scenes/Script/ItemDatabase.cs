using UnityEngine;
using System.Collections.Generic;

public enum JobType { All, Warrior, Archer, Knight, Rogue }
public enum ItemGrade { Skin, Common, Uncommon, Rare, Epic, Legendary }

[System.Serializable]
public class GradeFrameMapping {
    public ItemGrade grade;
    public Sprite frameSprite;
}

[System.Serializable]
public class SpineCombineSkins_ManualIconMapping {
    [Header("기본 식별 정보")]
    public string skinName;
    public Sprite icon;
    [Header("아이템 스탯 정보")]
    public string itemName;
    public int itemLevel;

    [HideInInspector] public ItemGrade grade;
    [HideInInspector] public JobType requiredJob;

    
    private enum ItemStatType { None, Damage, Health, Skin, Error }

    private static readonly Dictionary<ItemGrade, (int Price, float Damage, float Health)> gradeStatTable =
        new Dictionary<ItemGrade, (int, float, float)>
    {
        // 등급 (가격, 무기 공격력, 방어구 체력)
        { ItemGrade.Common,    (50, 5, 10) },
        { ItemGrade.Uncommon,  (150, 10, 25) },
        { ItemGrade.Rare,      (400, 20, 60) },
        { ItemGrade.Epic,      (1000, 40, 150) },
        { ItemGrade.Legendary, (3000, 80, 300) },
        { ItemGrade.Skin,      (0, 0, 0) } 
        };
    public int GetPrice(ItemGrade calculatedGrade) {
        if (gradeStatTable.TryGetValue(calculatedGrade, out var stats))
            return stats.Price;
        return 0;
    }
    public string GetStatLabel(ItemGrade calculatedGrade, JobType calculatedJob) {
        if (calculatedGrade == ItemGrade.Skin) return "Skin";
        if (calculatedJob == JobType.Warrior || calculatedJob == JobType.Knight || calculatedJob == JobType.Rogue || calculatedJob == JobType.Archer) {
            // 무기 직업군
            if (skinName.ToLower().Contains("righthand")) return "DMG";
            // 방어구 직업군
            if (skinName.ToLower().Contains("body")) return "HP";
        }
        return "-";
    }

    public ItemGrade Grade {
        get {
            string lowerSkinName = this.skinName.ToLower();
            if (lowerSkinName.Contains("legendary")) return ItemGrade.Legendary;
            if (lowerSkinName.Contains("epic")) return ItemGrade.Epic;
            if (lowerSkinName.Contains("rare")) return ItemGrade.Rare;
            if (lowerSkinName.Contains("uncommon")) return ItemGrade.Uncommon;
            if (lowerSkinName.Contains("common")) return ItemGrade.Common;
            return ItemGrade.Skin;
        }
    }



    public string GetStatValueText(ItemGrade calculatedGrade, JobType calculatedJob) {
        if (!gradeStatTable.TryGetValue(calculatedGrade, out var stats)) return "-";

        if (calculatedGrade == ItemGrade.Skin) return "(Cosmetic)";
        if (calculatedJob == JobType.Warrior || calculatedJob == JobType.Knight || calculatedJob == JobType.Rogue || calculatedJob == JobType.Archer) {
            if (skinName.ToLower().Contains("righthand")) return $"+{stats.Damage}";
            if (skinName.ToLower().Contains("body")) return $"+{stats.Health}";
        }
        return "";
    }

    public string GetDisplayName(string defaultName) {
        // 1. 수동으로 입력한 이름이 있다면, 그것을 최우선으로 사용
        if (!string.IsNullOrWhiteSpace(this.itemName)) {
            return this.itemName;
        }

        // 2. 수동 이름이 없다면, skinName (defaultName)을 자동 변환
        // 예: "RIGHTHAND/Sword_OneHand_Legendary2"
        string skinName = defaultName;

        // "Legendary" (등급) 추출
        string gradeName = this.Grade.ToString(); // "Legendary"
        if (this.Grade == ItemGrade.Skin || this.Grade == ItemGrade.Common) {
            gradeName = ""; // (Skin, Common은 이름에 표시 안 함)
        }

        // "Sword" (종류) 추출
        string typeName = "Equipment"; // 기본값
        string lowerSkin = skinName.ToLower();

        if (lowerSkin.Contains("sword_onehand")) typeName = "Sword";
        else if (lowerSkin.Contains("sword_twohand")) typeName = "Greatsword";
        else if (lowerSkin.Contains("spear_onehand")) typeName = "Spear";
        else if (lowerSkin.Contains("spear_twohand")) typeName = "Lance";
        else if (lowerSkin.Contains("dagger")) typeName = "Dagger";
        else if (lowerSkin.Contains("bow")) typeName = "Bow";
        else if (lowerSkin.Contains("archer")) typeName = "Archer Armor";
        else if (lowerSkin.Contains("knight")) typeName = "Knight Armor";
        else if (lowerSkin.Contains("warrior")) typeName = "Warrior Armor";
        else if (lowerSkin.Contains("rogue")) typeName = "Rogue Armor";
        else if (lowerSkin.Contains("base")) typeName = "Basic Tunic";

        // "2" (번호) 추출 (맨 뒤 숫자)
        char lastChar = skinName[skinName.Length - 1];
        string number = "";
        if (char.IsDigit(lastChar)) {
            number = $" {lastChar}"; // " 2"
        }

        // 3. 조합 (예: "Legendary Greatsword 4")
        // (Trim()은 " Common Sword 1" -> "Sword 1"처럼 앞뒤 공백 제거)
        string finalName = $"{gradeName} {typeName}{number}".Trim();

        return finalName;
    }

    private ItemStatType DetectedStatType {
        get {
            if (!gradeStatTable.ContainsKey(this.Grade)) return ItemStatType.Error;
            if (this.Grade == ItemGrade.Skin) return ItemStatType.Skin;
            if (gradeStatTable[this.Grade].Damage == 0 && gradeStatTable[this.Grade].Health == 0) return ItemStatType.None;
            string lowerSkinName = this.skinName.ToLower();

            if (lowerSkinName.Contains("bow") || lowerSkinName.Contains("dagger") ||
                lowerSkinName.Contains("spear") || lowerSkinName.Contains("sword") ||
                lowerSkinName.Contains("righthand")) {
                return ItemStatType.Damage;
            } else if (lowerSkinName.Contains("shield") || lowerSkinName.Contains("body")) {
                return ItemStatType.Health;
            }

            return ItemStatType.None;
        }


    }

    /// <summary>
    /// 스탯 이름 (예: "추가 공격력", "추가 체력")
    /// </summary>
    public string StatLabel {
        get {
            switch (this.DetectedStatType) {
                case ItemStatType.Damage: return "DMG"; // ⬅️ "추가 공격력"
                case ItemStatType.Health: return "HP";  // ⬅️ "추가 체력"
                case ItemStatType.Skin: return "Skin"; // ⬅️ "스킨 아이템"
                case ItemStatType.Error: return "N/A";
                case ItemStatType.None:
                default:
                    return "-"; // 기본 표시
            }
        }
    }

    /// <summary>
    /// 스탯 값 텍스트 (예: "+10", "(외형 변경)")
    /// </summary>
    public string StatValueText {
        get {
            if (!gradeStatTable.TryGetValue(this.Grade, out var stats)) {
                return "-";
            }
            switch (this.DetectedStatType) {
                case ItemStatType.Damage: return $"+{stats.Damage}";
                case ItemStatType.Health: return $"+{stats.Health}";
                case ItemStatType.Skin: return "(Cosmetic)";
                case ItemStatType.Error: return "-";
                case ItemStatType.None:   // 'None' or default
                default:
                    return ""; // 값이 없는 경우 비워둠
            }
        }
    }

    public float StatDamage {
        get {
            if (this.DetectedStatType == ItemStatType.Damage &&
                gradeStatTable.TryGetValue(this.Grade, out var stats)) // ⬅️ 'Grade' (대문자 G)로 수정
            {
                return stats.Damage;
            }
            return 0;
        }
    }


    public float StatHealth {
        get {
            if (this.DetectedStatType == ItemStatType.Health &&
                gradeStatTable.TryGetValue(this.Grade, out var stats)) // ⬅️ 'Grade' (대문자 G)로 수정
            {
                return stats.Health;
            }
            return 0;
        }
    }

    public string DisplayName {
        get {
            // string.IsNullOrWhiteSpace는 null, "", " " (공백)을 모두 체크
            if (string.IsNullOrWhiteSpace(this.itemName)) {
                return this.skinName; // ⬅️ 비어있으면 skinName 반환
            }
            return this.itemName; // ⬅️ 비어있지 않으면 입력된 이름 반환
        }
    }




}




[System.Serializable]
public class SpineCombineSkins_GridCategoryUI {
    [Header("카테고리 정보")]
    public string categoryName;
    public string skinPrefix;
    [Header("수동 아이콘 지정 (데이터베이스)")]
    public List<SpineCombineSkins_ManualIconMapping> manualIcons;
    [HideInInspector] public int currentIndex = 0;
    [HideInInspector] public string[] availableSkins;
    [HideInInspector] public Dictionary<string, Sprite> iconMap;
}



// --- 데이터베이스 스크립터블 오브젝트 ---
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Spine/ItemDatabase", order = 1)]
public class ItemDatabase : ScriptableObject {
    [Header("아이템 등급 프레임")]
    public List<GradeFrameMapping> gradeFrames;
    public Sprite defaultFrame;

    [Header("그리드 카테고리 (아이콘/스킨 데이터)")]
    public List<SpineCombineSkins_GridCategoryUI> gridCategories;


}