using UnityEngine;

public class ExpTableGenerator : MonoBehaviour {
    public static ExpTableGenerator Instance { get; private set; }

    [Header("경험치 공식 변수")]
    [Tooltip("1레벨(->2레벨)에 필요한 기본 경험치")]
    public float baseExp = 50f;

    [Tooltip("난이도 곡선 (1.0 = 선형, 1.5 = 일반 RPG, 2.0 = 매우 가파름)")]
    public float powerRate = 1.5f;

    private int[] expTable;
    void Awake() {
        // 싱글톤 로직
        if (Instance == null) {
            // --- 이 게임에서 최초 실행된 경우 ---

            // 1. 이 스크립트(this)를 공용 창고(Instance)에 등록
            Instance = this;

            // 2. 씬이 바뀌어도 이 오브젝트를 파괴하지 말라고 명령
            DontDestroyOnLoad(gameObject);

            // 3. '최초 한 번' 경험치 테이블을 생성
            GenerateExpTable(30);
        } else {
            // --- 이미 Instance가 존재하는 경우 ---
            // 중복이니 나 자신을 파괴
            Destroy(gameObject);
        }
    }

    // 경험치 테이블 생성 함수
    public void GenerateExpTable(int maxLevel) {
        expTable = new int[maxLevel + 1];
        for (int level = 1; level <= maxLevel; level++) {
            float requiredExpFloat = baseExp * Mathf.Pow(level, powerRate);
            expTable[level] = Mathf.RoundToInt(requiredExpFloat);
        }
    }

    // 특정 레벨의 필요 경험치 가져오기
    public int GetExpNeededForLevel(int level) {
        if (level > 0 && level < expTable.Length) {
            return expTable[level];
        }
        Debug.LogWarning("요청한 레벨이 경험치 테이블 범위 밖입니다: " + level);
        return 0;
    }
}