using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Spine;
using Spine.Unity;
using UnityEngine.UI;

public class SpineCombineSkins : MonoBehaviour {

    [Header("씬(Scene) UI 연결")]
    public Toggle hideLeftWeaponToggle;
    public List<GridCategoryUIPanels> gridUIPanels;

    // --- 내부 변수 ---
    private SkeletonAnimation spineObject;
    private Skin combinedSkin;
    private List<SpineCombineSkins_GridCategoryUI> gridCategoriesData; // 매니저로부터 받아올 '데이터'


    [System.Serializable]
    public class GridCategoryUIPanels {
        public string categoryName;
        public Button categoryButton;
        public GameObject selectionPanel;
        public GameObject buttonPrefab;
    }

    // --- 로직 함수들 ---

    void Awake() {
        // 자신의 Spine 컴포넌트만 찾음
        spineObject = this.GetComponent<SkeletonAnimation>();
        if (spineObject == null) {
            Debug.LogError("SkeletonAnimation 컴포넌트가 없습니다!", this);
            return;
        }
    }

    void Start() {
        if (ItemDataManager.Instance == null) {
            Debug.LogError("ItemDataManager.Instance가 없습니다! 로딩 씬에 매니저가 있는지 확인하세요.", this);
            return;
        }
        // 매니저로부터 데이터 목록을 가져옴
        gridCategoriesData = ItemDataManager.Instance.GetAllCategoryData();


        combinedSkin = new Skin("CombinedSkin");

        // 최종 스킨 적용
        LoadSkins();
        CombineSkins();

        // UI 연결 (삭제 예정)
        foreach (var categoryData in gridCategoriesData) {
            var uiPanelInfo = gridUIPanels.Find(p => p.categoryName.ToLower() == categoryData.categoryName.ToLower());
            if (uiPanelInfo != null) {
                InitializeGridForCategory(categoryData, uiPanelInfo);
            }
        }

        // 토글 리스너 연결 (삭제 예정)
        if (hideLeftWeaponToggle != null)
            hideLeftWeaponToggle.onValueChanged.AddListener((isOn) => {
                ToggleLeftHandWeapon(isOn);
                CombineSkins();
            });
    }


    // 그리드 UI 초기화 (삭제 예정)
    private void InitializeGridForCategory(SpineCombineSkins_GridCategoryUI categoryData, GridCategoryUIPanels uiPanels) {
        if (uiPanels.selectionPanel == null || uiPanels.buttonPrefab == null) return;

        // 1. 카테고리 메인 버튼 설정
        if (uiPanels.categoryButton != null) {
            uiPanels.selectionPanel.SetActive(false);
            uiPanels.categoryButton.onClick.AddListener(() => {
                foreach (var otherUI in gridUIPanels) {
                    if (otherUI.selectionPanel != null && otherUI.categoryName != uiPanels.categoryName) {
                        otherUI.selectionPanel.SetActive(false);
                    }
                }
                uiPanels.selectionPanel.SetActive(!uiPanels.selectionPanel.activeSelf);
            });
        }

        if (categoryData.availableSkins == null) return;

        // 2. 아이템 버튼들 생성
        foreach (string skinName in categoryData.availableSkins) {
            GameObject buttonGO = Instantiate(uiPanels.buttonPrefab, uiPanels.selectionPanel.transform);
            Button button = buttonGO.GetComponent<Button>();
            Image frameImage = buttonGO.GetComponent<Image>();
            Image iconImage = buttonGO.transform.Find("ItemIcon").GetComponent<Image>();

            // --- 데이터는 모두 ItemDataManager에게 물어봄 ---
            JobType requiredJob = ItemDataManager.Instance.GetJobForSkin(skinName);
            ItemGrade grade = ItemDataManager.Instance.GetGradeForSkin(skinName);
            Sprite frameToShow = ItemDataManager.Instance.GetFrameForGrade(grade);
            Sprite iconToShow = ItemDataManager.Instance.GetIconForSkin(categoryData.categoryName, skinName);

            // 직업 제한 체크
            if (requiredJob != JobType.All && requiredJob != (JobType)PlayerPrefs.GetInt(PrefKeys.Job, (int)JobType.Warrior)) {
                button.interactable = false;
                iconImage.color = new Color(0.5f, 0.5f, 0.5f, 0.7f);
            }

            // 등급 프레임 적용
            if (frameImage != null)
                frameImage.sprite = frameToShow;

            // 아이콘 적용 (수동 아이콘이 없으면 자동 생성 요청)
            if (iconToShow == null) {
                // 아이콘 자동 생성은 매니저에게 요청
                iconToShow = ItemDataManager.Instance.GenerateSpriteFromSkin(skinName);
                if (iconToShow == null)
                    Debug.LogWarning($"경고: '{skinName}'에 대한 아이콘을 찾거나 생성하지 못했습니다.", buttonGO);
            }
            if (iconImage != null && iconToShow != null) {
                iconImage.sprite = iconToShow;
                iconImage.preserveAspect = true;
            }

            // 버튼 클릭 리스너
            button.onClick.AddListener(() => {
                ApplySkin(categoryData, skinName);
                uiPanels.selectionPanel.SetActive(false);
            });
        }
    }
    public string GetEquippedSkinName(string categoryName) {
        if (gridCategoriesData == null) {
            gridCategoriesData = ItemDataManager.Instance.GetAllCategoryData();
        }

        var category = gridCategoriesData.Find(c => c.categoryName.ToLower() == categoryName.ToLower());
        if (category != null && category.currentIndex > 0 && category.currentIndex <= category.availableSkins.Length) {
            // currentIndex는 1부터 시작하므로 -1
            return category.availableSkins[category.currentIndex - 1];
        }
        return null; // 장착한 아이템이 없음
    }

