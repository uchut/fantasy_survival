using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class MonsterSpawner : MonoBehaviour {
    public static MonsterSpawner Instance { get; private set; }

    [Header("몬스터 프리팹 (티어별)")]
    public List<GameObject> tier1MonsterPrefabs;
    public List<GameObject> tier2MonsterPrefabs;
    public List<GameObject> tier3MonsterPrefabs;

    [Header("스폰 프레임 꼭지점")]
    private Vector2 topVertex = new Vector2(0, 7.5f);
    private Vector2 leftVertex = new Vector2(-15f, 0);
    private Vector2 bottomVertex = new Vector2(0, -7.5f);
    private Vector2 rightVertex = new Vector2(15f, 0);

    [Header("스폰 타이밍")]
    [SerializeField] private float spawnInterval = 2.0f;
    private float initialDelay = 5.0f;

    [Header("챕터/스테이지 설정")]
    [Tooltip("챕터당 최대 스테이지 수 (확률 계산용)")]
    [SerializeField] private int maxStagePerChapter = 18;
    [Tooltip("혼합 챕터에서 상위 티어가 나올 기본 확률 (Stage 1)")]
    [Range(0f, 1f)]
    [SerializeField] private float baseHigherTierChance = 0f; // 0%
    [Tooltip("혼합 챕터에서 상위 티어가 나올 최대 확률 (Max Stage)")]
    [Range(0f, 1f)]
    [SerializeField] private float maxHigherTierChance = 1f; // 100%

    [Header("Hierarchy 관리 (선택 사항)")]
    [SerializeField] private Transform monsterContainer;

    private List<GameObject> spawnedMonsters = new List<GameObject>();
    private Coroutine spawnCoroutine;
    private void Awake() {
        if (Instance == null) {
            Instance = this;
        } else {
            Destroy(gameObject);
        }
    }

    private void Start() {
        if (tier1MonsterPrefabs.Count == 0 && tier2MonsterPrefabs.Count == 0 && tier3MonsterPrefabs.Count == 0) {
            Debug.LogError("스폰할 몬스터가 없습니다! 모든 티어 리스트가 비어있습니다.");
            return;
        }

        // 확률 계산 시 0으로 나누기 방지
        if (maxStagePerChapter < 2) {
            maxStagePerChapter = 2;
        }

        spawnCoroutine = StartCoroutine(SpawnCoroutine());
    }
    private IEnumerator SpawnCoroutine() {
        yield return new WaitForSeconds(initialDelay);

        while (true) {
            spawnedMonsters.RemoveAll(monster => monster == null);
            SpawnMonster();
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private void SpawnMonster() {

        int currentChapter = 1;
        int currentStage = 1;

        if (GameManager.Instance != null) {
            currentChapter = GameManager.Instance.currentChapter;
            currentStage = GameManager.Instance.currentStage;
        } else {
            Debug.LogWarning("GameManager.Instance를 찾을 수 없어 1-1 기준으로 스폰합니다.");
        }

        // 챕터 및 스테이지에 맞는 몬스터 선택
        GameObject prefabToSpawn = GetMonsterPrefabForStage(currentChapter, currentStage);

        if (prefabToSpawn == null) {
            Debug.LogError($"스폰할 몬스터 프리팹을 찾을 수 없습니다. (챕터:{currentChapter}, 스테이지:{currentStage})");
            return;
        }

        // 몬스터 스폰
        Vector3 spawnPosition = GetRandomSpawnPointOnFrame();
        GameObject newMonster = Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity);
        if (monsterContainer != null) {
            newMonster.transform.SetParent(monsterContainer);
        }

        spawnedMonsters.Add(newMonster);
    }

    // 몬스터 티어 결정
    private GameObject GetMonsterPrefabForStage(int chapter, int stage) {
        // 스테이지 값이 1보다 작으면 1로 고정
        if (stage < 1) stage = 1;

        GameObject chosenPrefab = null;
        float probability = 0f; // 상위 티어 몬스터가 나올 확률

        switch (chapter) {
            case 1:
                // 1챕터: 1티어 몬스터만
                chosenPrefab = GetRandomMonsterPrefabFromTier(1);
                break;

            case 2:
                // 2챕터: 1티어 + 2티어
                // 스테이지에 따라 2티어 확률 증가 (5.6% ~ 100%)
                probability = Mathf.Lerp(baseHigherTierChance, maxHigherTierChance, (float)(stage - 1) / (maxStagePerChapter - 1));

                if (Random.value < probability) {
                    chosenPrefab = GetRandomMonsterPrefabFromTier(2);
                } else {
                    chosenPrefab = GetRandomMonsterPrefabFromTier(1);
                }

                // (폴백) 만약 2티어 리스트가 비어있으면 1티어로 대체
                if (chosenPrefab == null) chosenPrefab = GetRandomMonsterPrefabFromTier(1);
                break;

            case 3:
                // 3챕터: 2티어 + 3티어
                // 스테이지에 따라 3티어 확률 증가 (예: 10% ~ 50%)
                probability = Mathf.Lerp(baseHigherTierChance, maxHigherTierChance, (float)(stage - 1) / (maxStagePerChapter - 1));

                if (Random.value < probability) {
                    chosenPrefab = GetRandomMonsterPrefabFromTier(3);
                } else {
                    chosenPrefab = GetRandomMonsterPrefabFromTier(2);
                }

                // (폴백) 만약 3티어 리스트가 비어있으면 2티어로 대체
                if (chosenPrefab == null) chosenPrefab = GetRandomMonsterPrefabFromTier(2);
                break;

            case 4:
                // 4챕터: 4티어 몬스터만
                chosenPrefab = GetRandomMonsterPrefabFromTier(3);
                break;

            default:
                Debug.LogWarning($"알 수 없는 챕터({chapter})가 요청되었습니다. 기본 1티어를 사용합니다.");
                chosenPrefab = GetRandomMonsterPrefabFromTier(1);
                break;
        }

        // 만약 모든 로직 후에도 프리팹이 없다면
        if (chosenPrefab == null) {
            // 다른 티어라도 찾아서 스폰 시도
            chosenPrefab = GetRandomMonsterPrefabFromTier(1) ??
                         GetRandomMonsterPrefabFromTier(2) ??
                         GetRandomMonsterPrefabFromTier(3) ??
                         GetRandomMonsterPrefabFromTier(4);
        }

        return chosenPrefab;
    }


    private Vector3 GetRandomSpawnPointOnFrame() {
        int side = Random.Range(0, 4);
        float t = Random.Range(0f, 1f);
        Vector2 spawnPoint = Vector2.zero;
        switch (side) {
            case 0:
                spawnPoint = Vector2.Lerp(topVertex, leftVertex, t);
                break;
            case 1:
                spawnPoint = Vector2.Lerp(leftVertex, bottomVertex, t);
                break;
            case 2:
                spawnPoint = Vector2.Lerp(bottomVertex, rightVertex, t);
                break;
            case 3:
                spawnPoint = Vector2.Lerp(rightVertex, topVertex, t);
                break;
        }
        return new Vector3(spawnPoint.x, spawnPoint.y, 0f);
    }

    private GameObject GetRandomMonsterPrefabFromTier(int tier) {
        List<GameObject> selectedTierList = null;
        switch (tier) {
            case 1:
                selectedTierList = tier1MonsterPrefabs;
                break;
            case 2:
                selectedTierList = tier2MonsterPrefabs;
                break;
            case 3:
                selectedTierList = tier3MonsterPrefabs;
                break;
            default:
                Debug.LogWarning($"알 수 없는 티어({tier})가 요청되었습니다. 기본 1티어를 사용합니다.");
                selectedTierList = tier1MonsterPrefabs;
                break;
        }
        if (selectedTierList != null && selectedTierList.Count > 0) {
            int prefabIndex = Random.Range(0, selectedTierList.Count);
            return selectedTierList[prefabIndex];
        } else {
            // 오류 대신 null을 반환해서, GetMonsterPrefabForStage 함수가 폴백(Fallback) 처리를 할 수 있도록 변경
            return null;
        }
    }
    public int GetCurrentMonsterCount() {
        spawnedMonsters.RemoveAll(monster => monster == null);
        return spawnedMonsters.Count;
    }
}