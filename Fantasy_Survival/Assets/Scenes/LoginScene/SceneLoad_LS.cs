using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoad_LS : MonoBehaviour
{
    public void LoadScene() {
        if (PlayerPrefs.HasKey(PrefKeys.Job) &&
            PlayerPrefs.HasKey(PrefKeys.Health) &&
            PlayerPrefs.HasKey(PrefKeys.Damage) &&
            PlayerPrefs.HasKey(PrefKeys.Defense) &&
            PlayerPrefs.HasKey(PrefKeys.AttackSpeed) &&
            PlayerPrefs.HasKey(PrefKeys.Speed) &&
            PlayerPrefs.HasKey(PrefKeys.Range) &&
            PlayerPrefs.HasKey(PrefKeys.RightHand) &&
            PlayerPrefs.HasKey(PrefKeys.Head) &&
            PlayerPrefs.HasKey(PrefKeys.Hair) &&
            PlayerPrefs.HasKey(PrefKeys.Body)
            ) {
            SceneManager.LoadScene("MainScene");
        } else {
            SceneManager.LoadScene("CreateCharacter");
        }
        
    }

}
