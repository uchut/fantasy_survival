using UnityEngine;
using UnityEngine.SceneManagement;

public class SelectCharacter : MonoBehaviour {

    public void ConfirmSelectionAndStart() {
        JobType selectedJob = ButtonControl.CurrentlySelectedJob;
        Status initialStats = StatDataManager.GetBaseStats(selectedJob);

        if (initialStats == null) {
            Debug.LogError($"{selectedJob}에 대한 기본 스탯을 가져올 수 없습니다. 캐릭터 선택을 중단합니다.");
            return;
        }

        // --- 선택된 데이터 PlayerPrefs에 저장 ---
        PlayerPrefs.SetInt(PrefKeys.Job, (int)selectedJob);
        PlayerPrefs.SetFloat(PrefKeys.Health, initialStats.baseHealth);
        PlayerPrefs.SetFloat(PrefKeys.Damage, initialStats.baseDamage);
        PlayerPrefs.SetFloat(PrefKeys.Defense, initialStats.baseDefense);
        PlayerPrefs.SetFloat(PrefKeys.AttackSpeed, initialStats.attackSpeed);
        PlayerPrefs.SetFloat(PrefKeys.Speed, initialStats.speed);
        PlayerPrefs.SetFloat(PrefKeys.Range, initialStats.range);

        int startingWeaponIndex = 81;
        switch (selectedJob) {
            case JobType.Archer: startingWeaponIndex = 1; break;
            case JobType.Rogue: startingWeaponIndex = 21; break;
            case JobType.Knight: startingWeaponIndex = 41; break;
            case JobType.Warrior: startingWeaponIndex = 81; break;
            default: startingWeaponIndex = 1; break;
        }
        PlayerPrefs.SetInt(PrefKeys.RightHand, startingWeaponIndex);
        PlayerPrefs.SetInt(PrefKeys.Hair, 2);
        PlayerPrefs.SetInt(PrefKeys.Head, 2);
        PlayerPrefs.SetInt(PrefKeys.Body, 11);

        PlayerPrefs.Save();
        SceneManager.LoadScene("MainScene");
    }
}