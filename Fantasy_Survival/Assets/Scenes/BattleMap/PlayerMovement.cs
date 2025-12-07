using UnityEngine;
using System.Collections;
using Spine.Unity;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour {
    [Header("이동 설정")]
    [SerializeField] private Joystick joystick;

    [Header("발소리 설정 (타이머)")]
    [SerializeField] private float footstepInterval = 0.35f; // ⬅️ 발소리 간격 (초)
    private float footstepTimer = 0f;

    [Header("대시 설정")]
    [SerializeField] private float dashSpeedMultiplier = 3.0f; // 대시 속도 배율 (기본 속도의 3배)
    [SerializeField] private float dashDuration = 0.2f;        // 대시 지속 시간
    [SerializeField] private float dashCooldown = 1.0f;        // 대시 쿨타임
    [SerializeField] private GameObject dustEffectPrefab;      // (선택) 먼지 이펙트 프리팹

    private float moveSpeed = 5f;
    private float originalMoveSpeed;
    private Rigidbody2D rb;
    private Vector2 moveInput;
    private SkeletonAnimation spineAnimation;
    private bool isFacingRight = false;
    private string currentMoveState = "";
    private string currentMoveAnim = "Walk1";
    private string currentIdleAnim = "Wait1";
    private Vector2 dashDirection;

    // 대시 상태 변수
    private bool isDashing = false;
    private bool canDash = true;

    private PlayerAttack playerAttack;
    private PlayerStatManager playerStats;

    void Start() {
        rb = GetComponent<Rigidbody2D>();
        spineAnimation = GetComponentInChildren<SkeletonAnimation>();
        playerAttack = GetComponent<PlayerAttack>();
        playerStats = GetComponent<PlayerStatManager>();

        if (joystick == null) Debug.LogWarning("조이스틱이 할당되지 않았습니다.");
        moveSpeed = PlayerPrefs.GetFloat(PrefKeys.Speed, 5f);

        if (moveSpeed > 3.0f) {
            currentMoveAnim = "Run1";
        } else {
            currentMoveAnim = "Walk1";
        }
        SetAnimation(currentIdleAnim, true);
    }

    void Update() {
        if (isDashing) return;

        PlayerMove();
    }

    private void PlayerMove() {
        bool canMove = (playerAttack == null || !playerAttack.IsAttacking) &&
                       (playerStats == null || !playerStats.isDead);
        if (canMove) {
            if (joystick != null && (Mathf.Abs(joystick.Horizontal) > 0.1f || Mathf.Abs(joystick.Vertical) > 0.1f)) {
                moveInput.x = joystick.Horizontal; moveInput.y = joystick.Vertical;
            } else {
                moveInput = Vector2.zero;
            }
        } else {
            moveInput = Vector2.zero;
        }

        moveInput.Normalize();


        if (spineAnimation != null) {
            if (playerStats != null && playerStats.CurrentState != PlayerStatManager.PlayerState.Idle) {
                return;
            }
            bool isMovingInput = moveInput.sqrMagnitude > 0.1f;
            var track = spineAnimation.AnimationState.GetCurrent(0);
            string currentAnimName = (track == null) ? "" : track.Animation.Name;

            bool isPlayingDefaultAnim = (currentAnimName == currentIdleAnim ||
                currentAnimName == currentMoveAnim || string.IsNullOrEmpty(currentAnimName));

            if (isPlayingDefaultAnim) {
                if (isMovingInput && currentAnimName != currentMoveAnim) {
                    SetAnimation(currentMoveAnim, true);
                }
                else if (!isMovingInput && currentAnimName != currentIdleAnim) {
                    SetAnimation(currentIdleAnim, true);
                }
            }
            if (isMovingInput) // 이동 중일 때
            {
                footstepTimer -= Time.deltaTime; // 타이머 감소
                if (footstepTimer <= 0f) {
                    if (AudioManager.Instance != null)
                        AudioManager.Instance.PlayFootstepSound();

                    footstepTimer = footstepInterval; // 타이머 리셋
                }
            }
        }
        if (moveInput.x > 0.01f && !isFacingRight) FlipSprite();
        else if (moveInput.x < -0.01f && isFacingRight) FlipSprite();
    }


    void FixedUpdate() {
        // rb.linearVelocity = moveInput * moveSpeed;
        if (isDashing)
        {
            // (★수정) 대시 중일 때는 '조이스틱 입력(moveInput)'이 아니라 '결정된 대시 방향(dashDirection)'으로 이동
            rb.linearVelocity = dashDirection * moveSpeed;
        }
        else
        {
            // 평소에는 조이스틱 입력대로 이동
            rb.linearVelocity = moveInput * moveSpeed;
        }
    }

    public void OnDashButtonDown()
    {
        // 쿨타임이 아니고, 이미 대시중이 아닐때
        if (canDash && !isDashing)
        {
            StartCoroutine(DashCoroutine());
        }
    }

    IEnumerator DashCoroutine()
    {
        isDashing = true;
        canDash = false;

        if (moveInput.sqrMagnitude > 0.01f)
        {
            // 이동 중이면 그 방향으로 대시
            dashDirection = moveInput.normalized;
        }
        else
        {
            // 멈춰있으면 '바라보는 방향'으로 대시
            // (isFacingRight 변수나 transform.localScale.x를 보고 결정)
            if (isFacingRight) dashDirection = Vector2.right;
            else dashDirection = Vector2.left;
        }

        SetAnimation("Run1", true);

        // 1. 속도 증가
        float originalSpeed = moveSpeed; // 현재 속도 백업
        moveSpeed = originalSpeed * dashSpeedMultiplier;

        // 2. 애니메이션 배속 (달리기 모션을 3배 빠르게)
        if (spineAnimation != null)
        {
            spineAnimation.timeScale = 2.0f; // 2배속 재생
            // (선택) 반투명 효과로 잔상 느낌 주기
            spineAnimation.skeleton.SetColor(new Color(1, 1, 1, 0.5f));
        }

        // 3. (선택) 먼지 이펙트 생성
        if (dustEffectPrefab != null)
        {
            Instantiate(dustEffectPrefab, transform.position, Quaternion.identity);
        }

        // --- 대시 지속 시간 동안 대기 ---
        yield return new WaitForSeconds(dashDuration);

        // 4. 대시 종료: 원래 상태로 복구
        isDashing = false;
        moveSpeed = originalSpeed; // 속도 원상복구

        if (spineAnimation != null)
        {
            spineAnimation.timeScale = 1.0f; // 속도 원상복구
            spineAnimation.skeleton.SetColor(Color.white); // 색상 원상복구
        }

        // 5. 쿨타임 대기
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    private void SetAnimation(string animationName, bool loop) {
        spineAnimation.AnimationState.SetAnimation(0, animationName, loop);
        currentMoveState = animationName;
    }

    private void FlipSprite() {
        isFacingRight = !isFacingRight;
        transform.localScale = new Vector3(transform.localScale.x * -1, transform.localScale.y, transform.localScale.z);
    }

    public void ApplySpeedModifier(float speedModifier) {
        if (speedModifier > 0)
        {
            moveSpeed *= speedModifier;
        }
    }

    public void RemoveSpeedModifier() {
        moveSpeed = PlayerPrefs.GetFloat(PrefKeys.Speed, 5f);
    }
}