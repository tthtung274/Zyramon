
using UnityEngine;

public class BattleWorldLayout : MonoBehaviour
{
    // SRP: Chỉ quản lý vị trí và tỷ lệ Battle trong Camera.
    // Component Pattern: Tách bố cục khỏi logic trận đấu.

    [SerializeField] private Camera targetCamera;

    [Header("Reference Screen")]
    [SerializeField] private float referenceHeight = 19.2f;
    [SerializeField] private float referenceWidth = 10.8f;

    [SerializeField] private float distanceFromCamera = 10f;

    private Transform originalParent;
    private Vector3 originalLocalPosition;
    private Vector3 originalLocalScale;

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        originalParent = transform.parent;
        originalLocalPosition = transform.localPosition;
        originalLocalScale = transform.localScale;
    }

    private void OnEnable()
    {
        FitToCamera();
    }

    public void FitToCamera()
    {
        if (targetCamera == null)
            return;

        // World Space: giữ Battle bám theo Camera,
        // không chuyển thành Canvas.
        transform.SetParent(targetCamera.transform, false);

        transform.localPosition = new Vector3(
            0f, 0f, distanceFromCamera
        );

        transform.localRotation = Quaternion.identity;

        float visibleHeight =
            targetCamera.orthographicSize * 2f;

        float visibleWidth =
            visibleHeight * targetCamera.aspect;

        // Giữ toàn bộ bố cục nằm trong màn hình.
        float scale = Mathf.Min(
            visibleWidth / referenceWidth,
            visibleHeight / referenceHeight
        );

        transform.localScale =
            Vector3.one * scale;
    }
}
