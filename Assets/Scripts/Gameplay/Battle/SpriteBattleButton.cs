
using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
public class SpriteBattleButton : MonoBehaviour
{
    // OBSERVER PATTERN:
    // Các hệ thống khác đăng ký sự kiện Clicked.

    // SOLID - SRP:
    // Chỉ nhận input và phát sự kiện click.

    public event Action Clicked;

    [SerializeField] private Camera targetCamera;
    [SerializeField] private bool interactable = true;

    [Header("Bounce")]
    [SerializeField] private float pressedScale = 0.92f;

    private BoxCollider2D hitbox;
    private Vector3 originalScale;
    private bool pressedInside;

    private void Awake()
    {
        hitbox = GetComponent<BoxCollider2D>();
        originalScale = transform.localScale;

        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    private void Update()
    {
        if (!interactable || targetCamera == null)
            return;

        bool down = false;
        bool up = false;
        Vector2 pointer = default;

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.isPressed)
        {
            var touch = Touchscreen.current.primaryTouch;
            pointer = touch.position.ReadValue();
            down = touch.press.wasPressedThisFrame;
        }
        else if (Touchscreen.current != null &&
                 Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
        {
            var touch = Touchscreen.current.primaryTouch;
            pointer = touch.position.ReadValue();
            up = true;
        }
        else if (Mouse.current != null)
        {
            var mouse = Mouse.current;
            pointer = mouse.position.ReadValue();
            down = mouse.leftButton.wasPressedThisFrame;
            up = mouse.leftButton.wasReleasedThisFrame;
        }

        if (!down && !up)
            return;

        Vector3 world = targetCamera.ScreenToWorldPoint(
            new Vector3(
                pointer.x,
                pointer.y,
                Mathf.Abs(
                    transform.position.z -
                    targetCamera.transform.position.z
                )
            )
        );

        bool inside = hitbox.OverlapPoint(world);

        if (down && inside)
        {
            pressedInside = true;
            transform.localScale =
                originalScale * pressedScale;
        }

        if (up)
        {
            transform.localScale = originalScale;

            if (pressedInside && inside)
                Clicked?.Invoke();

            pressedInside = false;
        }
    }

    private void OnDisable()
    {
        pressedInside = false;
        transform.localScale = originalScale;
    }

    public void SetInteractable(bool value)
    {
        interactable = value;
        hitbox.enabled = value;

        if (!value)
        {
            pressedInside = false;
            transform.localScale = originalScale;
        }
    }
}
