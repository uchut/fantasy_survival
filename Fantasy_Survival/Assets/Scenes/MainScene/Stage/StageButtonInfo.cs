using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic; // List 사용

public class StageButtonInfo : MonoBehaviour {
    [Header("UI 요소 연결")]
    [Tooltip("스테이지 번호 텍스트")]
    public TextMeshProUGUI stageNumberText;
    [Tooltip("'별 이미지 부모 오브젝트")]
    public GameObject starOnParent;
    private int chapterIndex;
    private int stageIndex;
    private Button button;
    private List<GameObject> starOnChildren = new List<GameObject>();

    

    void Awake() {
        if (starOnParent != null) {
            foreach (Transform star in starOnParent.transform) {
                starOnChildren.Add(star.gameObject);
            }
        }
    }

    // StageSelectManager가 호출하여 버튼 상태를 설정
    public void Setup(int chapter, int stage, int stars) {
        this.chapterIndex = chapter;
        this.stageIndex = stage;

        if (stageNumberText != null)
            stageNumberText.text = stage.ToString();
        if (starOnParent != null) starOnParent.SetActive(true);
        int maxStars = starOnChildren.Count;

        for (int i = 0; i < maxStars; i++) {
            bool isStarOn = (i < stars);
            if (i < starOnChildren.Count) {
                starOnChildren[i].SetActive(isStarOn);
            }
        }
    }

    public void OnStageClicked() {
        PlayerPrefs.SetInt(PrefKeys.CurrentPlayingChapterKey, this.chapterIndex);
        PlayerPrefs.SetInt(PrefKeys.CurrentPlayingStageKey, this.stageIndex);
        PlayerPrefs.Save();
        string battleMapSceneName = "BattleScene1";
        SceneManager.LoadScene(battleMapSceneName);
    }
}