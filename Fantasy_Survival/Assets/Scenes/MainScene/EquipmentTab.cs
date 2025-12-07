using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class EquipmentTab : MonoBehaviour {
    private static List<EquipmentTab> allTabs = new List<EquipmentTab>();

    private Button tabButtonComponent;
    private GameObject iconNormalObject;
    private GameObject iconFocusObject;

    void Awake() {
        tabButtonComponent = GetComponent<Button>();
        if (tabButtonComponent == null) {
            Debug.LogError($"'{gameObject.name}'에 Button 컴포넌트가 없습니다.", gameObject);
            this.enabled = false;
            return;
        }

        Transform normalTransform = transform.Find("IconNormal");
        Transform focusTransform = transform.Find("IconFocus");

        if (normalTransform == null || focusTransform == null) {
            Debug.LogError($"'{gameObject.name}'에서 'IconNormal' 또는 'IconFocus' 자식 오브젝트를 찾을 수 없습니다.", gameObject);
            this.enabled = false;
            return;
        }
        iconNormalObject = normalTransform.gameObject;
        iconFocusObject = focusTransform.gameObject;
    }

    void OnEnable() {
        if (!allTabs.Contains(this)) {
            allTabs.Add(this);
        }
        if (tabButtonComponent != null) {
            tabButtonComponent.onClick.AddListener(HandleClick);
        }
    }

    void OnDisable() {
        allTabs.Remove(this);
        if (tabButtonComponent != null) {
            tabButtonComponent.onClick.RemoveListener(HandleClick);
        }
    }

    void Start() {
        if (transform.GetSiblingIndex() == 0) {
            SetSelected(false);
        } else {
            SetDeselected();
        }
    }
    private void HandleClick() {
        foreach (EquipmentTab tab in allTabs) {
            if (tab != this) {
                tab.SetDeselected();
            }
        }
        SetSelected();
    }

    public void SetSelected(bool updateVisuals = true) {
        if (iconNormalObject != null)
            iconNormalObject.SetActive(false);
        if (iconFocusObject != null)
            iconFocusObject.SetActive(true);
    }

    public void SetDeselected() {
        if (iconNormalObject != null)
            iconNormalObject.SetActive(true);
        if (iconFocusObject != null)
            iconFocusObject.SetActive(false);
    }
}