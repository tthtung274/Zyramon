
public interface IAudioService
{
    // OOP - Abstraction:
    // Định nghĩa chức năng mà không phụ thuộc cách triển khai.

    // SOLID - ISP (Interface Segregation Principle):
    // Chỉ khai báo các chức năng âm thanh cần thiết.

    bool IsMusicEnabled { get; }
    bool IsSoundEnabled { get; }

    void PlayMusic();
    void PlayClickSound();

    void SetMusicEnabled(bool enabled);
    void SetSoundEnabled(bool enabled);
}
