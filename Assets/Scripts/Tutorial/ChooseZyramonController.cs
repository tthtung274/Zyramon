using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Zyramon.Data;

// SRP: Display and accept the first-starter selection using world-space sprites.
// Canvas UI is temporarily hidden so it cannot cover or intercept the selection.
public sealed class ChooseZyramonController : MonoBehaviour
{
    [Header("Camera and world-space overlay")]
    [SerializeField] private Camera viewCamera;
    [SerializeField, Min(.1f)] private float distanceFromCamera = 10f;
    [SerializeField] private Vector3 cameraOffset = Vector3.zero;
    [SerializeField] private int sortingOrder = 900;

    [Header("Canvases to hide during starter selection")]
    [SerializeField] private GameObject mainCanvas;
    [SerializeField] private GameObject tutorialCanvas;

    [Header("Starter species (all start at Lv3)")]
    [SerializeField] private ZyramonSpeciesData fireStarter;
    [SerializeField] private ZyramonSpeciesData waterStarter;
    [SerializeField] private ZyramonSpeciesData grassStarter;

    [Header("Choose buttons: SpriteRenderer, no Collider required")]
    [SerializeField] private SpriteRenderer fireChoose;
    [SerializeField] private SpriteRenderer waterChoose;
    [SerializeField] private SpriteRenderer grassChoose;

    [Header("Front sprites")]
    [SerializeField] private SpriteRenderer fireFront;
    [SerializeField] private SpriteRenderer waterFront;
    [SerializeField] private SpriteRenderer grassFront;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;
    [SerializeField, Min(0)] private float maxTapMovementPixels = 20f;

    private Action selectionFinished;
    private bool selecting;
    private bool pointerDown;
    private Vector2 pointerStart;
    private bool canvasStatesSaved;
    private bool mainCanvasWasActive;
    private bool tutorialCanvasWasActive;

    public bool IsChoosing => selecting && gameObject.activeInHierarchy;

    private void Awake()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        if (fireChoose == null) fireChoose = Find("choose_panel_fire_0", "btn_choose_0");
        if (waterChoose == null) waterChoose = Find("choose_panel_water_0", "btn_choose_0");
        if (grassChoose == null) grassChoose = Find("choose_panel_earth_0", "btn_choose_0");
        if (grassChoose == null) grassChoose = Find("choose_panel_grass_0", "btn_choose_0");
        if (fireFront == null) fireFront = Find("choose_panel_fire_0", "Flarex_Front");
        if (waterFront == null) waterFront = Find("choose_panel_water_0", "Aquatter_Front");
        if (grassFront == null) grassFront = Find("choose_panel_earth_0", "Owleaf_Front");

