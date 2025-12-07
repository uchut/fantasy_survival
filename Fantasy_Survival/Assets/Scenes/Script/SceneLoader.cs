using UnityEngine;
using UnityEngine.SceneManagement; // 씬 관리를 위해 필수!

public class SceneLoader : MonoBehaviour {
    public void LoadMainScene() {
        SceneManager.LoadScene("MainScene");
    }
    public void LoadBattleScene_1() {
        SceneManager.LoadScene("BattleScene1");
    }
    public void LoadCustomizingScene() {
        SceneManager.LoadScene("CharacterCustomization");
    }


    // 씬 이름을 매개변수로 받아 로드하는 범용 메서드
    public void LoadSceneByName(string sceneName) {
        SceneManager.LoadScene(sceneName);
    }
}