using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }

    [HideInInspector] public int currentChapter = 1;
    [HideInInspector] public int currentStage = 1;
    private float totalStageTime = 180f;
    private float remainingTime;
    public bool IsGamePaused { get; private set; } = false;
    [HideInInspector] public int monstersKilledCount { get; private set; } = 0;

    [Header("--- UI 연결 ---")]
    public Transform mainCanvas;

    [Header("UI 컨테이너")]
    public GameObject healthBarContainer;

    [Header("메인 카메라 연결")]
    public Camera mainGameCamera;

    [Header("1. 입장 패널 (잠깐 뜸)")]
    [SerializeField] private GameObject entryPanel;
    [SerializeField] private TextMeshProUGUI entryPanelText;
    [SerializeField] private float entryPanelDuration = 2.5f;

    [Header("2. 상시 패널")]
    [SerializeField] private TextMeshProUGUI persistentChapterText;
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("3. 스테이지 보상")] 
    [SerializeField] private int itemDropsPerClear; // 클리어 시 드랍할 아이템 개수

    void Awake() {
        if (Instance == null) {
            Instance = this;
        } else {
            Destroy(gameObject);
        }
        if (mainCanvas == null) {
            Debug.LogError("GameManager에 Main Canvas가 연결되지 않았습니다!");
        }
        if (mainGameCamera == null) {
            mainGameCamera = Camera.main;
        }
        if (mainGameCamera == null) {
            Debug.LogError("GameManager에 Main Game Camera가 연결되지 않았습니다! (매우 중요)");
        }
        if (healthBarContainer == null) {
            Debug.LogError("GameManager에 Health Bar Container가 연결되지 않았습니다!");
        }
    }

    void Start() {
        currentChapter = PlayerPrefs.GetInt(PrefKeys.CurrentPlayingChapterKey, 1);
        currentStage = PlayerPrefs.GetInt(PrefKeys.CurrentPlayingStageKey, 1);
        PlayerPrefs.Save();
        SetStageTimeByChapter();
        remainingTime = totalStageTime;
        UpdatePersistentUI();
        StartCoroutine(ShowEntryPanelCoroutine());
        // ActivateCurrentGrid();
        
    }

    void Update() {
        if (!IsGamePaused) {
            UpdateTime();
        }
    }

    private void SetStageTimeByChapter()
    {
        switch (currentChapter)
        {
            case 1:
                // 데모 영상용: 1챕터는 빠르게 클리어하도록 30초 설정
                totalStageTime = 40f;
                break;
            case 2:
                totalStageTime = 80f;
                break;
            case 3:
                totalStageTime = 120f;
                break;
            case 4:
                totalStageTime = 180f;
                break;
            default:
                totalStageTime = 180f;
                break;
        }
        Debug.Log($"챕터 {currentChapter} 시작! 제한 시간: {totalStageTime}초");
    }

    private void UpdateTime() {
        if (remainingTime > 0) {
            remainingTime -= Time.deltaTime;
            UpdateTimerUI();
        } else if (remainingTime <= 0) {
            remainingTime = 0;
            EndStage(true);
        }
    }

    private void UpdatePersistentUI() {
        if (persistentChapterText != null) {
            persistentChapterText.text = $"Chapter {currentChapter}-{currentStage}";
        }
    }

    private void UpdateTimerUI() {
        if (timerText != null) {
            int minutes = Mathf.FloorToInt(remainingTime / 60);
            int seconds = Mathf.FloorToInt(remainingTime % 60);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }
    private IEnumerator ShowEntryPanelCoroutine() {
        if (entryPanel != null) {
            if (entryPanelText != null) {
                entryPanelText.text = $"Chapter {currentChapter}-{currentStage}";
            }
            entryPanel.SetActive(true);
            yield return new WaitForSeconds(entryPanelDuration);
            entryPanel.SetActive(false);
        }
    }

    public void EndStage(bool isClear) {
        this.enabled = false;
        Time.timeScale = 0f;

        if (isClear) {
            Debug.Log("스테이지 클리어!");
            if (healthBarContainer != null) {
                healthBarContainer.SetActive(false);
            }
            int monsterCount = 0;
            if (MonsterSpawner.Instance != null) {
                monsterCount = MonsterSpawner.Instance.GetCurrentMonsterCount();
            } else {
                Debug.LogWarning("MonsterSpawner.Instance를 찾을 수 없어 몬스터 수를 0으로 간주합니다.");
            }
            int starsEarned = 1;
            if (monsterCount == 0) {
                starsEarned = 3;
            } else if (monsterCount <= 10) {
                starsEarned = 2;
            }
            Debug.Log($"획득한 별: {starsEarned} (남은 몬스터: {monsterCount})");

            // ⬇️ === 여기가 핵심 수정 부분입니다 === ⬇️

            // 아이템 드랍 시뮬레이션
            if (starsEarned == 3) {
                itemDropsPerClear = 4;
            } else if (starsEarned == 2) {
                itemDropsPerClear = 2;
            } else {
                itemDropsPerClear = 1;
            }
            List<string> totalDroppedItems = new List<string>();
            for (int i = 0; i < itemDropsPerClear; i++) {
                // ItemDataManager에게 챕터/스테이지 기준으로 아이템 1개씩 15번 물어봄
                string droppedItemSkinName = ItemDataManager.Instance.GetRandomEquipmentDrop(currentChapter, currentStage);

                if (!string.IsNullOrEmpty(droppedItemSkinName)) {
                    totalDroppedItems.Add(droppedItemSkinName);
                }
            }

            // (B) 중복 아이템 개수 세기 (Stacking)
            // Key: 아이템 이름(SkinName), Value: 개수(Count)
            Dictionary<string, int> aggregatedDrops = new Dictionary<string, int>();

            foreach (string skinName in totalDroppedItems) {
                if (aggregatedDrops.ContainsKey(skinName)) {
                    // 이미 딕셔너리에 있으면 개수 +1
                    aggregatedDrops[skinName]++;
                } else {
                    // 처음 나온 아이템이면 1로 추가
                    aggregatedDrops.Add(skinName, 1);

                    // (중요) 인벤토리에도 1개씩 추가 (15개 아이템 중복 로직과 별개)
                    InventoryManager.Instance.AddItem(skinName, 1);
                    Debug.Log($"아이템 드랍! 등급: {ItemDataManager.Instance.GetGradeForSkin(skinName)}, 아이템: {skinName}");
                }
            }
            // ⬆️ =================================== ⬆️

            int goldGained = CalculateGoldReward(starsEarned, monstersKilledCount);
            int expGained = CalculateExpReward(starsEarned, monstersKilledCount);
            bool didLevelUp = false;
            if (PlayerStatManager.Instance != null) {
                didLevelUp = PlayerStatManager.Instance.AddRewards(goldGained, expGained);
            }
            StageDataManager.SetStars(currentChapter, currentStage, starsEarned);

            // ⬇️ (C) PanelManager에게 'string' 대신 'Dictionary'를 전달
            if (PanelManager.Instance != null && PlayerStatManager.Instance != null) {
                PanelManager.Instance.ShowClearPanel(
                    starsEarned,
                    goldGained,
                    expGained,
                    PlayerStatManager.Instance.currentLevel,
                    PlayerStatManager.Instance.currentExp,
                    PlayerStatManager.Instance.expToNextLevel,
                    didLevelUp,
                    aggregatedDrops // ⬅️ 마지막 인자가 string에서 Dictionary<string, int>로 변경됨
                );
            }
        } else {
            Debug.Log("스테이지 실패 (플레이어 사망)");
            if (PanelManager.Instance != null) {
                PanelManager.Instance.ShowDeathPanel();
            }
        }
    }

    public void AddKillCount() {
        monstersKilledCount++;
    }

    private int CalculateGoldReward(int stars, int kills) {
        // 예시: (챕터*10 + 스테이지*2) * 별 개수 + (처치 1마리당 1 골드)
        int baseGold = (currentChapter * 10) + (currentStage * 2);
        int starBonus = baseGold * stars;
        int killBonus = kills * 1; // ⬅️ 몬스터 1마리당 1골드 (조정 가능)

        return starBonus + killBonus;
    }

    private int CalculateExpReward(int stars, int kills) {
        // 예시: (챕터*5 + 스테이지*1) * 별 개수 + (처치 1마리당 2 경험치)
        int baseExp = (currentChapter * 5) + (currentStage * 1);
        int starBonus = baseExp * stars;
        int killBonus = kills * 2; // ⬅️ 몬스터 1마리당 2경험치 (조정 가능)

        return starBonus + killBonus;
    }


    /// <summary>
    /// 게임을 일시정지(true)하거나 재개(false)합니다.
    /// (씬의 'Pause' 버튼이 OnClick()으로 이 함수를 호출해야 합니다)
    /// </summary>
    public void TogglePause(bool pause) {
        IsGamePaused = pause;

        if (pause) {
            // 게임 정지
            Time.timeScale = 0f;
            // 패널 매니저에게 정지 패널을 띄우라고 '명령'
            if (PanelManager.Instance != null)
                PanelManager.Instance.ShowPausePanel();
        } else {
            // 게임 재개
            Time.timeScale = 1f;
            // 패널 매니저에게 정지 패널을 숨기라고 '명령'
            if (PanelManager.Instance != null)
                PanelManager.Instance.HidePausePanel();
        }
    }

    /// <summary>
    /// 'Restart' 버튼이 호출: 현재 씬(BattleScene)을 다시 로드합니다.
    /// </summary>
    public void RestartGame() {
        // 1. 시간 되돌리기 (필수)
        Time.timeScale = 1f;
        // 2. 현재 활성화된 씬의 이름을 가져와서 다시 로드
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// 'Give Up' 버튼이 호출: 메인 씬으로 돌아갑니다.
    /// (PanelManager의 ClosePanelsAndReturn 함수가 이 기능을 이미 갖고 있음)
    /// </summary>
    public void GiveUpGame() {
        if (PanelManager.Instance != null) {
            PanelManager.Instance.ClosePanelsAndReturn();
        }
    }
}