        SortingGroup group = GetComponent<SortingGroup>();
        if (group == null) group = gameObject.AddComponent<SortingGroup>();
        group.sortingOrder = sortingOrder;
    }

    private SpriteRenderer Find(string panelName, string childName)
    {
        Transform panel = transform.Find(panelName);
        if (panel == null) return null;
        foreach (SpriteRenderer sr in panel.GetComponentsInChildren<SpriteRenderer>(true))
            if (sr.gameObject.name == childName) return sr;
        return null;
    }

    // Called by TutorialBattleGuide AFTER the map camera has been restored.
    public void Show(Action finished)
    {
        if (ZyramonPlayerRoster.Count >= ZyramonPlayerRoster.MaxOwned)
        {
            Debug.LogError("[ChooseZyramon] Roster is full; starter cannot be selected.", this);
            return;
        }

        // An inactive GameObject may receive Show() before Awake() has run.
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        ResolveReferences();
        if (viewCamera == null)
        {
            Debug.LogError("[ChooseZyramon] No camera found.", this);
            gameObject.SetActive(false);
            return;
        }

        selectionFinished = finished;
        transform.position = viewCamera.transform.position
            + viewCamera.transform.forward * distanceFromCamera
            + viewCamera.transform.TransformVector(cameraOffset);
        transform.rotation = viewCamera.transform.rotation;
        if (fireFront != null && fireStarter != null) fireFront.sprite = fireStarter.enemySprite;
        if (waterFront != null && waterStarter != null) waterFront.sprite = waterStarter.enemySprite;
        if (grassFront != null && grassStarter != null) grassFront.sprite = grassStarter.enemySprite;

        SaveAndHideCanvases();
        selecting = true;
        pointerDown = false;
        if (debugLogs)
            Debug.Log($"[ChooseZyramon] Shown: fire={fireChoose != null}, water={waterChoose != null}, grass={grassChoose != null}, camera={viewCamera.name}", this);
    }

    private void SaveAndHideCanvases()
    {
        if (!canvasStatesSaved)
        {
            mainCanvasWasActive = mainCanvas != null && mainCanvas.activeSelf;
            tutorialCanvasWasActive = tutorialCanvas != null && tutorialCanvas.activeSelf;
            canvasStatesSaved = true;
        }
        if (mainCanvas != null) mainCanvas.SetActive(false);
        if (tutorialCanvas != null && tutorialCanvas != mainCanvas)
            tutorialCanvas.SetActive(false);
    }

    private void RestoreCanvases()
    {
        if (!canvasStatesSaved) return;
        canvasStatesSaved = false;
        if (mainCanvas != null) mainCanvas.SetActive(mainCanvasWasActive);
        if (tutorialCanvas != null && tutorialCanvas != mainCanvas)
            tutorialCanvas.SetActive(tutorialCanvasWasActive);
    }

    private void Update()
    {
        if (!selecting) return;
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
        if (down) { pointerDown = true; pointerStart = pos; }
        if (!up) return;
        bool tapped = pointerDown && Vector2.Distance(pointerStart, pos) <= maxTapMovementPixels;
        pointerDown = false;
        if (!tapped) return;

        if (Hit(fireChoose, pos)) Select(fireStarter);
        else if (Hit(waterChoose, pos)) Select(waterStarter);
        else if (Hit(grassChoose, pos)) Select(grassStarter);
        else if (debugLogs) Debug.Log($"[ChooseZyramon] Tap did not hit a Choose sprite: {pos}", this);
    }

    private bool Hit(SpriteRenderer sr, Vector2 screen)
    {
        if (sr == null || sr.sprite == null || !sr.enabled ||
            !sr.gameObject.activeInHierarchy || viewCamera == null) return false;

        // A SpriteRenderer is essentially a flat plane: Bounds.Contains(world)
        // incorrectly also tests Z and can reject valid 2D taps.
        Ray ray = viewCamera.ScreenPointToRay(screen);
        Plane plane = new Plane(-viewCamera.transform.forward, sr.bounds.center);
        if (!plane.Raycast(ray, out float distance)) return false;
        Vector3 world = ray.GetPoint(distance);
        Bounds b = sr.bounds;
        return world.x >= b.min.x && world.x <= b.max.x &&
               world.y >= b.min.y && world.y <= b.max.y;
    }

    private void Select(ZyramonSpeciesData starter)
    {
        if (!selecting || starter == null)
        {
            Debug.LogWarning("[ChooseZyramon] Missing selected species asset.", this);
            return;
        }
        if (!ZyramonPlayerRoster.AddStarter(starter, 3))
        {
            Debug.LogError("[ChooseZyramon] Failed to add starter. Check roster capacity, duplicate tutorial_starter_01, and speciesId.", this);
            return;
        }

        selecting = false;
        Action callback = selectionFinished;
        selectionFinished = null;
        if (debugLogs) Debug.Log($"[ChooseZyramon] Selected {starter.displayName} Lv3", this);
        gameObject.SetActive(false); // OnDisable restores canvases.
        callback?.Invoke();
    }

    private void OnDisable()
    {
        selecting = false;
        pointerDown = false;
        RestoreCanvases();
    }
}
