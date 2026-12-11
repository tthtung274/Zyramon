
using UnityEngine;

public class MapBuilder : MonoBehaviour
{
    // SOLID - SRP:
    // Class chỉ chịu trách nhiệm tạo map.
    // Không xử lý thao tác kéo Camera.

    // OOP - Encapsulation:
    // Các thuộc tính private được cấu hình qua Inspector.

    [Header("Map Sprite - 2860 x 1136")]
    [SerializeField] private Sprite mapSprite;

    [Header("Map Settings")]
    [SerializeField, Min(0.1f)]
    private float mapHeight = 10f;

    [SerializeField] private int sortingOrder = -10;

    [Header("Camera")]
    [SerializeField] private MapDragCamera mapCamera;

    private Transform mapContainer;

    private void Start()
    {
        BuildMap();
    }

    private void BuildMap()
    {
        if (mapSprite == null)
        {
            Debug.LogError(
                "[MapBuilder] Map sprite is missing."
            );
            return;
        }

        // Tạo container chứa map.
        GameObject container = new GameObject("MapContainer");
        mapContainer = container.transform;
        mapContainer.SetParent(transform, false);

        // Tạo một map duy nhất.
        GameObject mapObject = new GameObject("Map");

        mapObject.transform.SetParent(mapContainer, false);

        SpriteRenderer renderer =
            mapObject.AddComponent<SpriteRenderer>();

        renderer.sprite = mapSprite;
        renderer.sortingOrder = sortingOrder;

        // Giữ nguyên tỷ lệ ảnh, chuẩn hóa chiều cao.
        float scale = mapHeight / mapSprite.bounds.size.y;
        mapObject.transform.localScale = Vector3.one * scale;

        float mapWidth = mapSprite.bounds.size.x * scale;

        // Bù pivot để map bắt đầu từ X = 0
        // và được căn giữa theo trục Y.
        float centerX = mapSprite.bounds.center.x * scale;
        float centerY = mapSprite.bounds.center.y * scale;

        mapObject.transform.localPosition = new Vector3(
            mapWidth * 0.5f - centerX,
            -centerY,
            0f
        );

        // Lấy Bounds thực tế của SpriteRenderer.
        Bounds mapBounds = renderer.bounds;

        // OOP - Abstraction:
        // Chỉ truyền giới hạn map cho Camera.
        if (mapCamera != null)
        {
            mapCamera.Initialize(mapBounds);
        }

        Debug.Log(
            $"[MapBuilder] Map created: " +
            $"{mapWidth:F2} x {mapHeight:F2}"
        );
    }
}
