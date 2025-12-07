using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class PanelManager : MonoBehaviour {
    public static PanelManager Instance { get; private set; }

    [Header("1. 클리어 패널")]
    [SerializeField] private GameObject clearPanel;
    [SerializeField] private List<GameObject> starObjects;
    [SerializeField] private Slider playerExpSlider;
    [SerializeField] private List<TextMeshProUGUI> playerLevelTexts;
    [SerializeField] private TextMeshProUGUI playerExpText;
    [SerializeField] private Button closeClearPanelButton;

    [Header("2. 레벨업 패널")]
    [SerializeField] private GameObject levelUpPanel;
    [SerializeField] private Button closeLevelUpButton;

    [Header("3. 사망 패널")]
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private Button reviveButton;         // "젬으로 클리어" 버튼
    [SerializeField] private TextMeshProUGUI reviveCostText;   // 필요 젬 텍스트
    [SerializeField] private Button exitButton;
    [SerializeField] private int reviveGemCost = 100;    // 클리어에 필요한 젬

    [Header("클리어 보상 아이템")]
    [SerializeField] private GameObject itemRewardSlot; // ⬅️ 아이템을 표시할 슬롯 (부모 오브젝트)
    [SerializeField] private Image itemRewardIcon;   // ⬅️ 아이템 아이콘 이미지
    [SerializeField] private TextMeshProUGUI itemRewardName; // ⬅️ 아이템 이름 텍스트
    [SerializeField] private GameObject itemRewardFrame;

    [Header("5. 일시정지 & 설정 패널")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingPanel;
    [SerializeField] private Button continueButton;     // ⬅️ Pause 패널의 'Continue'
    [SerializeField] private Button restartButton;      // ⬅️ Pause 패널의 'Restart'
    [SerializeField] private Button giveupButton;       // ⬅️ Pause 패널의 'Give Up'
    [SerializeField] private Button settingButton;      // ⬅️ Pause 패널의 'Setting'

    [Header("클리어 패널 보상 UI")]
    [Tooltip("RewardItem 호리즌탈 레이아웃 그룹")]
    [SerializeField] private Transform rewardItemLayoutGroup;
    [Tooltip("Item 프리팹")]
    [SerializeField] private GameObject dropItemPrefab;
    [SerializeField] private GameObject coinRewardPrefab;


    void Awake() {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (continueButton != null)
            continueButton.onClick.AddListener(OnClick_Continue);
        if (restartButton != null)
            restartButton.onClick.AddListener(OnClick_Restart);
        if (giveupButton != null)
            giveupButton.onClick.AddListener(OnClick_GiveUp);
        if (settingButton != null)
            settingButton.onClick.AddListener(OnClick_Setting);
        if (clearPanel != null) clearPanel.SetActive(false);
        if (levelUpPanel != null) levelUpPanel.SetActive(false);
        if (deathPanel != null) deathPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingPanel != null) settingPanel.SetActive(false);
    }
    public void ShowDeathPanel() {
        clearPanel.SetActive(false);
        levelUpPanel.SetActive(false);

        deathPanel.SetActive(true);
        if (reviveCostText != null) {
            reviveCostText.text = reviveGemCost.ToString();
        }
    }
    public void OnReviveClicked() {
        int currentGems = PlayerPrefs.GetInt(PrefKeys.Gem, 0);
        if (currentGems >= reviveGemCost) {
            int newGemAmount = currentGems - reviveGemCost;
            PlayerPrefs.SetInt(PrefKeys.Gem, newGemAmount);
            PlayerPrefs.Save();
            if (ControlText.Instance != null) {
                ControlText.Instance.UpdateAllText();
            }
            if (GameManager.Instance != null) {
                StageDataManager.SetStars(
                    GameManager.Instance.currentChapter,
                    GameManager.Instance.currentStage,
                    1 // 별 1개로 저장
                );
            }
            ClosePanelsAndReturn();
        } else {
            // 젬 부족
            Debug.Log("젬이 부족합니다!");
            // (선택 사항: 젬 부족 팝업을 띄우거나 버튼을 흔드는 효과)
        }
    }

    public void ShowClearPanel(int stars, int goldGained, int expGained, // expGained는 받지만 표시는 안 함
                               int newLevel, int newCurrentExp, int expToNextLevel, bool didLevelUp,
                               Dictionary<string, int> droppedItems) {
        clearPanel.SetActive(true);
        for (int i = 0; i < starObjects.Count; i++) {
            starObjects[i].SetActive(i < stars);
        }
        string levelString = newLevel.ToString();
        foreach (TextMeshProUGUI levelText in playerLevelTexts) {
            if (levelText != null) {
                levelText.text = levelString;
            }
        }
        playerExpText.text = $"{newCurrentExp} / {expToNextLevel}";

        if (rewardItemLayoutGroup == null || dropItemPrefab == null) {
            Debug.LogError("PanelManager에 보상 UI 프리팹/레이아웃이 설정되지 않았습니다!");
            return;
        }
        foreach (Transform child in rewardItemLayoutGroup) {
            Destroy(child.gameObject);
        }

        // 2_prv. 획득한 골드
        if (coinRewardPrefab != null) {
            GameObject coinGO = Instantiate(coinRewardPrefab, rewardItemLayoutGroup);

            // "Text" 오브젝트를 찾아서 골드 텍스트 설정 (ToString("N0")는 1234처럼 콤마를 찍어줍니다)
            TextMeshProUGUI coinText = coinGO.transform.Find("Text").GetComponent<TextMeshProUGUI>();
            if (coinText != null) {
                coinText.text = goldGained.ToString("N0");
            }
        }

        // 2. 획득한 아이템 목록(Dictionary)을 순회하며 프리팹 생성
        foreach (var item in droppedItems) {
            string skinName = item.Key;
            int count = item.Value;

            // 3. 프리팹 생성 및 부모 설정
            GameObject itemGO = Instantiate(dropItemPrefab, rewardItemLayoutGroup);

            // 4. 프리팹 내부 컴포넌트 찾기
            // Image itemFrame = itemGO.GetComponent<Image>(); // "DropItem(배경)"
            Image itemIcon = itemGO.transform.Find("ItemIcon").GetComponent<Image>();
            TextMeshProUGUI itemCountText = itemGO.transform.Find("Text").GetComponent<TextMeshProUGUI>();

            // 5. 데이터 매니저에서 아이템 정보 가져오기
            string categoryName = ItemDataManager.GetCategoryFromSkinName(skinName);
            ItemGrade grade = ItemDataManager.Instance.GetGradeForSkin(skinName);
            Sprite frameSprite = ItemDataManager.Instance.GetFrameForGrade(grade);
            Sprite iconSprite = ItemDataManager.Instance.GetIconForSkin(categoryName, skinName);
            if (iconSprite == null) {
                iconSprite = ItemDataManager.Instance.GenerateSpriteFromSkin(skinName);
            }

            // 6. UI에 적용
            // if (itemFrame != null) itemFrame.sprite = frameSprite;
            if (itemIcon != null) itemIcon.sprite = iconSprite;
            
            // 7. 획득 개수(Text) 처리 (요청 사항)
            if (itemCountText != null) {
                if (count > 1) {
                    itemCountText.text = "x" + count.ToString();
                    itemCountText.gameObject.SetActive(true);
                } else {
                    itemCountText.gameObject.SetActive(false); // 1개면 텍스트 숨김
                }
            }
        }





        if (didLevelUp) {
            levelUpPanel.SetActive(true);
        }
        if (playerExpSlider != null) {
            if (expToNextLevel > 0) {
                playerExpSlider.value = (float)newCurrentExp / (float)expToNextLevel;
            } else {
                // 만렙 등으로 인해 필요 경험치가 0이면 슬라이더를 꽉 채움
                playerExpSlider.value = 1f;
            }
        }
    }
    public void CloseLevelUpPanel() {
        levelUpPanel.SetActive(false);
    }

    public void ClosePanelsAndReturn() {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainScene");
    }

    public void ShowPausePanel() {
        pausePanel.SetActive(true);
        settingPanel.SetActive(false); // ⬅️ (혹시 켜져있었다면 끔)
    }

    /// <summary>
    /// GameManager가 호출: 일시정지 패널을 끕니다.
    /// </summary>
    public void HidePausePanel() {
        pausePanel.SetActive(false);
        settingPanel.SetActive(false);
    }

    public void OnClick_Continue() {
        if (GameManager.Instance != null)
            GameManager.Instance.TogglePause(false);
    }

    public void OnClick_Restart() {
        if (GameManager.Instance != null)
            GameManager.Instance.RestartGame();
    }

    public void OnClick_GiveUp() {
        ClosePanelsAndReturn();
    }

    public void OnClick_Setting() {
        settingPanel.SetActive(true);
    }

    public void CloseSettingPanel() {
        settingPanel.SetActive(false);
    }

}