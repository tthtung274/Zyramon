using TMPro;
using UnityEngine;
using UnityEngine.UI;

// SRP: Manages Settings and exposes whether its existing panel blocks map input.
// Direct sprite input must check IsMapInputBlocked; GraphicRaycaster alone does not block it.
public class SplashSettingsUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Input Blocking (existing Panel Image)")]
    [SerializeField] private Image blockingPanel;

    [Header("Buttons")]
    [SerializeField] private Button settingButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button musicButton;
    [SerializeField] private Button soundButton;

    [Header("Music UI")]
    [SerializeField] private Image musicIcon;
    [SerializeField] private Sprite musicOnSprite;
    [SerializeField] private Sprite musicOffSprite;
    [SerializeField] private TMP_Text musicTitle;

    [Header("Sound UI")]
    [SerializeField] private Image soundIcon;
    [SerializeField] private Sprite soundOnSprite;
    [SerializeField] private Sprite soundOffSprite;
    [SerializeField] private TMP_Text soundTitle;

    private static SplashSettingsUI instance;
    private IAudioService audioService;
    private MapDragCamera mapDragCamera;
    private bool previousDragEnabled;
    private bool dragLocked;

    // Always reads the real panel state, so no frame-delay or stale bool.
    public static bool IsMapInputBlocked =>
        instance != null &&
        instance.isActiveAndEnabled &&
        instance.settingsPanel != null &&
        instance.settingsPanel.activeInHierarchy &&
        instance.blockingPanel != null &&
        instance.blockingPanel.isActiveAndEnabled &&
        instance.blockingPanel.raycastTarget;

    public bool IsSettingsOpen =>
        settingsPanel != null && settingsPanel.activeInHierarchy;

    private void Awake()
    {
        instance = this;
        if (blockingPanel == null && settingsPanel != null)
            blockingPanel = settingsPanel.GetComponent<Image>();

        // Map Drag is optional; auto-find it without adding an Inspector field.
        if (Camera.main != null)
            mapDragCamera = Camera.main.GetComponent<MapDragCamera>();

        if (settingButton != null) settingButton.onClick.AddListener(OpenSettings);
        if (closeButton != null) closeButton.onClick.AddListener(CloseSettings);
        if (musicButton != null) musicButton.onClick.AddListener(ToggleMusic);
        if (soundButton != null) soundButton.onClick.AddListener(ToggleSound);

        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void Start()
    {
        audioService = AudioManager.Instance;
        if (audioService == null)
            Debug.LogError("[SplashSettingsUI] AudioManager not found!", this);
        RefreshUI();
    }

    private void OpenSettings()
    {
        RefreshUI();
        if (settingsPanel != null) settingsPanel.SetActive(true);
        LockMapDrag();
    }

    private void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        UnlockMapDrag();
    }

    private void LockMapDrag()
    {
        if (dragLocked) return;
        if (mapDragCamera == null && Camera.main != null)
            mapDragCamera = Camera.main.GetComponent<MapDragCamera>();
        if (mapDragCamera == null) return;

        previousDragEnabled = mapDragCamera.enabled;
        mapDragCamera.enabled = false;
        dragLocked = true;
    }

    private void UnlockMapDrag()
    {
        if (!dragLocked) return;
        dragLocked = false;
        if (mapDragCamera != null) mapDragCamera.enabled = previousDragEnabled;
    }

    private void ToggleMusic()
    {
        if (audioService == null) return;
        audioService.SetMusicEnabled(!audioService.IsMusicEnabled);
        RefreshMusicUI();
    }

    private void ToggleSound()
    {
        if (audioService == null) return;
        audioService.SetSoundEnabled(!audioService.IsSoundEnabled);
        RefreshSoundUI();
    }

    private void RefreshUI()
    {
        if (audioService == null) return;
        RefreshMusicUI();
        RefreshSoundUI();
    }

    private void RefreshMusicUI()
    {
        bool enabled = audioService.IsMusicEnabled;
        if (musicIcon != null) musicIcon.sprite = enabled ? musicOnSprite : musicOffSprite;
        if (musicTitle != null) musicTitle.text = enabled ? "MUSIC ON" : "MUSIC OFF";
    }

    private void RefreshSoundUI()
    {
        bool enabled = audioService.IsSoundEnabled;
        if (soundIcon != null) soundIcon.sprite = enabled ? soundOnSprite : soundOffSprite;
        if (soundTitle != null) soundTitle.text = enabled ? "SOUND ON" : "SOUND OFF";
    }

    private void OnDisable()
    {
        UnlockMapDrag();
        if (instance == this) instance = null;
    }

    private void OnEnable() => instance = this;

    private void OnDestroy()
    {
        UnlockMapDrag();
        if (instance == this) instance = null;
        if (settingButton != null) settingButton.onClick.RemoveListener(OpenSettings);
        if (closeButton != null) closeButton.onClick.RemoveListener(CloseSettings);
        if (musicButton != null) musicButton.onClick.RemoveListener(ToggleMusic);
        if (soundButton != null) soundButton.onClick.RemoveListener(ToggleSound);
    }
}
