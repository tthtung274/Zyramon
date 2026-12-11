
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
public class UIButtonBounce : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerExitHandler
{
    // SOLID - SRP:
    // Class chỉ chịu trách nhiệm hiệu ứng nhấn Button.
    // Không xử lý âm thanh hay logic của Button.

    // OOP - Encapsulation:
    // Các thông số hiệu ứng được đóng gói trong class.

    [Header("Bounce Settings")]
    [SerializeField, Range(0.7f, 1f)]
    private float pressedScale = 0.9f;

    [SerializeField, Range(0.01f, 0.5f)]
    private float animationDuration = 0.1f;

    private RectTransform rectTransform;
    private Vector3 originalScale;
    private Coroutine animationCoroutine;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        originalScale = rectTransform.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // Observer Pattern:
        // Nhận thông báo khi người chơi nhấn Button.

        AnimateTo(originalScale * pressedScale);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        AnimateTo(originalScale);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Người chơi kéo tay ra khỏi Button:
        // Khôi phục kích thước gốc.
        AnimateTo(originalScale);
    }

    private void AnimateTo(Vector3 targetScale)
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        animationCoroutine = StartCoroutine(
            ScaleAnimation(targetScale)
        );
    }

    private IEnumerator ScaleAnimation(Vector3 targetScale)
    {
        Vector3 startScale = rectTransform.localScale;
        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            // unscaledDeltaTime:
            // Hiệu ứng vẫn hoạt động khi Time.timeScale = 0.
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / animationDuration
            );

            // SmoothStep giúp chuyển động mềm hơn.
            t = t * t * (3f - 2f * t);

            rectTransform.localScale = Vector3.Lerp(
                startScale,
                targetScale,
                t
            );

            yield return null;
        }

        rectTransform.localScale = targetScale;
        animationCoroutine = null;
    }

    private void OnDisable()
    {
        // Reset scale khi panel bị ẩn.
        // Tránh Button bị thu nhỏ vĩnh viễn.

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }

        if (rectTransform != null)
        {
            rectTransform.localScale = originalScale;
        }
    }
}
