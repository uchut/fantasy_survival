using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
    [Header("UI 연결 (필수)")]
    public Image joystickBackground;
    public Image joystickHandle;

    [Header("4사분면 포커스 오브젝트 (선택 사항)")]
    [SerializeField] private GameObject focusTopRight;
    [SerializeField] private GameObject focusTopLeft;
    [SerializeField] private GameObject focusBottomLeft;
    [SerializeField] private GameObject focusBottomRight;

    public float Horizontal { get; private set; }
    public float Vertical { get; private set; }

    private Vector2 inputVector;
    private Canvas parentCanvas;
    private float maxRadius;

    void Start() {
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null)
            Debug.LogError("조이스틱이 캔버스 내부에 없습니다!");
        maxRadius = joystickBackground.rectTransform.sizeDelta.x / 2;
        UpdateFocusVisuals(0, 0);
    }

    public void OnPointerDown(PointerEventData eventData) {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData) {
        Vector2 localPoint;
        bool isPressed = RectTransformUtility.ScreenPointToLocalPointInRectangle(
          joystickBackground.rectTransform,
          eventData.position,
          parentCanvas.worldCamera,
          out localPoint
        );
        if (!isPressed) return;

        if (localPoint.magnitude > maxRadius) {
            localPoint = localPoint.normalized * maxRadius;
        }

        joystickHandle.rectTransform.anchoredPosition = localPoint;
        inputVector = localPoint / maxRadius;

        Horizontal = inputVector.x;
        Vertical = inputVector.y;

        // 드래그 중 포커스 업데이트
        UpdateFocusVisuals(Horizontal, Vertical);
    }

    public void OnPointerUp(PointerEventData eventData) {
        inputVector = Vector2.zero;
        Horizontal = 0;
        Vertical = 0;
        joystickHandle.rectTransform.anchoredPosition = Vector2.zero;

        // 손을 뗐을 때 포커스 끄기
        UpdateFocusVisuals(0, 0);
    }

    // 포커스 활성화 로직
    private void UpdateFocusVisuals(float x, float y) {
        // 데드존(중앙) 확인: 0.1f보다 작으면 중앙으로 간주
        if (Mathf.Abs(x) < 0.1f && Mathf.Abs(y) < 0.1f) {
            if (focusTopRight != null) focusTopRight.SetActive(false);
            if (focusTopLeft != null) focusTopLeft.SetActive(false);
            if (focusBottomLeft != null) focusBottomLeft.SetActive(false);
            if (focusBottomRight != null) focusBottomRight.SetActive(false);
            return;
        }
        bool tr = x > 0 && y > 0;
        bool tl = x < 0 && y > 0;
        bool bl = x < 0 && y < 0;
        bool br = x > 0 && y < 0;
        if (focusTopRight != null) focusTopRight.SetActive(tr);
        if (focusTopLeft != null) focusTopLeft.SetActive(tl);
        if (focusBottomLeft != null) focusBottomLeft.SetActive(bl);
        if (focusBottomRight != null) focusBottomRight.SetActive(br);
    }
}