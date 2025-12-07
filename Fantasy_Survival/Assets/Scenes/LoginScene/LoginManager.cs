using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LoginManager : MonoBehaviour {
    // [Inspector에서 연결할 UI 패널들]
    public GameObject loginPanel;
    public GameObject popupLoginPanel;
    public GameObject popupNamePanel;
    public GameObject titleStartPanel;
    // [이름 입력 팝업 관련 UI]
    public TMP_InputField nameInputField;


    public void PopupLogin() {
        if (popupLoginPanel != null) {
            popupLoginPanel.SetActive(true);
        }
    }
    public void PopupLogin_Exit() {
        if (popupLoginPanel != null) {
            popupLoginPanel.SetActive(false);
        }
    }
    public void PopupName() {
        if (popupNamePanel != null) {
            popupNamePanel.SetActive(true);
        }
    }


    public void OnClickGuestLogin() {
        // "PlayerName"이라는 키(Key)로 저장된 데이터가 있는지 확인
        if (PlayerPrefs.HasKey(PrefKeys.PlayerName)) {
            // 데이터가 있는 경우
            // 현재 로그인 패널을 비활성화
            if (loginPanel != null) {
                loginPanel.SetActive(false);
            }
            // 타이틀 시작 패널을 활성화
            if (titleStartPanel != null) {
                titleStartPanel.SetActive(true);
            }
        }
        
        else {
            // 데이터가 없는 경우
            // 이름 입력 팝업 패널을 활성화
            if (popupNamePanel != null) {
                popupNamePanel.SetActive(true);
            }
        }
    }

    public void OnClickConfirmName() {
        

        string playerName = nameInputField.text;

        // 이름이 비어있거나 공백만 있는지 확인
        if (string.IsNullOrWhiteSpace(playerName)) { // 공백이면
            Debug.LogWarning("이름이 입력되지 않았습니다. 다시 입력해주세요.");
            
            return;
        }

        // PlayerPrefs에 "PlayerName"이라는 키로 이름을 저장
        PlayerPrefs.SetString(PrefKeys.PlayerName, playerName);
        PlayerPrefs.Save(); // 변경사항을 즉시 디스크에 저장

        Debug.Log($"이름 '{playerName}'이(가) 저장되었습니다.");

        if (popupNamePanel != null) {
            popupNamePanel.SetActive(false);
        }
        if (loginPanel != null) {
            loginPanel.SetActive(false);
        }
        if (loginPanel != null) {
            loginPanel.SetActive(false);
        }
        if (titleStartPanel != null) {
            titleStartPanel.SetActive(true);
        }
    }

}