
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class MapDragCamera : MonoBehaviour
{
    // SOLID - SRP:
    // Class chỉ quản lý Camera: zoom, kéo và giới hạn map.

    // OOP - Encapsulation:
    // Các thông số được đóng gói và chỉnh qua Inspector.

    [Header("Zoom Settings")]
    [SerializeField, Range(1f, 10f)]
    private float cameraSize = 5f;

    [Header("Drag Settings")]
    [SerializeField, Range(0.1f, 3f)]
    private float dragSensitivity = 1f;

    [Header("Map Settings")]
    [SerializeField]
    private bool startAtLeft = true;

    private Camera mainCamera;
    private Bounds mapBounds;

    private bool isInitialized;
    private bool isDragging;

    private Vector2 lastPointerPosition;

    private void Awake()
    {
        mainCamera = GetComponent<Camera>();

        // Camera 2D sử dụng Orthographic.
        mainCamera.orthographic = true;
        mainCamera.orthographicSize = cameraSize;
    }

    public void Initialize(Bounds bounds)
    {
        // OOP - Abstraction:
        // MapBuilder chỉ cần truyền Bounds của map.

        mapBounds = bounds;
        isInitialized = true;

        mainCamera.orthographicSize = cameraSize;

        float halfWidth =
            mainCamera.orthographicSize * mainCamera.aspect;

        Vector3 position = transform.position;

        // Bắt đầu bên trái hoặc giữa map.
        position.x = startAtLeft
            ? mapBounds.min.x + halfWidth
            : mapBounds.center.x;

        position.y = mapBounds.center.y;

        transform.position = position;

        ClampCamera();
    }

    private void Update()
    {
        if (!isInitialized)
            return;

        HandleDrag();
    }

    private void HandleDrag()
    {
        // Mobile: kéo bằng một ngón tay.
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;

            if (touch.press.isPressed)
            {
                ProcessPointer(
                    touch.position.ReadValue(),
                    touch.press.wasPressedThisFrame,
                    true
                );
                return;
            }
        }

        // PC: kéo bằng chuột trái.
        if (Mouse.current != null)
        {
            var mouse = Mouse.current;

            ProcessPointer(
                mouse.position.ReadValue(),
                mouse.leftButton.wasPressedThisFrame,
                mouse.leftButton.isPressed
            );

            return;
        }

        isDragging = false;
    }

    private void ProcessPointer(
        Vector2 screenPosition,
        bool pressedThisFrame,
        bool isPressed)
    {
        if (pressedThisFrame)
        {
            isDragging = true;
            lastPointerPosition = screenPosition;
        }

        if (!isPressed)
        {
            isDragging = false;
            return;
        }

        if (!isDragging)
            return;

        Vector2 delta =
            screenPosition - lastPointerPosition;

        lastPointerPosition = screenPosition;

        // Đổi pixel màn hình thành world units.
        float worldUnitsPerPixel =
            (mainCamera.orthographicSize * 2f)
            / mainCamera.pixelHeight;

        Vector2 movement =
            delta * worldUnitsPerPixel * dragSensitivity;

        Vector3 position = transform.position;

        // Di chuyển cả hai trục X và Y.
        position.x -= movement.x;
        position.y -= movement.y;

        transform.position = position;

        ClampCamera();
    }

    private void ClampCamera()
    {
        // Giữ Camera nằm trong ranh giới map.

        float halfHeight = mainCamera.orthographicSize;
        float halfWidth = halfHeight * mainCamera.aspect;

        float minX = mapBounds.min.x + halfWidth;
        float maxX = mapBounds.max.x - halfWidth;

        float minY = mapBounds.min.y + halfHeight;
        float maxY = mapBounds.max.y - halfHeight;

        Vector3 position = transform.position;

        // Giới hạn chiều ngang.
        position.x = minX <= maxX
            ? Mathf.Clamp(position.x, minX, maxX)
            : mapBounds.center.x;

        // Giới hạn chiều dọc.
        position.y = minY <= maxY
            ? Mathf.Clamp(position.y, minY, maxY)
            : mapBounds.center.y;

        transform.position = position;
    }

    private void OnValidate()
    {
        // Đồng bộ giá trị Zoom khi chỉnh trong Inspector.
        cameraSize = Mathf.Max(0.1f, cameraSize);
    }
}
