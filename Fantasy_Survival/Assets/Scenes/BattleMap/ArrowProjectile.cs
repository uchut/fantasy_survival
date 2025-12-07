using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class ArrowProjectile : MonoBehaviour {
    [SerializeField] private float moveSpeed = 15f;
    [Header("화살 판정 범위")]
    [Tooltip("화살의 Y축(상하) 공격 판정 높이. PlayerAttack의 attackBoxSize.y와 맞추세요.")]
    [SerializeField] private float boxColliderHeight = 1.0f;

    private float damage;
    private LayerMask enemyLayer;
    private Rigidbody2D rb;
    private List<Monster> alreadyHitMonsters = new();

    void Awake() {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;

        if (col is BoxCollider2D boxCol) {
            boxCol.size = new Vector2(boxCol.size.x, boxColliderHeight);
        }
    }

    // =====================================================================
    // 1. [기존 함수 유지] 옛날 코드들이 에러나지 않게 받아주는 역할 (Wrapper)
    // =====================================================================
    public void Initialize(float dmg, float directionX, LayerMask enemies, float calculatedLifetime)
    {
        // float 방향(1 or -1)을 받아서 -> Vector2(1,0) 등으로 변환해서 -> 아래 진짜 함수에게 토스!
        Initialize(dmg, new Vector2(directionX, 0), enemies, calculatedLifetime);
    }

    // =====================================================================
    // 2. [새로운 함수 추가] 진짜 8방향 로직을 처리하는 핵심 함수 (오버로딩)
    // =====================================================================
    public void Initialize(float dmg, Vector2 directionVec, LayerMask enemies, float calculatedLifetime)
    {
        this.damage = dmg;
        this.enemyLayer = enemies;

        // 방향 정규화 (대각선이라고 더 빨라지지 않게)
        directionVec.Normalize();

        // 속도 적용
        rb.linearVelocity = directionVec * moveSpeed;

        float angle = Mathf.Atan2(directionVec.y, directionVec.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0, 0, angle + 180f);

        Destroy(gameObject, calculatedLifetime);
    }

    void OnTriggerEnter2D(Collider2D other) {
        if ((enemyLayer.value & (1 << other.gameObject.layer)) > 0) {
            Monster monster = other.GetComponentInParent<Monster>();
            if (monster != null && !alreadyHitMonsters.Contains(monster)) {
                monster.TakeDamage(damage);
                alreadyHitMonsters.Add(monster);
                Debug.Log($"화살이 {monster.name}에게 {damage}의 데미지를 주었습니다.");
            }
        }
        else if (other.CompareTag("Obstacle")) {
            Destroy(gameObject);
        }
    }
}