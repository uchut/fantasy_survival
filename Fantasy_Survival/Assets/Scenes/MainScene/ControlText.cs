using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class ControlText : MonoBehaviour {

    // 싱글톤 인스턴스
    public static ControlText Instance { get; private set; }

    [Header("모든 UI 텍스트 목록")]
    public List<TMP_Text> allPlayerNameTexts;
    public List<TMP_Text> allGoldTexts;
    public List<TMP_Text> allGemTexts;
    public List<TMP_Text> allEnergyTexts;
    public List<TMP_Text> allLevelTexts;
    public List<TMP_Text> allExpTexts;
    public List<TMP_Text> allExpRateTexts;


    [Tooltip("경험치 바 (EXP Bar)")]
    public List<Slider> allExpSliders;

    // 싱글톤 초기화
    void Awake() {
        if (Instance == null) {
            Instance = this;
        } else {
            Destroy(gameObject); // 중복 생성 방지
        }
    }

    void Start() {
        // 게임이 시작될 때 UI 텍스트 1회 초기화
        UpdateAllText();
    }

    // 언제든 UI를 새로고침할 수 있는 공용 함수
    public void UpdateAllText() {
        // --- PlayerPrefs에서 모든 값 불러오기 ---
        string savedName = PlayerPrefs.GetString(PrefKeys.PlayerName, "Guest");
        int savedGold = PlayerPrefs.GetInt(PrefKeys.Gold, 0);
        int savedGem = PlayerPrefs.GetInt(PrefKeys.Gem, 0);
        int savedEnergy = PlayerPrefs.GetInt(PrefKeys.Energy, 0);
        int savedLevel = PlayerPrefs.GetInt(PrefKeys.Level, 1);
        int savedExp = PlayerPrefs.GetInt(PrefKeys.Exp, 0);

        // --- 경험치 텍스트 포맷팅 ---

        // 레벨업에 필요한 경험치를 ExpTableGenerator 싱글톤에서 가져옴
        int requiredExp = ExpTableGenerator.Instance.GetExpNeededForLevel(savedLevel);

        // 경험치
        string expString = $"{savedExp} / {requiredExp}";
        float expNormalizedRate = 0.0f;
        if (requiredExp > 0) {
            expNormalizedRate = (float)savedExp / requiredExp;

        } else if (savedExp > 0) //requiredExp가 0일 경우
          {
            expNormalizedRate = 1.0f;
        }
        float expPercent = expNormalizedRate * 100.0f;
        float scaledPercent = expPercent * 10.0f;
        float truncatedPercent = Mathf.Floor(scaledPercent);
        float finalPercent = truncatedPercent / 10.0f;
        string expRateString = finalPercent.ToString("F1") + "%";

        // --- 나머지 문자열 ---
        string goldString = savedGold.ToString();
        string gemString = savedGem.ToString();
        string energyString = savedEnergy.ToString();
        string levelString = savedLevel.ToString();

        // --- 모든 리스트를 순회하며 텍스트 일괄 업데이트 ---

        foreach (TMP_Text text in allPlayerNameTexts) {
            if (text != null) text.text = savedName;
        }
        foreach (TMP_Text text in allGoldTexts) {
            if (text != null) text.text = goldString;
        }
        foreach (TMP_Text text in allGemTexts) {
            if (text != null) text.text = gemString;
        }
        foreach (TMP_Text text in allEnergyTexts) {
            if (text != null) text.text = energyString;
        }
        foreach (TMP_Text text in allLevelTexts) {
            if (text != null) text.text = levelString;
        }
        foreach (TMP_Text text in allExpTexts) {
            if (text != null) text.text = expString;
        }
        foreach (TMP_Text text in allExpRateTexts) {
            if (text != null) text.text = expRateString;
        }
        foreach (Slider slider in allExpSliders) {
            if (slider != null) {
                slider.value = expNormalizedRate;
            }
        }
    }
}