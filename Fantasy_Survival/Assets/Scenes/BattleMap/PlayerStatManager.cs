using UnityEngine;
using Spine.Unity;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerStatManager : MonoBehaviour {
    public static PlayerStatManager Instance { get; private set; }
    [Header("기본 스탯")]
    public float maxHealth;
    public float currentHealth;
    public bool isDead = false;
    public enum PlayerState { Idle, Hurt, Dead }
    public PlayerState CurrentState { get; private set; }
    [SerializeField] private float hurtAnimationTime = 0.3f; // "Damage1" 애니메이션 길이

    [Header("영구 스탯")]
    public int currentLevel;
    public int currentExp;
    public int currentGold;
    public int expToNextLevel;

    [HideInInspector] public int attackDamage;
    [HideInInspector] public int defense;
    [HideInInspector] public float attackSpeed;
    [HideInInspector] public float speed;
    [HideInInspector] public float range;
    [HideInInspector] public JobType playerJob;


    [Header("UI 설정")]
    [SerializeField] private GameObject playerHealthBarPrefab;
    private Vector3 healthBarOffset = new Vector3(0, 1.35f, 0);
    private EnemyHealthBar myHealthBar;

    private SkeletonAnimation spineAnimation;
    private PlayerMovement playerMovement;
    private PlayerAttack playerAttack;

    private bool isTakingLavaDamage = false;


    // 싱글톤 설정
    void Awake() {
        if (Instance == null) {
            Instance = this;
        } else {
            Destroy(gameObject);
        }
    }

    void Start() {
        spineAnimation = GetComponentInChildren<SkeletonAnimation>();
        playerMovement = GetComponent<PlayerMovement>();
        playerAttack = GetComponent<PlayerAttack>();
        playerJob = (JobType)PlayerPrefs.GetInt(PrefKeys.Job, (int)JobType.Warrior);
        UpdateValues();
        CurrentState = PlayerState.Idle;
        InitializeHealthBar();
    }

    private void UpdateValues() {
        // --- (A) 캐릭터의 '기본' 스탯 로드 ---
        float baseHealth = PlayerPrefs.GetFloat(PrefKeys.Health, 100);
        float baseDamage = PlayerPrefs.GetFloat(PrefKeys.Damage, 10);
        float baseDefense = PlayerPrefs.GetFloat(PrefKeys.Defense, 5);
        float baseAttackSpeed = PlayerPrefs.GetFloat(PrefKeys.AttackSpeed, 1f);
        float baseSpeed = PlayerPrefs.GetFloat(PrefKeys.Speed, 3f);
        float baseRange = PlayerPrefs.GetFloat(PrefKeys.Range, 1.5f);
        this.playerJob = (JobType)PlayerPrefs.GetInt(PrefKeys.Job, (int)JobType.Warrior);

        // --- (B) '장비 보너스' 스탯 초기화 ---
        float bonusHealth = 0;
        float bonusDamage = 0;
        // (필요시 bonusDefense 등 다른 보너스 변수도 추가)

        // --- (C) ItemDataManager에서 장비 스탯 불러와 합산 ---
        if (ItemDataManager.Instance != null) {
            // (1) 무기(RightHand) 스탯 합산
            int weaponIndex = PlayerPrefs.GetInt(PrefKeys.RightHand, -1);
            if (weaponIndex > 0) {
                string weaponSkinName = ItemDataManager.Instance.GetSkinNameByIndex("righthand", weaponIndex);
                if (weaponSkinName != null) {
                    var weaponData = ItemDataManager.Instance.GetManualData(weaponSkinName);
                    if (weaponData != null) {
                        bonusDamage += weaponData.StatDamage;
                        bonusHealth += weaponData.StatHealth;
                    }
                }
            }

            // (2) 갑옷(Body) 스탯 합산
            int bodyIndex = PlayerPrefs.GetInt(PrefKeys.Body, -1);
            if (bodyIndex > 0) {
                string bodySkinName = ItemDataManager.Instance.GetSkinNameByIndex("body", bodyIndex);
                if (bodySkinName != null) {
                    var bodyData = ItemDataManager.Instance.GetManualData(bodySkinName);
                    if (bodyData != null) {
                        bonusDamage += bodyData.StatDamage;
                        bonusHealth += bodyData.StatHealth;
                    }
                }
            }

            // (3) ... (Hair, Head 등 다른 부위도 동일하게 추가) ...
        } else {
            Debug.LogError("PlayerStatManager: ItemDataManager.Instance가 null이라 장비스탯을 로드할 수 없습니다.");
        }

        // --- (D) '최종 스탯'을 변수에 적용 ---
        this.maxHealth = baseHealth + bonusHealth;
        this.attackDamage = Mathf.RoundToInt(baseDamage + bonusDamage);
        this.defense = Mathf.RoundToInt(baseDefense); // (+ bonusDefense)
        this.attackSpeed = baseAttackSpeed; // (+ bonusAttackSpeed)
        this.speed = baseSpeed; // (+ bonusSpeed)
        this.range = baseRange; // (+ bonusRange)

        // (영구 스탯 로드)
        this.currentLevel = PlayerPrefs.GetInt(PrefKeys.Level, 1);
        this.currentExp = PlayerPrefs.GetInt(PrefKeys.Exp, 0);
        this.currentGold = PlayerPrefs.GetInt(PrefKeys.Gold, 0);
        this.expToNextLevel = ExpTableGenerator.Instance.GetExpNeededForLevel(currentLevel);

        // (인게임 체력 초기화)
        currentHealth = maxHealth;

        Debug.Log($"스탯 로드 완료: 최종 체력={maxHealth} (기본 {baseHealth} + 장비 {bonusHealth}), 최종 공격력={attackDamage} (기본 {baseDamage} + 장비 {bonusDamage})");
    }

    public bool AddRewards(int goldGained, int expGained) {
        currentGold += goldGained;
        currentExp += expGained;
        bool didLevelUp = false;
        expToNextLevel = ExpTableGenerator.Instance.GetExpNeededForLevel(currentLevel);

        while (currentExp >= expToNextLevel) { // 레벨업
            didLevelUp = true;
            currentLevel++;
            currentExp -= expToNextLevel;
            expToNextLevel = ExpTableGenerator.Instance.GetExpNeededForLevel(currentLevel);
        }

        // (PlayerPrefs에 최종 결과 저장)
        PlayerPrefs.SetInt(PrefKeys.Level, currentLevel);
        PlayerPrefs.SetInt(PrefKeys.Exp, currentExp);
        PlayerPrefs.SetInt(PrefKeys.Gold, currentGold);
        PlayerPrefs.Save();

        return didLevelUp;
    }



    private void InitializeHealthBar() {
        if (playerHealthBarPrefab == null) {
            Debug.LogError("PlayerStatManager에 playerHealthBarPrefab이 연결되지 않았습니다!");
            return;
        }

        Transform containerToUse = null;
        if (GameManager.Instance != null && GameManager.Instance.healthBarContainer != null) { // ⬅️ mainCanvas 대신 healthBarContainer 확인
            containerToUse = GameManager.Instance.healthBarContainer.transform; // ⬅️ 생성 위치 변경
        } else {
            Debug.LogError("GameManager 또는 Health Bar Container를 찾을 수 없습니다!");
            return;
        }
        GameObject hbInstance = Instantiate(playerHealthBarPrefab, containerToUse);
        myHealthBar = hbInstance.GetComponent<EnemyHealthBar>();
        myHealthBar.target = this.transform;
        myHealthBar.worldOffset = this.healthBarOffset;
    }

    public void TakeDamage(float damageAmount) {
        // 피격 중복 방지
        if (isDead || CurrentState == PlayerState.Hurt) return;
        float actualDamage = Mathf.Max(0f, damageAmount - this.defense);
        currentHealth -= actualDamage;
        Debug.Log($"플레이어가 {actualDamage}의 데미지를 입음! 현재 체력: {currentHealth}");

        if (myHealthBar != null) {
            myHealthBar.UpdateHealth(currentHealth, maxHealth);
            myHealthBar.ShowDamage(Mathf.RoundToInt(actualDamage)); // 데미지 팝업
        }

        if (currentHealth <= 0) {
            currentHealth = 0;
            Die();
        }
        else if (actualDamage > 0) { // 데미지 0 이상
            // 공격 중에 피격 (넉백 등 구현 예정), 공격 모션 캔슬 방지
            if (playerAttack != null && playerAttack.IsAttacking) { 
                return;
            }
            CurrentState = PlayerState.Hurt;
            if (spineAnimation != null) {
                spineAnimation.AnimationState.SetAnimation(0, "Damage1", false);
                spineAnimation.AnimationState.AddAnimation(0, "Wait1", true, 0);
            }
            Invoke(nameof(RecoverFromHurt), hurtAnimationTime);
        }

    }

    public void TakeLavaDamage(float damageAmount) {
        // 피격 중복 방지
        if (isDead || CurrentState == PlayerState.Hurt) return;
        float actualDamage = Mathf.Max(0f, damageAmount);
        currentHealth -= actualDamage;
        Debug.Log($"플레이어가 {actualDamage}의 데미지를 입음! 현재 체력: {currentHealth}");

        if (myHealthBar != null) {
            myHealthBar.UpdateHealth(currentHealth, maxHealth);
            myHealthBar.ShowDamage(Mathf.RoundToInt(actualDamage)); // 데미지 팝업
        }

        if (currentHealth <= 0) {
            currentHealth = 0;
            Die();
        } else if (actualDamage > 0) { // 데미지 0 이상
            // 공격 중에 피격 (넉백 등 구현 예정), 공격 모션 캔슬 방지
            if (playerAttack != null && playerAttack.IsAttacking) {
                return;
            }
            CurrentState = PlayerState.Hurt;
            if (spineAnimation != null) {
                spineAnimation.AnimationState.SetAnimation(0, "Damage1", false);
                spineAnimation.AnimationState.AddAnimation(0, "Wait1", true, 0);
            }
            Invoke(nameof(RecoverFromHurt), hurtAnimationTime);
        }

    }

    private void RecoverFromHurt() {
        CurrentState = PlayerState.Idle;
    }


    private void Die() {
        isDead = true;
        CurrentState = PlayerState.Dead;
        Debug.Log("플레이어가 사망했습니다.");

        if (spineAnimation != null) {
            spineAnimation.AnimationState.SetAnimation(0, "Die", false);
        }

        if (playerMovement != null)
            playerMovement.enabled = false;
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null) {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        GetComponent<Collider2D>().enabled = false;
        if (GameManager.Instance != null) {
            GameManager.Instance.EndStage(false); // ⬅️ 스테이지 실패 호출
        }
    }

}