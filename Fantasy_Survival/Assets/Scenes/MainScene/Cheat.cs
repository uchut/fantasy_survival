using UnityEngine;
using UnityEngine.SceneManagement; // 씬 다시 로드에 필요

public class Cheat : MonoBehaviour
{
    // 버튼의 OnClick()에 연결할 함수
    public void OnClick_DevCheat()
    {
        Debug.Log("--- [개발자 치트] 실행 ---");

        const int TOTAL_CHAPTERS = 4;
        const int STAGES_PER_CHAPTER = 18;
        const int MAX_STARS = 3;

        for (int c = 1; c <= TOTAL_CHAPTERS; c++)
        {
            for (int s = 1; s <= STAGES_PER_CHAPTER; s++)
            {
                // StageDataManager의 GetStarKey()가 만드는 키 형식과 동일하게 생성
                string key = $"C{c}_S{s}_Stars";
                PlayerPrefs.SetInt(key, MAX_STARS); // 모든 스테이지에 3별 기록
            }
        }
        Debug.Log($"[치트] 모든 챕터/스테이지 3별 클리어 기록 완료. (전부 해금됨)");


        // 3. 전설 장비 지급 (InventoryManager 이용)
        if (InventoryManager.Instance != null)
        {
            // ★★★ [중요] ItemDatabase에서 복사한 정확한 이름을 아래에 넣으세요 ★★★
            // 예시: "RIGHTHAND/Sword_Legendary_Dragon"
            string weaponName = "RIGHTHAND/Bow_Legendary3";
            string armorName = "BODY/archer_legendary2";

            // 아이템이 존재하는지 확인 후 지급 (오타 방지용)
            // (혹시 이름을 아직 안 찾으셨으면 이 if문 안쪽은 주석 처리하고 돈만 받으세요)

            InventoryManager.Instance.AddItem(weaponName, 1);
            InventoryManager.Instance.AddItem(armorName, 1);

            Debug.Log($"치트 장비 지급 완료: {weaponName}, {armorName}");
        }
        else
        {
            Debug.LogError("InventoryManager가 씬에 없습니다! 장비 지급 실패.");
        }

        // 4. 저장 및 화면 새로고침 (즉시 반영)
        PlayerPrefs.Save();

        // 현재 씬을 다시 로드해서 잠금 해제된 자물쇠들을 보여줌
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // (선택 사항) 데이터를 싹 다 지우고 1레벨로 돌아가는 초기화 버튼도 만들고 싶다면?
    public void OnClick_ResetAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        Debug.Log("--- [초기화] 모든 데이터 삭제 완료 ---");
    }
}