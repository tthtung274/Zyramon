
using UnityEngine;

public class BattleMusicController : MonoBehaviour
{
    // SOLID - SRP:
    // Chỉ quản lý việc chuyển nhạc khi bắt đầu/kết thúc Battle.

    // DESIGN PATTERN - Facade:
    // BattleCameraController chỉ gọi BeginBattle/EndBattle.
    // AudioManager xử lý phát nhạc và khôi phục nhạc cũ.

    [Header("Battle Music")]
    [SerializeField] private AudioClip battleMusic;

    private bool isPlayingBattleMusic;

    public void BeginBattle()
    {
        if (isPlayingBattleMusic)
            return;

        if (battleMusic == null)
        {
            Debug.LogWarning(
                "[BattleMusicController] Battle Music is missing."
            );
            return;
        }

        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.BeginBattleMusic(battleMusic);

        isPlayingBattleMusic = true;
    }

    public void EndBattle()
    {
        if (!isPlayingBattleMusic)
            return;

        isPlayingBattleMusic = false;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.EndBattleMusic();
        }
    }

    private void OnDisable()
    {
        EndBattle();
    }
}
