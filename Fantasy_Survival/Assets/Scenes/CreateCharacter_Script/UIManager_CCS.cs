using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager_CCS : MonoBehaviour {

    public static UIManager_CCS Instance { get; private set; }

    [Header("UI 요소 연결")]
    public Slider healthSlider;
    public Slider damageSlider;
    public Slider defenseSlider;
    public Slider attackSpeedSlider;
    public Slider speedSlider;
    public TMP_Text textRole; // Optional
    public TMP_Text nicknameText;
    public Slider levelSlider; // Optional
    public TMP_Text levelText; // Optional

    private int minValue = 1;
    private int maxValue = 30;
    private int currentValue;

    private float maxHealth_30 = 1000f;
    private float maxDamage_30 = 200f;
    private float maxDefense_30 = 100f;
    private float maxAttackSpeed = 2.0f;
    private float maxSpeed = 5.0f;

    void Awake() {
        if (Instance == null) {
            Instance = this;
        } else {
            Destroy(gameObject);
        }
    }
    void Start() {
        // --- ▼▼▼ 레벨 결정 로직 수정 ▼▼▼ ---

        // 1. PlayerPrefs에서 저장된 레벨 불러오기 시도
        if (PlayerPrefs.HasKey(PrefKeys.Level)) {
            currentValue = PlayerPrefs.GetInt(PrefKeys.Level);
            // 불러온 레벨이 유효 범위 밖이면 기본값(1)으로 조정
            if (currentValue < minValue || currentValue > maxValue) {
                Debug.LogWarning($"저장된 레벨({currentValue})이 유효 범위({minValue}~{maxValue})를 벗어나 레벨 1로 조정합니다.");
                currentValue = minValue;
            }
        } else {
            // 저장된 레벨이 없으면 1레벨로 가정
            currentValue = minValue;
        }

        if (levelSlider != null) {
            levelSlider.minValue = minValue;
            levelSlider.maxValue = maxValue;
            levelSlider.wholeNumbers = true;
            levelSlider.interactable = true;
            levelSlider.value = currentValue;

            UpdateLevelText();
            levelSlider.onValueChanged.AddListener(OnLevelSliderChanged);
        } else {
            UpdateLevelText();
        }
        UpdateStatUI();
        UpdatePlayerName();
    }

    private void OnLevelSliderChanged(float sliderValue) {
        currentValue = (int)sliderValue;
        UpdateLevelText();
        UpdateStatUI();
    }

    private void UpdatePlayerName() {
        string savedNickname = PlayerPrefs.GetString(PrefKeys.PlayerName, "");
        if (nicknameText != null) {
            nicknameText.text = savedNickname;
        } else {
            Debug.LogError("NicknameText가 인스펙터에 연결되지 않았습니다!");
        }
    }

    public void UpdateStatUI() {
        JobType currentJob = ButtonControl.CurrentlySelectedJob;

        if (textRole != null) {
            textRole.text = currentJob.ToString();
        }

        Status stats = StatDataManager.GetStatsForLevel(currentJob, currentValue);

        if (stats == null) {
            Debug.LogError($"UIManager_CCS: {currentJob} (Lv.{currentValue}) 스탯 정보를 가져올 수 없습니다.");
            return;
        }

        if (healthSlider != null)
            healthSlider.value = (maxHealth_30 > 0) ? (stats.baseHealth / maxHealth_30) : 0f;
        // 데미지를 DPS로 계산 중 -> 어떻게 할지 생각중
        if (damageSlider != null)
            damageSlider.value = (maxDamage_30 > 0) ? (stats.baseDamage * stats.attackSpeed / maxDamage_30) : 0f; 
        if (defenseSlider != null)
            defenseSlider.value = (maxDefense_30 > 0) ? (stats.baseDefense / maxDefense_30) : 0f;
        if (attackSpeedSlider != null)
            attackSpeedSlider.value = (maxAttackSpeed > 0) ? (stats.attackSpeed / maxAttackSpeed) : 0f;
        if (speedSlider != null)
            speedSlider.value = (maxSpeed > 0) ? (stats.speed / maxSpeed) : 0f;
    }

    private void UpdateLevelText() {
        if (levelText != null) {
            levelText.text = currentValue.ToString();
        }
    }
}