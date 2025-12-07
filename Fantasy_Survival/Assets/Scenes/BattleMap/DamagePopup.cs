using UnityEngine;
using TMPro;
using System.Collections;

public class DamagePopup : MonoBehaviour {
    [SerializeField] private TextMeshProUGUI textMesh;
    [SerializeField] private float textDuration = 1f;
    [SerializeField] private float textMoveSpeed = 25f;

    // 앵커 포지션을 저장할 변수
    private Vector2 startPosition;

    void Awake() {
        if (textMesh == null) {
            textMesh = GetComponent<TextMeshProUGUI>();
        }
        // 이 텍스트가 생성된 로컬 위치를 기억
        startPosition = GetComponent<RectTransform>().anchoredPosition;
    }

    // 외부(EnemyHealthBar)에서 호출하여 데미지 값을 설정하고 팝업을 시작
    public void Setup(float damageAmount) {
        if (damageAmount > 0)
            textMesh.text = damageAmount.ToString();
        else
            textMesh.text = "Miss";
        StartCoroutine(DamagePopupCoroutine());
    }

    private IEnumerator DamagePopupCoroutine() {
        float timer = 0f;
        Color startColor = textMesh.color;
        startColor.a = 1f;
        textMesh.color = startColor;

        RectTransform rectTransform = GetComponent<RectTransform>();

        while (timer < textDuration) {
            timer += Time.deltaTime;
            float progress = timer / textDuration;

            // 이동 (시작 위치(startPosition) 기준)
            rectTransform.anchoredPosition = startPosition + new Vector2(0, progress * textMoveSpeed);
            // 페이드아웃
            textMesh.color = new Color(startColor.r, startColor.g, startColor.b, 1f - progress);

            yield return null;
        }
        Destroy(gameObject);
    }
}