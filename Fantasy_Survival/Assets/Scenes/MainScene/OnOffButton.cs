using UnityEngine;
using UnityEngine.UI;

public class OnOffButton : MonoBehaviour {
    [Header("상태별 오브젝트")]
    public GameObject onStateObject;
    public GameObject offStateObject;

    [Header("설정")]
    public string playerPrefsKey;
    public bool defaultState = true;
    private bool isCurrentlyOn;
    

    void Start() {
        if (!string.IsNullOrEmpty(playerPrefsKey)) {
            isCurrentlyOn = PlayerPrefsBool.GetBool(playerPrefsKey, defaultState);
        } else {
            isCurrentlyOn = defaultState;
        }
        UpdateVisuals();
    }

    public void OnToggleClicked() {
        isCurrentlyOn = !(PlayerPrefsBool.GetBool(playerPrefsKey, defaultState));

        UpdateVisuals();
        if (!string.IsNullOrEmpty(playerPrefsKey)) {
            PlayerPrefsBool.SetBool(playerPrefsKey, isCurrentlyOn);
            PlayerPrefs.Save();
        }
    }

    private void UpdateVisuals() {
        if (onStateObject != null) {
            onStateObject.SetActive(isCurrentlyOn);
        }

        if (offStateObject != null) {
            offStateObject.SetActive(!isCurrentlyOn);
        }
    }
}