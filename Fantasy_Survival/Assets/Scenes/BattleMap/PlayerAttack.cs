using UnityEngine;
using Spine.Unity;
using System.Collections.Generic;

public class PlayerAttack : MonoBehaviour {
    [Header("공격 상태")]
    public bool IsAttacking { get; private set; } = false;

    [Header("공격 범위 (사각형 기즈모)")]
    [SerializeField] private Vector2 attackOffset = new(-0.7f, 0.4f);
    [SerializeField] private Vector2 attackBoxSize = new(1.2f, 1.0f);
    [SerializeField] private LayerMask enemyLayer;

    [Header("궁수 전용")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private float arrowMoveSpeed = 15f;
    [SerializeField] private float arrowRange = 4f;


    private SkeletonAnimation spineAnimation;
    private PlayerStatManager playerStats;

    void Start() {
        spineAnimation = GetComponentInChildren<SkeletonAnimation>();
        playerStats = GetComponent<PlayerStatManager>();
        arrowRange = PlayerPrefs.GetFloat(PrefKeys.Range, 4f);
    }


    // 캔버스의 공격 버튼이 OnClick() 이벤트로 호출할 함수
    public void PerformAttack() {
        if (IsAttacking || (playerStats != null && playerStats.isDead)) {
            return;
        }
        float attackDuration;
        if (playerStats != null && playerStats.attackSpeed > 0.01f) {
            // attackSpeed = 1.5 (초당 1.5회 공격)
            // attackDuration = 1f / 1.5f = 0.66초 (1회 공격당 0.66초)
            attackDuration = 1f / playerStats.attackSpeed;
        } else {
            attackDuration = 0.5f; // 스탯을 못찾을 경우 기본값 0.5초
        }
        IsAttacking = true;
        if (spineAnimation != null) {
            string animName = GetAttackAnimationName();
            Spine.TrackEntry trackEntry = spineAnimation.AnimationState.SetAnimation(0, animName, false);
            float actualDuration = trackEntry.Animation.Duration;
            if (attackDuration > 0.01f && actualDuration > 0.01f) {
                trackEntry.TimeScale = actualDuration / attackDuration;
            }
            spineAnimation.AnimationState.AddAnimation(0, "Wait1", true, 0);
        }
        if (playerStats != null && playerStats.playerJob == JobType.Archer) {
            // 궁수: 화살 발사
            FireArrow();
        } else {
            // 그 외: 근거리 범위 공격
            DetectAndDamageEnemies();
        }
        Invoke(nameof(ResetAttackState), attackDuration);
    }

    //private void FireArrow() {
    //    if (arrowPrefab == null) {
    //        Debug.LogError("Arrow Prefab이 PlayerAttack에 설정되지 않았습니다!");
    //        return;
    //    }
    //    if (arrowMoveSpeed <= 0.01f) {
    //        Debug.LogError("Arrow Move Speed가 0이라 lifetime을 계산할 수 없습니다.");
    //        return;
    //    }
    //    float facingDirection = transform.localScale.x > 0 ? -1f : 1f;
    //    Vector2 spawnPosition = (Vector2)transform.position;
    //    spawnPosition.x += (attackOffset.x * (-facingDirection))/3f;
    //    spawnPosition.y += attackOffset.y;

    //    float calculatedLifetime = arrowRange / arrowMoveSpeed; // 생존 시간

    //    // (B) 계산된 spawnPosition 및 기본 회전값(Quaternion.identity)으로 생성
    //    GameObject arrowGO = Instantiate(arrowPrefab,
    //  spawnPosition, Quaternion.identity);

    //    // (C) 화살에 방향(facingDirection) 전달
    //    if (arrowGO.TryGetComponent<ArrowProjectile>(out var arrow)) {
    //        arrow.Initialize(playerStats.attackDamage, facingDirection, enemyLayer, calculatedLifetime);
    //    }
    //}

    private void FireArrow()
    {
        if (arrowPrefab == null)
        {
            Debug.LogError("Arrow Prefab이 PlayerAttack에 설정되지 않았습니다!");
            return;
        }

        // 1. 발사 위치 계산 (기존 로직 유지)
        float facingDirectionX = transform.localScale.x > 0 ? -1f : 1f; // 캐릭터가 보는 방향 (X축)
        Vector2 spawnPosition = (Vector2)transform.position;
        spawnPosition.x += (attackOffset.x * (-facingDirectionX)) / 3f;
        spawnPosition.y += attackOffset.y;

        float calculatedLifetime = arrowRange / arrowMoveSpeed;

        // 2. 현재 무기가 '전설(Legendary)'인지 확인
        bool isLegendary = CheckIfWeaponIsLegendary();

        if (isLegendary)
        {
            // --- [전설] 8방향 발사 ---
            Vector2[] directions = new Vector2[] {
                Vector2.right, Vector2.left, Vector2.up, Vector2.down, // 동서남북
                new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(-1, -1) // 대각선
            };

            arrowRange = 6f;

            foreach (var dir in directions)
            {
                CreateArrow(spawnPosition, dir, calculatedLifetime);
            }
            Debug.Log("전설 무기 효과: 8방향 화살 발사!");
        }
        else
        {
            // --- [일반] 1방향 발사 (캐릭터가 보는 방향) ---
            Vector2 dir = new Vector2(facingDirectionX, 0);
            CreateArrow(spawnPosition, dir, calculatedLifetime);
        }
    }

    // 화살 하나를 생성하고 초기화하는 헬퍼 함수
    private void CreateArrow(Vector2 position, Vector2 direction, float lifetime)
    {
        GameObject arrowGO = Instantiate(arrowPrefab, position, Quaternion.identity);
        if (arrowGO.TryGetComponent<ArrowProjectile>(out var arrow))
        {
            // ArrowProjectile의 수정된 Initialize (Vector2 버전) 호출
            arrow.Initialize(playerStats.attackDamage, direction, enemyLayer, lifetime);
        }
    }

    // 현재 장착된 무기가 전설 등급인지 확인하는 함수
    private bool CheckIfWeaponIsLegendary()
    {
        // 1. PlayerPrefs에서 현재 장착된 무기 인덱스 가져오기
        int weaponIndex = PlayerPrefs.GetInt(PrefKeys.RightHand, -1);
        if (weaponIndex <= 0) return false; // 무기 없음

        // 2. ItemDataManager를 통해 스킨 이름 가져오기
        if (ItemDataManager.Instance != null)
        {
            string skinName = ItemDataManager.Instance.GetSkinNameByIndex("righthand", weaponIndex);

            // 3. 스킨 이름에 "Legendary"가 포함되어 있는지 확인 (가장 확실한 방법)
            if (!string.IsNullOrEmpty(skinName) && skinName.ToLower().Contains("legendary"))
            {
                return true;
            }

            // (또는 ItemDataManager를 통해 정확한 등급을 조회할 수도 있음)
            // ItemGrade grade = ItemDataManager.Instance.GetGradeForSkin(skinName);
            // return grade == ItemGrade.Legendary;
        }

        return false;
    }

    private string GetAttackAnimationName() {
        if (playerStats == null) {
            return "Attack_OneHand1"; // ⬅️ 기본값 (PlayerStats를 못 찾을 경우)
        }
        JobType currentJob = playerStats.playerJob;
        switch (currentJob) {
            case JobType.Archer:
                return "Shoot1";
            case JobType.Warrior:
                return "Attack_TwoHand1";
            case JobType.Knight:
                return "Attack_OneHand2"; // ⬅️ 워리어, 나이트는 "Attack_One1"
            case JobType.Rogue:
                return "Attack_OneHand1"; // ⬅️ 로그는 "Attack_One2"
            case JobType.All:
            default:
                return "Attack_OneHand1"; // ⬅️ 기타 직업
        }
    }

    private void ResetAttackState() {
        IsAttacking = false;
    }

    // 당장은 필요없는 메서드임
    // 직업에 따른 공격 범위 설정으로 사용 가능할 듯
    private (Vector2 offset, Vector2 size) GetCurrentAttackRange() { 
        return (attackOffset, attackBoxSize);
    }

    private void DetectAndDamageEnemies() {
        List<Monster> alreadyHitMonsters = new();
        (Vector2 currentOffset, Vector2 currentBoxSize) = GetCurrentAttackRange();
        Vector2 playerPos = transform.position;
        float facingDirection = transform.localScale.x > 0 ? 1f : -1f;
        Vector2 attackCenter = playerPos;
        attackCenter.x += (currentOffset.x * facingDirection);
        attackCenter.y += currentOffset.y;
        Collider2D[] hitColliders = Physics2D.OverlapBoxAll(
            attackCenter,
            currentBoxSize,
            0f,
            enemyLayer
        );

        foreach (Collider2D enemyCollider in hitColliders) {
            Monster monster = enemyCollider.GetComponentInParent<Monster>();
            if (monster != null && !alreadyHitMonsters.Contains(monster)) {
                monster.TakeDamage(playerStats.attackDamage);
                alreadyHitMonsters.Add(monster);
                Debug.Log($"{monster.name}에게 {playerStats.attackDamage}의 데미지를 주었습니다.");
            }
        }
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = Color.red;
        if (playerStats == null) {
            playerStats = GetComponent<PlayerStatManager>();
        }

        (Vector2 currentOffset, Vector2 currentBoxSize) = GetCurrentAttackRange();
        Vector3 playerPos = transform.position;
        float facingDirection = transform.localScale.x > 0 ? 1f : -1f;
        Vector3 attackCenter = playerPos;
        attackCenter.x += (currentOffset.x * facingDirection);
        attackCenter.y += currentOffset.y;
        Gizmos.DrawWireCube(attackCenter, currentBoxSize);
    }
}