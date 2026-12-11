
using UnityEngine;

public static class AudioSettingsStore
{
    // SOLID - SRP (Single Responsibility Principle):
    // Class chỉ chịu trách nhiệm đọc và lưu cài đặt âm thanh.

    // OOP - Encapsulation:
    // Khóa PlayerPrefs được giữ private,
    // tránh các class khác sử dụng sai key.

    private const string MusicKey = "Mytherra_Music";
    private const string SoundKey = "Mytherra_Sound";

    public static bool LoadMusic()
    {
        // Mặc định bật nhạc khi chơi lần đầu.
        return PlayerPrefs.GetInt(MusicKey, 1) == 1;
    }

    public static bool LoadSound()
    {
        // Mặc định bật âm thanh khi chơi lần đầu.
        return PlayerPrefs.GetInt(SoundKey, 1) == 1;
    }

    public static void SaveMusic(bool enabled)
    {
        PlayerPrefs.SetInt(MusicKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SaveSound(bool enabled)
    {
        PlayerPrefs.SetInt(SoundKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}
