using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using System;
public class ButtonControl : MonoBehaviour {
    private static List<ButtonControl> allControllers = new List<ButtonControl>();
    public static JobType CurrentlySelectedJob { get; private set; } = JobType.Warrior;

    [Header("캐릭터 외형 스크립트 참조")]
    private SpineCombineSkins characterVisuals;

    private Button roleButtonComponent;
    private GameObject roleButtonObject;
    private GameObject roleFocusObject;

    private TMP_Text jobNameText;
    public JobType selectedJob;

    void Awake() {
        Transform buttonTransform = transform.Find("RoleButton");
        Transform focusTransform = transform.Find("RoleButton_Focus");

        // 예외 처리
        if (buttonTransform == null || focusTransform == null) {
            Debug.LogError($"[ButtonControl] '{this.gameObject.name}'에서 'RoleButton' 또는 'RoleButton_Focus' 자식 오브젝트를 찾을 수 없습니다. 이름을 확인해주세요.", this.gameObject);
            return;
        }

        roleButtonObject = buttonTransform.gameObject;
        roleFocusObject = focusTransform.gameObject;
        roleButtonComponent = buttonTransform.GetComponent<Button>();

        if (roleButtonComponent == null) {
            Debug.LogError($"[ButtonControl] '{buttonTransform.name}'에 Button 컴포넌트가 없습니다.", buttonTransform);
            return;
        }

        // 포커스되어있다면 텍스트를 가져옴
        if (roleFocusObject != null) {
            Transform textTransform = roleFocusObject.transform.Find("Text");
            if (textTransform != null) {
                jobNameText = textTransform.GetComponent<TMP_Text>();
                if (jobNameText == null) {
                    Debug.LogError($"[RoleButtonController] '{textTransform.name}'에 TMP_Text (TextMeshPro) 컴포넌트가 없습니다.", textTransform);
                }
            } else {
                Debug.LogError($"[RoleButtonController] '{roleFocusObject.name}'의 자식으로 'Text' 오브젝트를 찾을 수 없습니다.", roleFocusObject);
            }
        }
        // 버튼 클릭 이벤트에 이 스크립트의 HandleClick 함수를 연결
        if (roleButtonComponent != null) {
            roleButtonComponent.onClick.AddListener(HandleClick);
        }

        characterVisuals = FindFirstObjectByType<SpineCombineSkins>();
        if (characterVisuals == null) {
            Debug.LogError("[ButtonControl] 씬에서 SpineCombineSkins 스크립트를 찾을 수 없습니다!", this.gameObject);
        }
    }

    void OnEnable() {
        // 스크립트가 활성화될 때 static 리스트에 자기 자신을 추가
        if (!allControllers.Contains(this)) {
            allControllers.Add(this);
        }
    }

    void OnDisable() {
        // 스크립트가 비활성화될 때 static 리스트에서 자기 자신을 제거 (메모리 누수 방지)
        allControllers.Remove(this);

        if (roleButtonComponent != null) {
            roleButtonComponent.onClick.RemoveListener(HandleClick);
        }
    }

    void Start() {
        // 시작 시, 자신의 형제 인덱스(계층 순서)를 확인
        if (transform.GetSiblingIndex() == 0) {
            // 이 버튼이 첫 번째 버튼(가장 위쪽)이라면 선택 상태로 시작
            SetSelected();
        } else {
            // 나머지 버튼은 "비선택" 상태로 시작
            SetDeselected();
        }
    }

    // 버튼이 클릭되었을 때 호출되는 메인 함수
    private void HandleClick() {
        foreach (ButtonControl controller in allControllers) {
            if (controller != this) {
                controller.SetDeselected();
            }
        }
        SetSelected();
        if (UIManager_CCS.Instance != null) {
            UIManager_CCS.Instance.UpdateStatUI();
        }
    }

    public void SetSelected(bool updateVisuals = true) {
        if (roleButtonObject != null)
            roleButtonObject.SetActive(false);

        if (roleFocusObject != null)
            roleFocusObject.SetActive(true);

        if (jobNameText != null) {
            string jobNameString = jobNameText.text;

            if (jobNameText != null) {
                selectedJob = (JobType)Enum.Parse(typeof(JobType), jobNameString, true);
                CurrentlySelectedJob = selectedJob;
                if (updateVisuals && characterVisuals != null) {
                    UpdateCharacterAppearance();
                }
            }
        } else {
            Debug.LogWarning($"[RoleButtonController] 'jobNameText'가 할당되지 않아 Status.selectedJob을 업데이트할 수 없습니다.", this.gameObject);
        }
    }

    public void SetDeselected() {
        if (roleButtonObject != null)
            roleButtonObject.SetActive(true);

        if (roleFocusObject != null)
            roleFocusObject.SetActive(false);
    }

    private void UpdateCharacterAppearance() {
        if (characterVisuals == null) return;

        int weaponIndex = 1;
        switch (CurrentlySelectedJob) {
            case JobType.Archer: weaponIndex = 1; break;
            case JobType.Rogue: weaponIndex = 21; break;
            case JobType.Knight: weaponIndex = 41; break;
            case JobType.Warrior: weaponIndex = 81; break;
        }

        var rightHandCategory = characterVisuals.GetCategoryData("righthand");
        if (rightHandCategory != null) {
            rightHandCategory.currentIndex = weaponIndex;
        } else {
            Debug.LogError("SpineCombineSkins에서 'righthand' 카테고리를 찾을 수 없습니다.");
        }

        var leftHandCategory = characterVisuals.GetCategoryData("lefthand"); // "lefthand" 카테고리 찾기
        if (leftHandCategory != null) {
            leftHandCategory.currentIndex = 0; // 0 = 없음
        } else {
            // ItemDataManager에 "lefthand" 카테고리가 정의되지 않았을 수 있습니다.
            Debug.LogWarning("SpineCombineSkins에 'lefthand' 카테고리가 정의되지 않았습니다.");
        }

        characterVisuals.CombineSkins();
        PlayerPrefs.SetInt(PrefKeys.RightHand, weaponIndex);
        PlayerPrefs.SetInt(PrefKeys.LeftHand, 0);
        PlayerPrefs.Save();
    }

}