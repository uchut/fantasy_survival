using UnityEngine;

public static class PlayerPrefsBool {

    // bool 값을 PlayerPrefs에 저장하는 함수
    public static void SetBool(string key, bool value) {
        // value가 true이면 1을, false이면 0을 저장
        int intValue = value ? 1 : 0;
        PlayerPrefs.SetInt(key, intValue);
    }

    // PlayerPrefs에서 bool 값을 불러오는 함수
    public static bool GetBool(string key) {
        // key로 저장된 int 값을 불러옴 (기본값은 0, 즉 false)
        int intValue = PlayerPrefs.GetInt(key, 0);
        // intValue가 1이면 true를, 0이면 false를 반환
        return intValue == 1;
    }

    // 기본값을 true로 하고 싶을 때
    public static bool GetBool(string key, bool defaultValue) {
        int defaultAsInt = defaultValue ? 1 : 0;
        int intValue = PlayerPrefs.GetInt(key, defaultAsInt);
        return intValue == 1;
    }
}