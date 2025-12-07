using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsControl : MonoBehaviour {
    public TMP_Text numberText;
    public void UpdateTextValue(float value) {
        if (numberText != null) {
            numberText.text = value.ToString("F0");
        }
    }
}