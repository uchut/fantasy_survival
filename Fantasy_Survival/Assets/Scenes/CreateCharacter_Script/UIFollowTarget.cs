using UnityEngine;
using UnityEngine.UI;

public class UIFollowTarget : MonoBehaviour {
    // 따라갈 대상 Transform (Inspector에서 설정)
    public Transform target;

    // UI 위치를 계산할 메인 카메라 (Inspector에서 설정)
    public Camera mainCamera;

    // UI가 대상을 벗어날 오프셋 (선택 사항)
    public Vector3 offset;

    // UI의 RectTransform 컴포넌트
    private RectTransform rectTransform;

    void Awake() {
        // 자신의 RectTransform 컴포넌트를 가져옴
        rectTransform = GetComponent<RectTransform>();
    }

    // LateUpdate는 모든 Update 로직이 끝난 후 호출되므로,
    // 대상을 따라가는 로직에 더 적합합니다.
    void LateUpdate() {
        if (target == null || mainCamera == null) {
            // 대상이나 카메라가 없으면 아무것도 하지 않음
            return;
        }

        // 1. 대상의 3D 월드 좌표를 2D 스크린 좌표로 변환합니다.
        //    (결과값은 Vector3이며, x, y는 픽셀 좌표, z는 카메라로부터의 깊이 값)
        Vector3 screenPos = mainCamera.WorldToScreenPoint(target.position + offset);

        // 2. 대상이 카메라 뒤에 있는지 확인합니다.
        //    screenPos.z가 0보다 작으면 카메라 뒤에 있다는 의미입니다.
        if (screenPos.z < 0) {
            // 카메라 뒤에 있다면 UI를 비활성화 (화면 밖으로 사라지게 함)
            rectTransform.gameObject.SetActive(false);
        } else {
            // 카메라 앞에 있다면 UI를 활성화하고 위치를 설정합니다.
            rectTransform.gameObject.SetActive(true);
            rectTransform.position = screenPos;
        }
    }
}