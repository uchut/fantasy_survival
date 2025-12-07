using UnityEngine;
using Spine;
using Spine.Unity;
using System.Collections.Generic;
using System.Linq;

public class ItemDataManager : MonoBehaviour {
    public static ItemDataManager Instance { get; private set; }

    [Header("프로젝트 에셋 연결")]
    [Tooltip("ItemDatabase.asset 파일")]
    public ItemDatabase itemDatabase;
    [Tooltip("Spine SkeletonDataAsset 파일")]
    public SkeletonDataAsset skeletonDataAsset;

    // --- 내부 데이터 저장소 ---
    private List<SpineCombineSkins_GridCategoryUI> gridCategoriesData;
    private Dictionary<string, ItemGrade> skinGradeMap;
    private Dictionary<string, JobType> skinJobMap;
    private Dictionary<ItemGrade, Sprite> gradeFrameMap;
    private SkeletonData skeletonData; // Spine Data

    void Awake() {
        // --- 1. 싱글톤 설정 ---
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeDataManager(); // 최초 1회 데이터 로드 및 처리
        } else {
            Destroy(gameObject);
        }
    }
    /// <summary>
    /// 카테고리 이름과 저장된 인덱스(1-based)로 skinName을 찾습니다.
    /// (예: "righthand", 1 -> "RIGHTHAND/Sword_OneHand_Common1")
    /// </summary>
    public string GetSkinNameByIndex(string categoryName, int index) {
        if (gridCategoriesData == null) {
            Debug.LogError("ItemDataManager.gridCategoriesData가 null입니다.");
            return null;
        }

        var category = gridCategoriesData.Find(c => c.categoryName.ToLower() == categoryName.ToLower());

        // category.currentIndex는 1부터 시작하므로 index도 1부터 시작한다고 가정
        if (category != null && index > 0 && index <= category.availableSkins.Length) {
            return category.availableSkins[index - 1]; // 0-based 배열이므로 -1
        }
        return null; // 인덱스가 범위를 벗어났거나 카테고리가 없음
    }

    /// <summary>
    /// skinName으로 ManualIconMapping 데이터를 찾습니다.
    /// (ItemDetailPanel, PlayerStatManager 등 여러 곳에서 사용)
    /// </summary>
    public SpineCombineSkins_ManualIconMapping GetManualData(string skinName) {
        if (itemDatabase == null) return null;

        foreach (var category in itemDatabase.gridCategories) {
            // 이 카테고리의 manualIcons 리스트에서 skinName을 찾음
            var mapping = category.manualIcons.Find(m => m.skinName == skinName);
            if (mapping != null) {
                return mapping;
            }
        }

        // ManualIcons에 없는 스킨일 경우 (예: 스켈레톤에서만 찾은 경우)
        // 스탯/이름이 비어있는 임시 데이터를 반환
        return new SpineCombineSkins_ManualIconMapping { skinName = skinName };
    }

    private void InitializeDataManager() {
        if (itemDatabase == null || skeletonDataAsset == null) {
            Debug.LogError("ItemDataManager: ItemDatabase 또는 SkeletonDataAsset이 연결되지 않았습니다!");
            return;
        }

        // --- 딕셔너리 초기화 ---
        gridCategoriesData = itemDatabase.gridCategories;
        skinGradeMap = new Dictionary<string, ItemGrade>();
        skinJobMap = new Dictionary<string, JobType>();
        gradeFrameMap = new Dictionary<ItemGrade, Sprite>();
        skeletonData = skeletonDataAsset.GetSkeletonData(false);

        // 등급 프레임 로드
        foreach (var mapping in itemDatabase.gradeFrames) {
            gradeFrameMap[mapping.grade] = mapping.frameSprite;
        }

        // --- 아이콘, 등급, 직업 맵 로드 ---
        foreach (var category in gridCategoriesData) {
            category.iconMap = new Dictionary<string, Sprite>();
            if (category.manualIcons != null) {
                foreach (var mapping in category.manualIcons) {
                    if (string.IsNullOrEmpty(mapping.skinName)) continue;

                    if (mapping.icon != null)
                        category.iconMap[mapping.skinName] = mapping.icon;

                    // 등급 결정 (수동 우선, 없으면 이름으로 자동)
                    ItemGrade finalGrade = mapping.grade;
                    if (finalGrade == ItemGrade.Common || finalGrade == ItemGrade.Skin)
                        finalGrade = GetGradeFromName(mapping.skinName);
                    skinGradeMap[mapping.skinName] = finalGrade;

                    // 직업 결정 (수동 우선, 없으면 이름으로 자동)
                    JobType finalJob = mapping.requiredJob;
                    if (finalJob == JobType.All)
                        finalJob = GetJobTypeFromName(mapping.skinName);
                    skinJobMap[mapping.skinName] = finalJob;
                }
            }
        }
        PopulateAvailableSkins();
    }



    // --- 스킨 자동 분류 (Populate) ---
    private void PopulateAvailableSkins() {
        if (skeletonData == null) return;

        var categorizedSkins = new Dictionary<string, List<string>>();
        foreach (var category in gridCategoriesData) {
            categorizedSkins[category.categoryName.ToLower()] = new List<string>();
        }

        foreach (var skin in skeletonData.Skins) {
            foreach (var category in gridCategoriesData) {
                if (!string.IsNullOrEmpty(category.skinPrefix) && skin.Name.StartsWith(category.skinPrefix, System.StringComparison.OrdinalIgnoreCase)) {
                    categorizedSkins[category.categoryName.ToLower()].Add(skin.Name);
                    // 스킨을 찾았으면, 이 스킨에 대한 등급/직업 정보도 자동으로 채워넣음
                    // (수동 입력에 없었을 경우 대비)
                    if (!skinGradeMap.ContainsKey(skin.Name))
                        skinGradeMap[skin.Name] = GetGradeFromName(skin.Name);
                    if (!skinJobMap.ContainsKey(skin.Name))
                        skinJobMap[skin.Name] = GetJobTypeFromName(skin.Name);

                    break;
                }
            }
        }

        foreach (var category in gridCategoriesData) {
            category.availableSkins = categorizedSkins[category.categoryName.ToLower()].ToArray();
        }
    }

    // --- 외부에서 사용할 공용 'Getter' 함수들 ---

    public List<SpineCombineSkins_GridCategoryUI> GetAllCategoryData() {
        return gridCategoriesData;
    }

    public Sprite GetFrameForGrade(ItemGrade grade) {
        if (gradeFrameMap.ContainsKey(grade))
            return gradeFrameMap[grade];
        return itemDatabase.defaultFrame;
    }

    public ItemGrade GetGradeForSkin(string skinName) {
        if (skinGradeMap.ContainsKey(skinName))
            return skinGradeMap[skinName];
        return ItemGrade.Skin;
    }

    public JobType GetJobForSkin(string skinName) {
        if (skinJobMap.ContainsKey(skinName))
            return skinJobMap[skinName];
        return JobType.All;
    }

    public Sprite GetIconForSkin(string categoryName, string skinName) {
        var category = gridCategoriesData.Find(c => c.categoryName.ToLower() == categoryName.ToLower());
        if (category != null && category.iconMap.ContainsKey(skinName)) {
            return category.iconMap[skinName];
        }
        return null; // 수동 아이콘 없음
    }

    // 아이콘 자동 생성 (GetSpriteFromSkin)
    public Sprite GenerateSpriteFromSkin(string skinName) {
        if (skeletonData == null) return null;
        Skin skin = skeletonData.FindSkin(skinName);
        if (skin == null) return null;
        AtlasRegion region = null;
        var iconEntry = skin.Attachments.FirstOrDefault(entry => entry.Attachment.Name.Equals("hair"));
        if (iconEntry.Attachment != null && iconEntry.Attachment is RegionAttachment regionAttachmentIcon) {
            region = regionAttachmentIcon.Region as AtlasRegion;
        }
        if (region == null) {
            foreach (var attachmentEntry in skin.Attachments) {
                if (attachmentEntry.Attachment is RegionAttachment regionAttachment) {
                    region = regionAttachment.Region as AtlasRegion;
                    break;
                }
            }
        }
        if (region != null) {
            Material material = region.page.rendererObject as Material;
            if (material == null) return null;
            Texture2D texture = material.mainTexture as Texture2D;
            if (texture == null) return null;
            Rect rect = new Rect(region.x, region.y, region.width, region.height);
            Sprite sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100);
            return sprite;
        }
        return null;
    }

    // --- 이름 분석 헬퍼 함수 ---
    private JobType GetJobTypeFromName(string skinName) {
        string lowerSkinName = skinName.ToLower();
        if (lowerSkinName.Contains("archer") || lowerSkinName.Contains("bow"))
            return JobType.Archer;
        if (lowerSkinName.Contains("knight") || lowerSkinName.Contains("spear"))
            return JobType.Knight;
        if (lowerSkinName.Contains("warrior") || lowerSkinName.Contains("sword"))
            return JobType.Warrior;
        if (lowerSkinName.Contains("rogue") || lowerSkinName.Contains("dagger"))
            return JobType.Rogue;
        return JobType.All;
    }
    /// <summary>
    /// GameManager가 호출: 챕터와 별 개수에 따라 랜덤 장비(무기/갑옷)를 반환합니다.
    /// </summary>
    public string GetRandomEquipmentDrop(int chapter, int stars) {
        // 1. 챕터/별점에 따라 드랍할 아이템 등급 결정
        ItemGrade targetGrade = DetermineDropGrade(chapter, stars);

        // 2. skinGradeMap (Awake에서 이미 생성됨)에서 해당 등급의 모든 스킨을 찾습니다.
        List<string> skinsOfGrade = new List<string>();
        foreach (var pair in skinGradeMap) // skinGradeMap은 (string skinName, ItemGrade grade)
        {
            if (pair.Value == targetGrade) {
                skinsOfGrade.Add(pair.Key);
            }
        }

        // 3. 찾은 스킨 중에서 '무기' 또는 '방어구'만 필터링
        List<string> equipmentSkins = new List<string>();
        foreach (string skinName in skinsOfGrade) {
            // GetCategoryFromSkinName 헬퍼 함수를 사용해 부위 확인
            string category = GetCategoryFromSkinName(skinName);
            if (category == "body" || category == "righthand") {
                equipmentSkins.Add(skinName);
            }
        }

        // 4. 최종 리스트에서 랜덤으로 하나 뽑기
        if (equipmentSkins.Count > 0) {
            int randomIndex = Random.Range(0, equipmentSkins.Count);
            return equipmentSkins[randomIndex];
        } else {
            // 5. (안전장치) 만약 해당 등급의 장비가 없다면, 한 등급 낮춰서 다시 시도
            if (targetGrade > ItemGrade.Common) {
                Debug.LogWarning($"등급 '{targetGrade}'의 장비를 찾지 못해 한 등급 낮춰서 다시 검색합니다.");
                return GetRandomEquipmentDrop(chapter, stars - 1); // (별을 깎아서 재시도)
            }
            return null; // Common 등급마저 없으면 null 반환
        }
    }


    // 드랍 아이템 등급 결정
    private ItemGrade DetermineDropGrade(int chapter, int stage) {
        // 각 등급에 배정될 확률 (0.0 = 0%, 1.0 = 100%)
        float p_common = 0f;
        float p_uncommon = 0f;
        float p_rare = 0f;
        float p_epic = 0f;
        float p_legendary = 0f;

        // 챕터당 최대 스테이지 (1~18)
        int maxStagePerChapter = 18;

        // --- 1. 챕터별, 스테이지 구간별로 확률표를 정의 ---
        switch (chapter) {
            case 1:
                // [챕터 1] Common, Uncommon, Rare 등급을 순차적으로 해금
                if (stage < 5) // 1-1 ~ 1-4
                {
                    // 1-1 (t=0.0) : C 100%
                    // 1-4 (t=1.0) : C 95%, U 5%
                    float t = (float)(stage - 1) / (5 - 1);
                    p_common = Mathf.Lerp(1.0f, 0.95f, t);
                    p_uncommon = Mathf.Lerp(0f, 0.05f, t);
                } else if (stage < 10) // 1-5 ~ 1-9
                  {
                    // 1-5 (t=0.0) : C 95%, U 5% (고급 등장)
                    // 1-9 (t=1.0) : C 84%, U 15%, R 1%
                    float t = (float)(stage - 5) / (10 - 5);
                    p_common = Mathf.Lerp(0.95f, 0.84f, t);
                    p_uncommon = Mathf.Lerp(0.05f, 0.15f, t);
                    p_rare = Mathf.Lerp(0f, 0.01f, t); // 희귀(1%)가 서서히 등장
                } else if (stage < 15) // 1-10 ~ 1-14
                  {
                    // 1-10 (t=0.0) : C 84%, U 15%, R 1% (희귀 등장)
                    // 1-14 (t=1.0) : C 0%, U 70%, R 30%
                    float t = (float)(stage - 10) / (15 - 10);
                    p_common = Mathf.Lerp(0.84f, 0f, t); // 15에 0%가 되도록 급락
                    p_uncommon = Mathf.Lerp(0.15f, 0.70f, t);
                    p_rare = Mathf.Lerp(0.01f, 0.30f, t);
                } else // 1-15 ~ 1-18
                  {
                    // 1-15 (t=0.0) : C 0%, U 70%, R 30% (요청: 일반 안나옴)
                    // 1-18 (t=1.0) : C 0%, U 60%, R 40%
                    float t = (float)(stage - 15) / (maxStagePerChapter - 15);
                    p_common = 0f;
                    p_uncommon = Mathf.Lerp(0.70f, 0.60f, t);
                    p_rare = Mathf.Lerp(0.30f, 0.40f, t);
                }
                break;

            case 2:
                // [챕터 2] Epic 등장
                // 2-1 (t=0.0)  : U 58%, R 40%, E 2%
                // 2-18 (t=1.0) : U 0%, R 80%, E 20%
                float t_chap2 = (float)(stage - 1) / (maxStagePerChapter - 1);
                p_common = 0f;
                p_uncommon = Mathf.Lerp(0.58f, 0f, t_chap2); // 고급이 서서히 사라짐
                p_rare = Mathf.Lerp(0.40f, 0.80f, t_chap2); // 희귀가 메인이 됨
                p_epic = Mathf.Lerp(0.02f, 0.20f, t_chap2); // 에픽(2%) 등장
                break;

            case 3:
            default: // (챕터 3, 4를 하나로 묶어 처리)
                     // Legendary 등장
                     // 3-1 (t=0.0)  : R 78%, E 20%, L 0.1% (L: 1000분의 1)
                     // 3-18 (t=1.0) : R 60%, E 38%, L 2%
                     // [챕터 4]
                     // 4-1 (t=0.0)  : R 58%, E 40%, L 2%
                     // 4-18 (t=1.0) : R 40%, E 56.5%, L 3.5%

                // 챕터 3, 4를 하나의 연속된 스테이지(1~36)로 계산
                int combinedStage = (chapter - 3) * maxStagePerChapter + stage; // C3-1=1, C4-1=19, C4-18=36
                float maxCombinedStage = (2 * maxStagePerChapter); // 36

                float t_chap3_4 = (float)(combinedStage - 1) / (maxCombinedStage - 1);

                p_common = 0f;
                p_uncommon = 0f;
                p_rare = Mathf.Lerp(0.799f, 0.40f, t_chap3_4); // 희귀가 서서히 사라짐
                p_epic = Mathf.Lerp(0.20f, 0.565f, t_chap3_4); // 에픽이 메인이 됨
                p_legendary = Mathf.Lerp(0.001f, 0.035f, t_chap3_4); // 전설(0.1% -> 3.5%)
                break;
        }

        // --- 확률 보정 ---
        // Lerp 계산으로 인해 합계가 1.0이 아닐 수 있으므로, 
        // 남은 확률을 모두 p_common (또는 p_uncommon)에 할당
        float sum = p_uncommon + p_rare + p_epic + p_legendary;
        if (sum < 1.0f) {
            p_common = 1.0f - sum;
        } else {
            // 확률 합계가 1.0을 넘은 경우 (C2->C3 등)
            // 가장 낮은 등급(p_uncommon 또는 p_rare)에서 초과분을 깎음
            float over = sum - 1.0f;
            if (p_uncommon > over) p_uncommon -= over;
            else if (p_rare > over) p_rare -= over;
            else p_common = 0f; // 보정 실패 시 (일어날 확률 낮음)
        }

        // 0.0 ~ 1.0 사이의 랜덤 값
        float roll = Random.Range(0f, 1f);

        // 가장 높은 등급부터 순서대로 확률을 차감하며 체크
        if (roll < p_legendary) {
            return ItemGrade.Legendary;
        }
        roll -= p_legendary;

        if (roll < p_epic) {
            return ItemGrade.Epic;
        }
        roll -= p_epic;

        if (roll < p_rare) {
            return ItemGrade.Rare;
        }
        roll -= p_rare;

        if (roll < p_uncommon) {
            return ItemGrade.Uncommon;
        }

        // 위 모든 검사를 통과하면 Common
        return ItemGrade.Common;
    }

    public static string GetCategoryFromSkinName(string skinName) {
        if (skinName.StartsWith("HAIR/", System.StringComparison.OrdinalIgnoreCase)) return "hair";
        if (skinName.StartsWith("HEAD/", System.StringComparison.OrdinalIgnoreCase)) return "head";
        if (skinName.StartsWith("BODY/", System.StringComparison.OrdinalIgnoreCase)) return "body";
        if (skinName.StartsWith("RIGHTHAND/", System.StringComparison.OrdinalIgnoreCase)) return "righthand";
        return "unknown";
    }

    private ItemGrade GetGradeFromName(string skinName) {
        string lowerSkinName = skinName.ToLower();
        if (lowerSkinName.Contains("legendary"))
            return ItemGrade.Legendary;
        if (lowerSkinName.Contains("epic"))
            return ItemGrade.Epic;
        if (lowerSkinName.Contains("rare"))
            return ItemGrade.Rare;
        if (lowerSkinName.Contains("uncommon"))
            return ItemGrade.Uncommon;
        if (lowerSkinName.Contains("common"))
            return ItemGrade.Common;
        return ItemGrade.Skin;
    }
}