
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Button))]
public class SplashPlayButton : MonoBehaviour
{
    // SOLID - SRP:
    // Class chỉ chịu trách nhiệm chuyển từ Splash sang Loading.

    // OOP - Encapsulation:
    // Scene name được khai báo private, cấu hình qua Inspector.

    [Header("Scene")]
    [SerializeField] private string loadingSceneName = "Loading";

    private Button playButton;

    private void Awake()
    {
        playButton = GetComponent<Button>();
    }

    private void OnEnable()
    {
        // Observer Pattern:
        // Đăng ký sự kiện khi người chơi nhấn Play.
        playButton.onClick.AddListener(OnPlayClicked);
    }

    private void OnDisable()
    {
        playButton.onClick.RemoveListener(OnPlayClicked);
    }

    private void OnPlayClicked()
    {
        // Tránh nhấn Play liên tục khi đang chuyển Scene.
        playButton.interactable = false;

        // AudioManager sử dụng DontDestroyOnLoad,
        // nên nhạc nền và âm thanh không bị hủy khi đổi Scene.
        SceneManager.LoadScene(loadingSceneName);
    }
}
