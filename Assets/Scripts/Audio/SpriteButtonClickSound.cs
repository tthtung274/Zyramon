using UnityEngine;
using UnityEngine.InputSystem;

// Shared collider-free SpriteRenderer click detector (2D world sprites, no Canvas).
// Keeping audio on a persistent SFX source means it continues playing even when
// clicking a button immediately hides/deactivates that button's GameObject.
public abstract class SpriteTapSoundBase : MonoBehaviour
{
    [Header("Sound played when this sprite is clicked")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField, Min(0f)] private float maxClickMovementPixels = 20f;

    private SpriteRenderer target;
    private Camera inputCamera;
    private bool pressedHere;
    private Vector2 pointerStart;
    private static AudioSource sharedSoundSource;

    protected virtual void Awake()
    {
        target = GetComponent<SpriteRenderer>();
        inputCamera = Camera.main;
    }

    private void Update()
    {
        if (target == null || target.sprite == null || !target.enabled ||
            !target.gameObject.activeInHierarchy)
            return;

        bool down = false, up = false;
        Vector2 pos = default;
        var touch = Touchscreen.current?.primaryTouch;
        if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
        {
            down = touch.press.wasPressedThisFrame;
            up = touch.press.wasReleasedThisFrame;
            pos = touch.position.ReadValue();
        }
        else if (Mouse.current != null)
        {
            down = Mouse.current.leftButton.wasPressedThisFrame;
            up = Mouse.current.leftButton.wasReleasedThisFrame;
            pos = Mouse.current.position.ReadValue();
        }

        if (down)
        {
            pointerStart = pos;
            pressedHere = ContainsScreenPoint(pos);
        }
        if (!up) return;

        bool validClick = pressedHere &&
            Vector2.Distance(pointerStart, pos) <= maxClickMovementPixels &&
            ContainsScreenPoint(pos);
        pressedHere = false;
        if (validClick) PlaySound();
    }

    private bool ContainsScreenPoint(Vector2 screen)
    {
        if (inputCamera == null) inputCamera = Camera.main;
        if (inputCamera == null) return false;

        float distance = Vector3.Dot(
            target.bounds.center - inputCamera.transform.position,
            inputCamera.transform.forward);
        if (distance <= 0f) return false;
        Vector3 world = inputCamera.ScreenToWorldPoint(
            new Vector3(screen.x, screen.y, distance));
        Bounds bounds = target.bounds;
        return world.x >= bounds.min.x && world.x <= bounds.max.x &&
               world.y >= bounds.min.y && world.y <= bounds.max.y;
    }

    public void PlaySound()
    {
        if (clickSound == null) return;
        // Respect the saved global Sound ON/OFF preference, not Music ON/OFF.
        if (AudioManager.Instance != null && !AudioManager.Instance.IsSoundEnabled)
            return;
        if (sharedSoundSource == null)
        {
            var soundObject = new GameObject("Zyramon Sprite Click SFX");
            DontDestroyOnLoad(soundObject);
            sharedSoundSource = soundObject.AddComponent<AudioSource>();
            sharedSoundSource.playOnAwake = false;
            sharedSoundSource.loop = false;
            sharedSoundSource.spatialBlend = 0f; // Non-positional 2D sound.
        }
        sharedSoundSource.PlayOneShot(clickSound, volume);
    }
}

[DefaultExecutionOrder(-1000)] // Handle the tap before BattleWorldController disables the clicked button.
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class SpriteButtonClickSound : SpriteTapSoundBase
{
    // Attach to regular world-space SpriteRenderer buttons and assign Click Sound.
}
