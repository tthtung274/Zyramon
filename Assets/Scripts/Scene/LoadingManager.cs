
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LoadingManager : MonoBehaviour
{
    // SOLID - SRP:
    // Class chỉ quản lý quá trình loading và giao diện tiến trình.

    // OOP - Encapsulation:
    // Giữ các biến private, chỉ mở cấu hình bằng Inspector.

    // DESIGN PATTERN - State Machine (đơn giản):
    // Loading có ba trạng thái:
    // Loading -> Finishing -> Activating.

    private enum LoadingState
    {
        Loading,
        Finishing,
        Activating
    }

    [Header("Scene")]
    [SerializeField]
    private string gameplaySceneName = "Gameplay";

    [Header("UI References")]
    [SerializeField] private Slider loadingSlider;
    [SerializeField] private TMP_Text percentText;

    [Header("Loading Settings")]
    [SerializeField, Min(0.5f)]
    private float minimumLoadingTime = 2.5f;

    [SerializeField, Min(0.1f)]
    private float progressSpeed = 0.8f;

    [SerializeField, Range(0.1f, 0.99f)]
    private float maximumWaitingProgress = 0.95f;

    [SerializeField, Min(0f)]
    private float finishDelay = 0.3f;

    private float displayedProgress;
    private LoadingState currentState;

    private void Start()
    {
        InitializeUI();
        StartCoroutine(LoadGameplayAsync());
    }

    private void InitializeUI()
    {
        displayedProgress = 0f;

        loadingSlider.minValue = 0f;
        loadingSlider.maxValue = 1f;
        loadingSlider.wholeNumbers = false;
        loadingSlider.interactable = false;

        UpdateUI(0f);
    }

    private IEnumerator LoadGameplayAsync()
    {
        currentState = LoadingState.Loading;

        // Coroutine:
        // Cho Unity một frame để hiển thị Loading Scene.
        yield return null;

        float elapsedTime = 0f;

        // ASYNCHRONOUS LOADING:
        // Tải Gameplay mà không yêu cầu chuyển Scene ngay.
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(gameplaySceneName);

        if (operation == null)
        {
            Debug.LogError(
                "[LoadingManager] Cannot load Gameplay Scene!"
            );
            yield break;
        }

        // Giữ Loading Scene cho đến khi thanh đạt 100%.
        operation.allowSceneActivation = false;

        while (true)
        {
            float deltaTime = Time.unscaledDeltaTime;
            elapsedTime += deltaTime;

            // Unity dừng progress ở 0.9 khi
            // allowSceneActivation = false.
            bool sceneReady = operation.progress >= 0.9f;

            // Chỉ hoàn thành khi Scene đã sẵn sàng
            // và thời gian hiển thị tối thiểu đã kết thúc.
            bool canFinish =
                sceneReady &&
                elapsedTime >= minimumLoadingTime;

            if (canFinish)
                break;

            // Tiến trình thực tế chuẩn hóa từ 0..0.9 về 0..1.
            float realProgress = Mathf.Clamp01(
                operation.progress / 0.9f
            );

            // Giả lập một phần chuyển động để tránh Scene nhẹ
            // lập tức hiển thị 90-100%.
            float timeRatio = Mathf.Clamp01(
                elapsedTime / minimumLoadingTime
            );

            // Ease-out: nhanh ở đầu, chậm dần ở cuối.
            float simulatedProgress =
                1f - Mathf.Pow(1f - timeRatio, 2f);

            // Không cho thanh vượt ngưỡng chờ.
            float targetProgress = Mathf.Min(
                maximumWaitingProgress,
                Mathf.Max(
                    simulatedProgress * maximumWaitingProgress,
                    realProgress * maximumWaitingProgress
                )
            );

            // SOLID - SRP:
            // Chỉ tính tiến trình tại đây.
            // UpdateUI chịu trách nhiệm cập nhật giao diện.

            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                targetProgress,
                progressSpeed * deltaTime
            );

            UpdateUI(displayedProgress);

            yield return null;
        }

        // STATE: Finishing
        currentState = LoadingState.Finishing;

        // Tăng mượt từ tiến trình hiện tại lên 100%.
        while (displayedProgress < 1f)
        {
            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                1f,
                progressSpeed * Time.unscaledDeltaTime
            );

            UpdateUI(displayedProgress);

            yield return null;
        }

        UpdateUI(1f);

        // Giữ 100% trong thời gian rất ngắn.
        yield return new WaitForSecondsRealtime(finishDelay);

        // STATE: Activating
        currentState = LoadingState.Activating;

        // Bây giờ mới kích hoạt Gameplay Scene.
        operation.allowSceneActivation = true;
    }

    private void UpdateUI(float progress)
    {
        // OOP - Encapsulation:
        // Tập trung cập nhật Slider và Text ở một method.

        float normalizedProgress = Mathf.Clamp01(progress);

        loadingSlider.SetValueWithoutNotify(normalizedProgress);

        int percentage = Mathf.FloorToInt(
            normalizedProgress * 100f
        );

        percentText.text = percentage + "%";
    }
}
