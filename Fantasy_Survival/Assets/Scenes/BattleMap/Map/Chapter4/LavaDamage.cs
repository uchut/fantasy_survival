using UnityEngine;

[RequireComponent(typeof(PlayerStatManager))]
public class LavaDamage : MonoBehaviour {
    [Header("데미지 설정")]
    [HideInInspector] private const float damagePerSecond = 10f; // 초당 데미지
    [HideInInspector] private const float damageInterval = 0.5f;
    [HideInInspector] private float damageTimer;

    [Header("안전 구역 설정")]
    [HideInInspector] private const string safeTag = "Lava";
    [HideInInspector] private bool isInSafeZone;

    private PlayerStatManager statManager;
    private GameManager gameManager;
    private const string gameManagerTag = "GameManager";

    void Start()
    {
        statManager = GetComponent<PlayerStatManager>();
        GameObject gameManagerObject = GameObject.FindWithTag(gameManagerTag);

        if (gameManagerObject != null)
        {
            gameManager = gameManagerObject.GetComponent<GameManager>();
        }
        else
        {
            Debug.LogError("오류: 씬에서 '" + gameManagerTag + "' 태그를 가진 GameManager 오브젝트를 찾을 수 없습니다.");
        }
        isInSafeZone = false;
        damageTimer = 0f;
    }

    void Update() {
        if (gameManager != null) {
            if (gameManager.currentChapter == 4) {
                TakeLavaDamageIn();
            }
        }
    }

    public void TakeLavaDamageIn() {
        if (!isInSafeZone) {
            damageTimer += Time.deltaTime;
            if (damageTimer >= damageInterval) {
                statManager.TakeLavaDamage(damagePerSecond);
                damageTimer -= damageInterval;
            }
        } else {
            damageTimer = 0f;
        }
        isInSafeZone = false;
    }


    private void OnTriggerStay2D(Collider2D collision) {
        if (collision.CompareTag(safeTag)) {
            isInSafeZone = true;
        }
    }


}