using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Slider))]
public class SettingsSlider : MonoBehaviour {

    public TMP_Text numberText;
    public string playerPrefsKey;
    private float defaultValue = 2f;
    private Slider slider;
    
    [Header("토글 버튼 연동")]
    public Button toggleButton;
    public GameObject onStateObject;
    public GameObject offStateObject;
    private float valueBeforeMute;

    void Awake() {
        slider = GetComponent<Slider>();
        if (toggleButton == null || onStateObject == null || offStateObject == null) {
            Debug.LogError($"'{gameObject.name}': 토글 버튼 또는 On/Off 상태 오브젝트가 연결되지 않았습니다.", this);
            this.enabled = false;
        }
    }

    void Start() {
        // 저장된 값 로드 및 UI 적용
        ApplySettings();
        // UI 이벤트(리스너) 연결
        SubscribeToEvents();
    }



    // PlayerPrefs에서 값을 로드하고 UI(슬라이더, 텍스트, 토글)에 적용
    // AudioManager에 현재 볼륨을 전달
    private void ApplySettings() {
        float savedValue = PlayerPrefs.GetFloat(playerPrefsKey, defaultValue);
        slider.value = savedValue;
        valueBeforeMute = (savedValue > 0) ? savedValue : defaultValue;
        UpdateUI(savedValue);

        // AudioManager에 현재 볼륨 적용
        if (playerPrefsKey == PrefKeys.MusicVolume) {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SetMusicVolume(slider.value);
        } else if (playerPrefsKey == PrefKeys.SoundFxVolume) {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SetSfxVolume(slider.value);
        }
    }



    // 슬라이더와 토글 버튼에 이벤트 리스너를 연결
    private void SubscribeToEvents() {
        slider.onValueChanged.AddListener(OnSliderValueChanged);
        toggleButton.onClick.AddListener(HandleToggleButtonClick);
    }

    private void UpdateUI(float value) {
        UpdateText(value);
        UpdateToggleVisuals(value);
    }

    private void OnSliderValueChanged(float value) {
        UpdateText(value);
        UpdateToggleVisuals(value);
        PlayerPrefs.SetFloat(playerPrefsKey, value);

        if (value > 0) {
            valueBeforeMute = value;
        }
        if (playerPrefsKey == PrefKeys.MusicVolume) {
            if (AudioManager.Instance != null) {
                AudioManager.Instance.SetMusicVolume(value);
            }
        } else if (playerPrefsKey == PrefKeys.SoundFxVolume) {
            if (AudioManager.Instance != null) {
                AudioManager.Instance.SetSfxVolume(value);
            }
        }
    }

    private void HandleToggleButtonClick() {
        if (slider.value > 0) {
            valueBeforeMute = slider.value;
            slider.value = 0;
        }
        else {
            slider.value = valueBeforeMute;
            if (slider.value == 0) {
                slider.value = defaultValue;
            }
        }
    }
    private void UpdateText(float value) {
        if (numberText != null) {
            if (slider.wholeNumbers) {
                numberText.text = value.ToString("F0");
            } else {
                numberText.text = value.ToString("F1");
            }
        }
    }
    private void UpdateToggleVisuals(float sliderValue) {
        if (onStateObject == null || offStateObject == null) return;

        bool isOn = sliderValue > 0;

        onStateObject.SetActive(isOn);
        offStateObject.SetActive(!isOn);
    }

    void OnDestroy() {
        PlayerPrefs.Save();
    }
}