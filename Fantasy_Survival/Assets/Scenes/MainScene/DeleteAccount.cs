using UnityEngine;

public class DeleteAccount : MonoBehaviour
{
    public void DeleteAllData() {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Debug.Log("모든 PlayerPrefs 데이터가 삭제되었습니다!");
    }
}
