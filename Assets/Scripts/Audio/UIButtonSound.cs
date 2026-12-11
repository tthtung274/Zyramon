
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    // SOLID - SRP:
    // Class chỉ xử lý sự kiện âm thanh khi nhấn Button.

    // SOLID - DIP (Dependency Inversion Principle):
    // Logic phát âm thanh sử dụng IAudioService,
    // thay vì trực tiếp điều khiển AudioSource.

    // DESIGN PATTERN - Observer:
    // Đăng ký callback vào Button.onClick.
    // Khi Button được nhấn, callback được gọi.

    private Button button;
    private IAudioService audioService;

    private void Awake()
    {
        button = GetComponent<Button>();

        // Singleton đóng vai trò điểm truy cập service.
        // Phần phát âm thanh làm việc qua interface.
        audioService = AudioManager.Instance;
    }

    private void OnEnable()
    {
        button.onClick.AddListener(PlayClick);
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(PlayClick);
    }

    private void PlayClick()
    {
        // Hỗ trợ trường hợp AudioManager khởi tạo sau.
        if (audioService == null)
            audioService = AudioManager.Instance;

        audioService?.PlayClickSound();
    }
}
