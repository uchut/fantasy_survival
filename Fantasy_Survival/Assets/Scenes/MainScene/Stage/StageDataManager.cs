using UnityEngine;

public static class StageDataManager {
    private const int STAGES_PER_CHAPTER = 18; // 챕터당 스테이지 수 (그리드 기준)
    private const int TOTAL_CHAPTERS = 4;      // 총 챕터 수

    // 키 형식: "C1_S1_Stars" (챕터 1, 스테이지 1의 별 개수)
    private static string GetStarKey(int chapter, int stage) {
        return $"C{chapter}_S{stage}_Stars";
    }

    /// <summary>
    /// 스테이지가 잠금 해제되었는지 확인합니다.
    /// </summary>
    public static bool IsStageUnlocked(int chapter, int stage) {
        if (chapter < 1 || stage < 1 || chapter > TOTAL_CHAPTERS || stage > STAGES_PER_CHAPTER)
            return false; // 범위 밖

        // 챕터 1, 스테이지 1은 항상 잠금 해제
        if (chapter == 1 && stage == 1)
            return true;

        // 이전 스테이지 (같은 챕터)
        if (stage > 1) {
            // 이전 스테이지(stage-1)를 클리어했는지(별 0개 초과) 확인
            return PlayerPrefs.GetInt(GetStarKey(chapter, stage - 1), 0) > 0;
        }

        // 이전 챕터 (다음 챕터의 첫 스테이지)
        if (stage == 1 && chapter > 1) {
            // 이전 챕터의 마지막(18번째) 스테이지를 클리어했는지 확인
            return PlayerPrefs.GetInt(GetStarKey(chapter - 1, STAGES_PER_CHAPTER), 0) > 0;
        }

        return false; // 기본값은 false
    }

    /// <summary>
    /// 특정 스테이지의 별 개수를 가져옵니다.
    /// (잠겨있으면 -1, 잠금 해제됐지만 클리어 못했으면 0, 클리어했으면 1~3)
    /// </summary>
    public static int GetStars(int chapter, int stage) {
        if (!IsStageUnlocked(chapter, stage)) {
            return -1; // 잠김
        }
        // 잠금 해제되었다면 저장된 값을 가져옴 (기본값 0)
        return PlayerPrefs.GetInt(GetStarKey(chapter, stage), 0);
    }

    /// <summary>
    /// 특정 스테이지의 별 개수를 저장합니다. (기존보다 많을 때만)
    /// </summary>
    public static void SetStars(int chapter, int stage, int stars) {
        string key = GetStarKey(chapter, stage);
        int oldStars = PlayerPrefs.GetInt(key, 0);

        // 새로 얻은 별이 기존 별보다 많을 때만 저장
        if (stars > oldStars) {
            PlayerPrefs.SetInt(key, stars);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// 현재까지 얻은 모든 별의 총합을 계산합니다.
    /// </summary>
    public static int GetTotalEarnedStars() {
        int totalStars = 0;
        for (int c = 1; c <= TOTAL_CHAPTERS; c++) {
            for (int s = 1; s <= STAGES_PER_CHAPTER; s++) {
                int stars = PlayerPrefs.GetInt(GetStarKey(c, s), 0);
                if (stars > 0) {
                    totalStars += stars;
                }
            }
        }
        return totalStars;
    }

    /// <summary>
    /// 획득 가능한 모든 별의 총합을 계산합니다. (스테이지당 3개 기준)
    /// </summary>
    public static int GetTotalPossibleStars() {
        return TOTAL_CHAPTERS * STAGES_PER_CHAPTER * 3;
    }

    /// <summary>
    /// 현재 플레이어가 도전해야 할 첫 번째 스테이지(잠금 해제됐지만 별이 0개)를 찾습니다.
    /// </summary>
    public static (int chapter, int stage) GetCurrentStage() {
        for (int c = 1; c <= TOTAL_CHAPTERS; c++) {
            for (int s = 1; s <= STAGES_PER_CHAPTER; s++) {
                if (IsStageUnlocked(c, s)) {
                    if (GetStars(c, s) == 0) // 잠금 해제됐는데 별이 0개인 첫 스테이지
                    {
                        return (c, s);
                    }
                } else {
                    // 아직 잠금 해제되지 않은 첫 스테이지를 찾으면
                    // 그 이전이 마지막으로 클리어한 스테이지이므로, 여기가 현재 스테이지임
                    // (단, C1S1은 예외)
                    // 이 로직은 GetStars(c,s) == 0 부분에서 이미 처리됨.
                }
            }
        }
        // 모든 스테이지를 클리어했다면 마지막 스테이지 반환
        return (TOTAL_CHAPTERS, STAGES_PER_CHAPTER);
    }
}