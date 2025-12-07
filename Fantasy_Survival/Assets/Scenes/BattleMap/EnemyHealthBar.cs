using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 몬스터를 따라다니며 체력 슬라이더를 업데이트
/// 'Damage Text Template'을 복제(Instantiate)하여 데미지 팝업을 생성
public class EnemyHealthBar : MonoBehaviour {

    [Header("참조 대상")]
    [HideInInspector] public Transform target; // 몬스터가 런타임에 채워줌

    [Header("UI 설정")]
    [SerializeField] private Slider healthSlider;

    [Header("데미지 팝업 설정")]
    [SerializeField] private GameObject damageTextTemplate; // Text_Damage 프리팹 연결
    [SerializeField] private Vector2 textStartOffset;

    private RectTransform rectTransform;
    private RectTransform parentCanvasRectTransform;
    private Camera mainGameCamera;

    public Vector3 worldOffset = new Vector3(0f, 1.2f, 0f);

    void Start() {
        rectTransform = GetComponent<RectTransform>();
        if (GameManager.Instance != null) {
            mainGameCamera = GameManager.Instance.mainGameCamera;
            if (GameManager.Instance.mainCanvas != null) {
                parentCanvasRectTransform = GameManager.Instance.mainCanvas.GetComponent<RectTransform>();
            }
        } else {
            Debug.LogError("GameManager.Instance가 없습니다!");
        }
        if (mainGameCamera == null) {
            mainGameCamera = Camera.main;
            Debug.LogWarning("GameManager에서 카메라를 못찾아 Camera.main을 사용합니다.");
        }
        if (parentCanvasRectTransform == null) {
            parentCanvasRectTransform = GetComponentInParent<Canvas>().GetComponent<RectTransform>();
            Debug.LogWarning("GameManager에서 캔버스를 못찾아 GetComponentInParent<Canvas>를 사용합니다.");
        }
        if (healthSlider != null) {
            healthSlider.value = 1f;
        }
        if (damageTextTemplate != null && damageTextTemplate.activeSelf) {
            damageTextTemplate.SetActive(false);
        }
    }

    // 몬스터의 최종 위치를 따라갑니다.
    void LateUpdate() {
        // 1. 몬스터가 파괴되면(null) 체력바도 스스로 파괴
        if (target == null) {
            Destroy(gameObject);
            return;
        }

        // 2. 참조가 준비되었는지 확인
        if (mainGameCamera == null || parentCanvasRectTransform == null) {
            return;
        }

        // 3. 몬스터의 월드 위치 계산
        Vector3 targetWorldPosition = target.position + worldOffset;

        // 4. 월드 좌표 -> 스크린 좌표 (픽셀)로 변환
        Vector2 screenPoint = mainGameCamera.WorldToScreenPoint(targetWorldPosition);

        // 5. 스크린 좌표 -> 캔버스 내부의 로컬 좌표(Vector2)로 변환
        // (Screen Space - Camera 모드에서 필수)
        Vector2 localPointInCanvas;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvasRectTransform, // 기준 캔버스
            screenPoint,               // 스크린 픽셀 좌표
            mainGameCamera,            // 캔버스의 Render Camera
            out localPointInCanvas     // 결과
        );

        // 6. 'anchoredPosition'(로컬)에 적용
        rectTransform.anchoredPosition = localPointInCanvas;
    }

    public void UpdateHealth(float current, float max) {
        if (healthSlider != null) {
            healthSlider.value = current / max;
        }
    }

    public void ShowDamage(float damageAmount) {
        if (damageTextTemplate == null) {
            Debug.LogError("Damage Text Template이 연결되지 않았습니다!");
            return;
        }

        // 1. 텍스트 템플릿을 '이 체력바'의 자식으로 복제
        GameObject popupInstance = Instantiate(damageTextTemplate, this.transform);

        // 2. 복제된 오브젝트를 활성화 (템플릿은 비활성화 상태이므로)
        popupInstance.SetActive(true);

        // 3. 복제된 오브젝트의 로컬 위치를 오프셋으로 설정
        popupInstance.GetComponent<RectTransform>().anchoredPosition = textStartOffset;

        // 4. 복제된 텍스트의 DamagePopup 스크립트를 찾아 Setup 실행
        DamagePopup popupScript = popupInstance.GetComponent<DamagePopup>();
        if (popupScript != null) {
            popupScript.Setup(damageAmount);
        } else {
            Debug.LogError("DamagePopup_Prefab에 DamagePopup.cs 스크립트가 없습니다!");
        }
    }
}