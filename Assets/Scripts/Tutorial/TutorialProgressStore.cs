
using UnityEngine;

// State Pattern:
// Mỗi giá trị đại diện cho một mốc đã hoàn thành.
public enum TutorialProgress
{
    NotStarted = 0,
    IntroductionCompleted = 1
}

public static class TutorialProgressStore
{
    // SOLID - SRP:
    // Chỉ chịu trách nhiệm lưu và đọc tiến trình.

    // OOP - Encapsulation:
    // Ẩn khóa PlayerPrefs trong class.

    private const string ProgressKey =
        "Zyramon_TutorialProgress";

    public static TutorialProgress Load()
    {
        int value = PlayerPrefs.GetInt(ProgressKey, 0);

        return value >= (int)TutorialProgress.IntroductionCompleted
            ? TutorialProgress.IntroductionCompleted
            : TutorialProgress.NotStarted;
    }

    public static bool IsIntroductionCompleted()
    {
        return Load() >=
            TutorialProgress.IntroductionCompleted;
    }

    public static void CompleteIntroduction()
    {
        // Chỉ lưu khi hoàn thành màn hình thứ hai.
        // Không lưu khi chuyển câu hội thoại.

        if (IsIntroductionCompleted())
            return;

        PlayerPrefs.SetInt(
            ProgressKey,
            (int)TutorialProgress.IntroductionCompleted
        );

        PlayerPrefs.Save();
    }

#if UNITY_EDITOR
    // Dùng để kiểm tra lại Tutorial từ đầu.
    public static void ResetForTesting()
    {
        PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.Save();
    }
#endif
}