    // 스킨 적용
    private void ApplySkin(SpineCombineSkins_GridCategoryUI categoryData, string skinName) {
        int foundIndex = System.Array.IndexOf(categoryData.availableSkins, skinName);
        if (foundIndex != -1)
            categoryData.currentIndex = foundIndex + 1;
        CombineSkins();
        SaveSkins();
    }
    // 외부(ItemDetailPanel)에서 스킨 적용을 요청
    public void ApplySkin(string skinName) {
        if (gridCategoriesData == null) {
            gridCategoriesData = ItemDataManager.Instance.GetAllCategoryData();
        }

        // 1. 이 skinName이 속한 카테고리를 찾습니다.
        SpineCombineSkins_GridCategoryUI targetCategory = null;
        foreach (var category in gridCategoriesData) {
            if (skinName.StartsWith(category.skinPrefix, System.StringComparison.OrdinalIgnoreCase)) {
                targetCategory = category;
                break;
            }
        }

        if (targetCategory != null) {
            // 2. 카테고리 내부의 인덱스를 찾습니다.
            int foundIndex = System.Array.IndexOf(targetCategory.availableSkins, skinName);
            if (foundIndex != -1) {
                // 3. 인덱스(currentIndex)를 업데이트합니다. (1부터 시작)
                targetCategory.currentIndex = foundIndex + 1;

                // 4. 스킨을 조합하고 PlayerPrefs에 저장합니다.
                CombineSkins();
                SaveSkins();
            }
        }
    }
    // 스킨 조합
    public void CombineSkins() {
        if (spineObject == null || spineObject.skeleton == null) return;
        if (combinedSkin == null) combinedSkin = new Skin("CombinedSkin");
        combinedSkin.Clear();
        var skeletonData = spineObject.skeleton.Data;
        foreach (var category in gridCategoriesData) {

            if (category.categoryName.ToLower() == "lefthand")
            {
                continue; // lefthand 무기 생성 막는 코드
            }

            if (category.currentIndex > 0 && category.currentIndex <= category.availableSkins.Length) {
                string skinName = category.availableSkins[category.currentIndex - 1];
                var skin = skeletonData.FindSkin(skinName);
                if (skin != null) {
                    combinedSkin.AddSkin(skin);
                }
            }
        }
        spineObject.skeleton.SetSkin(combinedSkin);
        spineObject.skeleton.SetSlotsToSetupPose();
    }

    // 스킨 저장
    private void SaveSkins() {
        foreach (var category in gridCategoriesData) {
            string lowerCategoryName = category.categoryName.ToLower();
            if (lowerCategoryName == "hair")
                PlayerPrefs.SetInt(PrefKeys.Hair, category.currentIndex);
            else if (lowerCategoryName == "head")
                PlayerPrefs.SetInt(PrefKeys.Head, category.currentIndex);
            else if (lowerCategoryName == "body")
                PlayerPrefs.SetInt(PrefKeys.Body, category.currentIndex);
            else if (lowerCategoryName == "righthand")
                PlayerPrefs.SetInt(PrefKeys.RightHand, category.currentIndex);
        }
        PlayerPrefs.Save();
    }

    // 스킨 로드
    private void LoadSkins() {
        int hairIndex = PlayerPrefs.GetInt(PrefKeys.Hair, 2);
        int headIndex = PlayerPrefs.GetInt(PrefKeys.Head, 2);
        int bodyIndex = PlayerPrefs.GetInt(PrefKeys.Body, 11);
        int rightHandIndex = PlayerPrefs.GetInt(PrefKeys.RightHand, 1);

        foreach (var category in gridCategoriesData) {
            string lowerCategoryName = category.categoryName.ToLower();
            if (lowerCategoryName == "hair")
                category.currentIndex = hairIndex;
            else if (lowerCategoryName == "head")
                category.currentIndex = headIndex;
            else if (lowerCategoryName == "body")
                category.currentIndex = bodyIndex;
            else if (lowerCategoryName == "righthand")
                category.currentIndex = rightHandIndex;
            else if (lowerCategoryName == "lefthand")
                category.currentIndex = 0;
        }
    }

    // 왼손 무기 토글
    public void ToggleLeftHandWeapon(bool hide) {
        if (spineObject == null || spineObject.skeleton == null) return;
        foreach (Slot slot in spineObject.skeleton.Slots) {
            string slotName = slot.Data.Name.ToLower();
            if (slotName.Contains("lefthand") || slotName.Contains("left_hand")) {
                if (hide) {
                    slot.Attachment = null;
                }
            }
        }
    }

    public SpineCombineSkins_GridCategoryUI GetCategoryData(string categoryName) {
        if (gridCategoriesData == null) return null;
        return gridCategoriesData.Find(c => c.categoryName.ToLower() == categoryName.ToLower());
    }

    public void PrintAllSkinNamesToConsole() {
        if (gridCategoriesData == null) {
            Debug.LogError("아직 데이터가 로드되지 않았습니다!");
            return;
        }

        Debug.Log("===== [전체 스킨 목록 출력 (P키)] =====");

        foreach (var category in gridCategoriesData) {
            Debug.Log($"--- Category: {category.categoryName} ---");

            if (category.availableSkins == null || category.availableSkins.Length == 0) {
                Debug.Log(" (이 카테고리에 스킨 없음)");
                continue;
            }

            for (int i = 0; i < category.availableSkins.Length; i++) {
                int userIndex = i + 1; // 1부터 시작하는 인덱스
                string skinName = category.availableSkins[i];
                Debug.Log($"Index: {userIndex} | Name: '{skinName}'");
            }
        }
        Debug.Log("======================================");
    }

}