
using UnityEngine;

public class BattleCameraController : MonoBehaviour
{
    // SOLID - SRP (Single Responsibility Principle):
    // Class chịu trách nhiệm chuyển đổi Camera giữa Map và Battle.
    // Việc phát nhạc được giao cho BattleMusicController.

    // OOP - Encapsulation:
    // Các thông số được giữ private và cấu hình qua Inspector.

    // DESIGN PATTERN - Memento:
    // Lưu trạng thái Camera trước Battle để khôi phục khi thoát.

    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private MapDragCamera mapDragCamera;
    [SerializeField] private Transform battleSystem;

    [Header("Battle Camera")]
    [SerializeField] private Vector2 battlePosition = Vector2.zero;

    [SerializeField, Min(0.1f)]
    private float battleCameraSize = 5f;

    [Header("World Sprite Layout")]
    [SerializeField] private float referenceWidth = 10.8f;
    [SerializeField] private float referenceHeight = 19.2f;
    [SerializeField] private float distanceFromCamera = 10f;

    // DESIGN PATTERN - Component:
    // Tự lấy BattleMusicController trên cùng GameObject.
    // Không cần kéo tham chiếu trong Inspector.
    private BattleMusicController battleMusic;

    private Vector3 savedCameraPosition;
    private float savedCameraSize;
    private bool savedDragEnabled;

    private Transform savedBattleParent;
    private Vector3 savedBattleLocalPosition;
    private Quaternion savedBattleLocalRotation;
    private Vector3 savedBattleLocalScale;


    // Cho GameScreenManager truy cập Camera đang được quản lý.
    // Không thay đổi vị trí, zoom hay trạng thái Camera.
    public Camera ManagedCamera
    {
        get
        {
            return mainCamera != null
                ? mainCamera
                : Camera.main;
        }
    }


    private bool isBattling;

    private void Awake()
    {
        // Tự tìm component quản lý nhạc chiến đấu.
        battleMusic = GetComponent<BattleMusicController>();

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mapDragCamera == null && mainCamera != null)
        {
            mapDragCamera =
                mainCamera.GetComponent<MapDragCamera>();
        }

        if (battleSystem != null)
        {
            // MEMENTO PATTERN:
            // Lưu Transform ban đầu của BattleSystem.
            savedBattleParent = battleSystem.parent;
            savedBattleLocalPosition =
                battleSystem.localPosition;

            savedBattleLocalRotation =
                battleSystem.localRotation;

            savedBattleLocalScale =
                battleSystem.localScale;
        }
    }

    public void EnterBattle()
    {
        if (isBattling ||
            mainCamera == null ||
            battleSystem == null)
        {
            return;
        }

        isBattling = true;

        // MEMENTO PATTERN:
        // Lưu trạng thái Camera trước khi vào trận.
        savedCameraPosition =
            mainCamera.transform.position;

        savedCameraSize =
            mainCamera.orthographicSize;

        savedDragEnabled =
            mapDragCamera != null &&
            mapDragCamera.enabled;

        // Khóa thao tác kéo Map.
        if (mapDragCamera != null)
            mapDragCamera.enabled = false;

        // Chuyển Camera về vị trí Battle.
        Vector3 position =
            mainCamera.transform.position;

        position.x = battlePosition.x;
        position.y = battlePosition.y;

        mainCamera.transform.position = position;

        // Thiết lập zoom cho Battle.
        mainCamera.orthographicSize =
            battleCameraSize;

        // BattleSystem sử dụng World Space Sprite.
        // Gắn vào Camera để bố cục ổn định.
        battleSystem.SetParent(
            mainCamera.transform,
            false
        );

        battleSystem.localPosition =
            new Vector3(
                0f,
                0f,
                distanceFromCamera
            );

        battleSystem.localRotation =
            Quaternion.identity;

        // Không tự thu nhỏ BattleSystem.
        battleSystem.localScale = Vector3.one;

        // Hiển thị toàn bộ Battle.
        battleSystem.gameObject.SetActive(true);

        // AUDIO:
        // Chỉ phát nhạc Battle khi thực sự vào trận.
        // AudioManager sẽ tạm chuyển từ nhạc Map sang Battle.
        if (battleMusic != null)
        {
            battleMusic.BeginBattle();
        }
    }

    public void ExitBattle()
    {
        if (!isBattling)
            return;

        // AUDIO:
        // Dừng nhạc Battle và khôi phục nhạc Map.
        if (battleMusic != null)
        {
            battleMusic.EndBattle();
        }

        // Ẩn BattleSystem trước khi trả lại Camera.
        battleSystem.gameObject.SetActive(false);

        // Khôi phục Transform ban đầu.
        battleSystem.SetParent(
            savedBattleParent,
            false
        );

        battleSystem.localPosition =
            savedBattleLocalPosition;

        battleSystem.localRotation =
            savedBattleLocalRotation;

        battleSystem.localScale =
            savedBattleLocalScale;

        // MEMENTO PATTERN:
        // Khôi phục vị trí và zoom của Camera Map.
        mainCamera.transform.position =
            savedCameraPosition;

        mainCamera.orthographicSize =
            savedCameraSize;

        // Cho phép kéo Map trở lại.
        if (mapDragCamera != null)
            mapDragCamera.enabled = savedDragEnabled;

        isBattling = false;
    }
}
