using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems; // 클릭 이벤트를 받기 위해 필요
using TMPro;

// IPointerClickHandler: UI 요소 클릭을 감지하는 인터페이스
public class ItemSlot : MonoBehaviour, IPointerClickHandler {
    [Header("UI 연결 (프리팹 내부)")]
    public Image slotBackgroundImage;
    public Image gradeFrameImage;
    public Image itemIconImage;
    public TextMeshProUGUI countText;
    public GameObject focusObject; // 'Focus' 오브젝트 연결

    // --- 내부 데이터 ---
    private InventoryItemData itemData;
    private InventoryUI inventoryUI; // 자신을 관리하는 부모 UI

    public InventoryItemData ItemData { get { return itemData; } }

    /// <summary>
    /// InventoryUI가 호출하여 슬롯을 초기화하는 함수
    /// </summary>
    public void Initialize(InventoryItemData data, InventoryUI uiManager) {
        this.itemData = data;
        this.inventoryUI = uiManager;

        // (프리팹 구조 확인 - 옵션)
        if (focusObject == null) focusObject = transform.Find("Focus")?.gameObject;
        // ... (다른 컴포넌트들도 null이면 Find로 찾도록 추가 가능) ...

        // 초기 포커스 상태는 비활성화
        Deselect();
    }

    /// <summary>
    // 이 슬롯이 클릭되었을 때 호출됨 (IPointerClickHandler)
    /// </summary>
    public void OnPointerClick(PointerEventData eventData) {
        // 부모 UI 매니저에게 "내가 클릭됐어!"라고 알림
        if (inventoryUI != null) {
            inventoryUI.OnSlotClicked(this, itemData);
        }
    }

    /// <summary>
    /// 이 슬롯을 포커스 상태(활성화)로 만듦
    /// </summary>
    public void Select() {
        if (focusObject != null) {
            focusObject.SetActive(true);
        }
    }

    /// <summary>
    /// 이 슬롯을 포커스 해제 상태(비활성화)로 만듦
    /// </summary>
    public void Deselect() {
        if (focusObject != null) {
            focusObject.SetActive(false);
        }
    }
}