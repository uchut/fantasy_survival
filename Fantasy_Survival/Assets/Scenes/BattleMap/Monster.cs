using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Monster : MonoBehaviour {
    private float maxHealth;
    private float currentHealth;
    private float damage;

    [Header("사망 설정")]
    [SerializeField] private float deathAnimationTime = 1.2f;

    [Header("AI 설정")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float attackRange = 1f;
    [SerializeField] private float attackCooldown = 2f;
    [SerializeField] private float attackAnimationTime = 0.5f;
    [SerializeField] private float hurtAnimationTime = 0.3f;

    [Header("공격 로직 설정")]
    [SerializeField] private Vector2 attackOffset;
    [SerializeField] private Vector2 attackBoxSize = new Vector2(1.0f, 1.0f);
    [SerializeField] private LayerMask playerLayer;

    [Header("체력바 UI 설정")]
    [SerializeField] private GameObject healthBarPrefab;
    [SerializeField] private Vector3 healthBarOffset = new Vector3(0, 1.2f, 0);
    private EnemyHealthBar myHealthBar;

    private enum State { Idle, Chasing, Attacking, Hurt, Dead }
    private State currentState;
    private Transform player;
    private float lastAttackTime = -999f;
    private Transform visualChild;
    private Animator animator;
    private Rigidbody2D rb;
    private Collider2D col;
    private int currentChapter;
    private int currentStage;

    private GameManager gameManager;

    void Start() {
        // 컴포넌트 참조 로드
        InitializeComponents();
        // 스탯 계산 및 초기화
        InitializeStats();
        // AI 및 플레이어 타겟 설정
        InitializeAI();
        // 체력바 UI 생성
        InitializeHealthBar();
    }

    // 컴포넌트 참조 로드
    private void InitializeComponents() {
        animator = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        if (animator != null) {
            visualChild = animator.transform;
        }
        gameManager = GameManager.Instance; // GameManager 참조 캐싱
    }

    // 스탯 계산 및 초기화
    private void InitializeStats() {
        if (gameManager != null) {
            currentChapter = gameManager.currentChapter;
            currentStage = gameManager.currentStage;
        }
        string prefabName = this.gameObject.name.Replace("(Clone)", "");
        (this.maxHealth, this.damage) = MonsterStatManager.GetFinalStats(prefabName, currentChapter, currentStage);
        this.currentHealth = this.maxHealth;

        Debug.Log($"몬스터 생성: {this.name}, 최종HP: {this.maxHealth}, 최종DMG: {this.damage}");
    }

    // 플레이어 타겟 설정, AI 상태 초기화
    private void InitializeAI() {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) {
            player = playerObject.transform;
            SwitchState(State.Chasing);
        } else {
            currentState = State.Idle;
            Debug.LogWarning("씬에 'Player' 태그를 가진 오브젝트가 없습니다!", this);
        }
    }

    void Update() {
        FollowPlayer();
    }

    void FixedUpdate() {
        MonsterMove();
    }

    private void InitializeHealthBar() {
        if (healthBarPrefab == null) return;

        Transform containerToUse = null;
        if (GameManager.Instance != null && GameManager.Instance.healthBarContainer != null) {
            containerToUse = GameManager.Instance.healthBarContainer.transform;
        } else {
            Debug.LogError("GameManager 또는 Health Bar Container를 찾을 수 없습니다!");
            return;
        }

        // 컨테이너의 자식으로 체력 바 프리팹을 생성
        GameObject hbInstance = Instantiate(healthBarPrefab, containerToUse);
        myHealthBar = hbInstance.GetComponent<EnemyHealthBar>();
        myHealthBar.target = this.transform;
        myHealthBar.worldOffset = this.healthBarOffset;
    }
    private void FollowPlayer() {
        if (currentState == State.Dead || player == null || currentState == State.Attacking || currentState == State.Hurt) {
            return;
        }
        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        bool isCooldownReady = (Time.time >= lastAttackTime + attackCooldown);

        if (distanceToPlayer <= attackRange) {
            if (isCooldownReady) {
                PerformAttack();
            } else {
                SwitchState(State.Idle);
            }
        } else {
            SwitchState(State.Chasing);
        }
    }
    private void MonsterMove() {
        if (currentState == State.Chasing && player != null) {
            Vector2 direction = (player.position - transform.position).normalized;
            rb.linearVelocity = direction * moveSpeed;
            if (visualChild != null) {
                if (direction.x > 0.01f) visualChild.localScale = new Vector3(-1, 1, 1);
                else if (direction.x < -0.01f) visualChild.localScale = new Vector3(1, 1, 1);
            }
        }
    }

    private void SwitchState(State newState) {
        if (currentState == newState || currentState == State.Dead) return;
        currentState = newState;
        switch (currentState) {
            case State.Idle:
                rb.linearVelocity = Vector2.zero;
                animator.SetTrigger("idle");
                break;

            case State.Chasing:
                animator.SetTrigger("move");
                break;

            case State.Attacking:
                rb.linearVelocity = Vector2.zero;
                break;
            case State.Hurt:
                rb.linearVelocity = Vector2.zero;
                animator.SetTrigger("hurt");
                break;
        }
    }
    private void PerformAttack() {
        SwitchState(State.Attacking);
        lastAttackTime = Time.time;
        if (player.position.x > transform.position.x)
            visualChild.localScale = new Vector3(-1, 1, 1);
        else
            visualChild.localScale = new Vector3(1, 1, 1);

        animator.SetTrigger("attack");

        // (참고) 공격 애니메이션의 특정 시점에 데미지를 주려면
        // 이 로직을 Invoke로 0.2초 정도 딜레이를 주는 것도 가능
        // 여기서는 즉시 데미지를 줌
        DetectAndDamagePlayer();

        Invoke(nameof(RecoverFromAttack), attackAnimationTime);
    }

    private void DetectAndDamagePlayer() {
        // 이번 공격에 이미 맞은 플레이어 기록 (멀티플레이어 대비)
        List<PlayerStatManager> alreadyHitPlayers = new List<PlayerStatManager>();

        Vector2 monsterPos = transform.position;
        float facingDirection = visualChild.localScale.x > 0 ? 1f : -1f;

        Vector2 attackCenter = monsterPos;
        attackCenter.x += (attackOffset.x * facingDirection);
        attackCenter.y += attackOffset.y;

        // 범위 내 'playerLayer'에 속한 모든 콜라이더 감지
        Collider2D[] hitPlayers = Physics2D.OverlapBoxAll(
            attackCenter,
            attackBoxSize,
            0f,
            playerLayer
        );

        foreach (Collider2D playerCollider in hitPlayers) {
            PlayerStatManager playerStats = playerCollider.GetComponent<PlayerStatManager>();
            if (playerStats != null && !alreadyHitPlayers.Contains(playerStats) && !playerStats.isDead) {
                playerStats.TakeDamage(this.damage);
                alreadyHitPlayers.Add(playerStats);
                Debug.Log($"몬스터가 플레이어에게 {this.damage} 데미지!");
            }
        }
    }

    private void RecoverFromAttack() {
        if (currentState != State.Dead) {
            SwitchState(State.Idle);
        }
    }

    public void TakeDamage(float damageAmount) {
        // 이미 죽었거나, 이미 맞고 있는 중이면 중복 실행 방지
        if (currentState == State.Dead || currentState == State.Hurt) return;

        currentHealth -= damageAmount;
        if (AudioManager.Instance != null) {
            AudioManager.Instance.PlayMonsterHitSound();
        }
        if (myHealthBar != null) {
            myHealthBar.UpdateHealth(currentHealth, maxHealth);
            myHealthBar.ShowDamage(damageAmount);
        }
        Debug.Log($"몬스터가 {damageAmount}의 데미지를 입음! 현재 체력: {currentHealth}");
        if (currentHealth <= 0) {
            currentHealth = 0;
            Die();
        } else {
            // 공격 중에 맞았다면, 공격 상태를 강제로 취소시킴
            if (currentState == State.Attacking) {
                CancelInvoke(nameof(RecoverFromAttack));
            }

            // "hurt" 애니메이션을 재생하는 대신, "Hurt" 상태로 전환
            SwitchState(State.Hurt);

            // 피격 애니메이션 시간(hurtAnimationTime)이 지나면 "Idle" 상태로 복귀
            Invoke(nameof(RecoverFromHurt), hurtAnimationTime);
        }
    }
    private void RecoverFromHurt() {
        if (currentState != State.Dead) {
            SwitchState(State.Idle);
        }
    }
    private void Die() {
        currentState = State.Dead;
        Debug.Log("몬스터가 죽었습니다.");
        if (col != null) col.enabled = false;
        if (rb != null) {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        if (animator != null) {
            animator.SetTrigger("death");
        }
        Destroy(gameObject, deathAnimationTime);
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = Color.blue;
        Vector3 monsterPos = transform.position;
        float facingDirection = (visualChild != null) ? (visualChild.localScale.x > 0 ? 1f : -1f) : 1f;
        // (위 DetectAndDamagePlayer의 facingDirection 계산과 동일하게 맞춰야 함)

        Vector3 attackCenter = monsterPos;
        attackCenter.x += (attackOffset.x * facingDirection);
        attackCenter.y += attackOffset.y;

        Gizmos.DrawWireCube(attackCenter, attackBoxSize);
    }
}