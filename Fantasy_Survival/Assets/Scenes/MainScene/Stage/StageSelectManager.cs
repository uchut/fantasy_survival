using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class StageSelectManager : MonoBehaviour {
    [Header("챕터 네비게이션")]
    public TextMeshProUGUI chapterTitleText;
    public Button nextChapterButton;
    public Button prevChapterButton;

    [Header("챕터 페이지 포커스")]
    [Tooltip("Focus_1, Focus_2, Focus_3, Focus_4 오브젝트를 순서대로 연결합니다.")]
    public List<GameObject> chapterFocusIndicators;

    [Header("별 개수")]
    public TextMeshProUGUI starCountText;

    [Header("스테이지 그리드")]
    public Transform gridParent; // 그리드 레이아웃 그룹이 있는 'Content' 오브젝트

    [Header("스테이지 프리팹")]
    public GameObject stageLockPrefab;     // 잠긴 상태 (회색 자물쇠)
    public GameObject stageClearPrefab;   // 잠금 해제 (회색)
    public GameObject stageCurrentPrefab;  // 현재 진행 (갈색)

    // --- 설정 ---
    private const int STAGES_PER_CHAPTER = 18;
    private const int TOTAL_CHAPTERS = 4;
    private int currentChapter = 1;

    // 생성된 버튼들을 관리하기 위한 리스트
    private List<GameObject> spawnedButtons = new List<GameObject>();

    void Start() {
        // 챕터 이동 버튼에 함수 연결
        nextChapterButton.onClick.AddListener(NextChapter);
        prevChapterButton.onClick.AddListener(PrevChapter);

        // 플레이어가 현재 도전해야 할 챕터에서 시작
        (int currentC, int currentS) = StageDataManager.GetCurrentStage();
        currentChapter = currentC;

        // UI 전체 새로고침
        UpdateUI();
    }

    // 씬으로 돌아올 때 (예: 스테이지 클리어 후) UI를 갱신하기 위해 OnEnable 사용
    void OnEnable() {
        UpdateUI();
    }



    // 별, 챕터 제목, 스테이지 그리드 등 UI 전체를 새로고침
    private void UpdateUI() {
        chapterTitleText.text = $"Chapter {ToRoman(currentChapter)}";
        int earnedStars = StageDataManager.GetTotalEarnedStars();
        int totalStars = StageDataManager.GetTotalPossibleStars();
        starCountText.text = $"{earnedStars} / {totalStars}";
        prevChapterButton.interactable = (currentChapter > 1);
        nextChapterButton.interactable = (currentChapter < TOTAL_CHAPTERS);
        UpdateChapterFocus();
        PopulateStageGrid();
    }

    // 현재 챕터에 맞게 스테이지 버튼들을 생성
    private void PopulateStageGrid() {
        foreach (GameObject button in spawnedButtons) {
            Destroy(button);
        }
        spawnedButtons.Clear();

        (int currentC, int currentS) = StageDataManager.GetCurrentStage();

        for (int i = 1; i <= STAGES_PER_CHAPTER; i++) {
            int stage = i;
            GameObject prefabToSpawn = null;

            int stars = StageDataManager.GetStars(currentChapter, stage); // -1, 0, 1-3
            bool isCurrent = (currentChapter == currentC && stage == currentS);

            // 2. 상태에 따라 프리팹 결정
            if (isCurrent) {
                prefabToSpawn = stageCurrentPrefab; // 갈색 (StageCurBtn)
            } else if (stars == -1) // 잠김
              {
                prefabToSpawn = stageLockPrefab; // 자물쇠 (StageLockBtn)
            } else // 잠금 해제됨 (stars >= 0)
              {
                prefabToSpawn = stageClearPrefab; // 회색 (StageClearBtn)
            }

            GameObject buttonGO = Instantiate(prefabToSpawn, gridParent);
            spawnedButtons.Add(buttonGO);

            // 3. 생성된 버튼에 스크립트가 있다면 정보 설정
            StageButtonInfo stageInfo = buttonGO.GetComponent<StageButtonInfo>();
            if (stageInfo != null) {
                // StageClearBtn 또는 StageCurBtn이므로
                // 번호와 별 개수를 설정해줍니다.
                stageInfo.Setup(currentChapter, stage, stars);
            }
        }
    }

    private void UpdateChapterFocus() {
        if (chapterFocusIndicators == null) return;

        // 리스트의 모든 인디케이터를 순회
        for (int i = 0; i < chapterFocusIndicators.Count; i++) {
            if (chapterFocusIndicators[i] != null) {
                bool isActive = (i == currentChapter - 1);
                chapterFocusIndicators[i].SetActive(isActive);
            }
        }
    }

    // --- 버튼 콜백 함수 ---

    public void NextChapter() {
        if (currentChapter < TOTAL_CHAPTERS) {
            currentChapter++;
            UpdateUI();
        }
    }

    public void PrevChapter() {
        if (currentChapter > 1) {
            currentChapter--;
            UpdateUI();
        }
    }

    // 1 -> "I", 2 -> "II" 변환 헬퍼
    private string ToRoman(int number) {
        switch (number) {
            case 1: return "I";
            case 2: return "II";
            case 3: return "III";
            case 4: return "IV";
            default: return number.ToString();
        }
    }
}