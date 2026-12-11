using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// SRP: Manages gameplay screen transitions, visibility and sprite navigation.
// Memento: remembers menu transforms; NEVER moves the Map camera.
// Menu roots follow the camera position while the map stays unchanged.
public sealed class GameScreenManager : MonoBehaviour
{
    private enum ScreenState { Map, Items, Team, TeamDetail, Battle }

    [Header("Screens (GameObjects)")]
    [SerializeField] private GameObject mapNode;
    [SerializeField] private GameObject items;
    [SerializeField] private GameObject team;
    [SerializeField] private GameObject teamDetail;
    [SerializeField] private GameObject battleSystem;

    [Header("Main Canvas Buttons")]
    [SerializeField] private Button btnTeam;
    [SerializeField] private Button btnItems;

    [Header("Sprite Navigation")]
    [SerializeField] private GameObject itemsClose;
    [SerializeField] private GameObject teamMap;
    [SerializeField] private GameObject detailAll;
    [SerializeField] private GameObject zyra1;
    [SerializeField] private GameObject zyra2;
    [SerializeField] private GameObject zyra3;

    [Header("Battle Camera Manager (GameObject)")]
    [SerializeField] private GameObject battleCameraManager;

    [Header("Menu World-Space Alignment")]
    [Tooltip("Camera X/Y used when the menu sprites were originally laid out. Usually (0,0).")]
    [SerializeField] private Vector2 menuDesignCameraPosition = Vector2.zero;

    [Header("Sprite Click")]
    [SerializeField, Min(0f)] private float maxTapMovement = 20f;
    [SerializeField] private bool debugLogs = true;
    [SerializeField, Min(0.5f)] private float debugHeartbeatSeconds = 3f;
    private float nextDebugHeartbeat;

    private BattleCameraController battleCameraController;
    private Camera controlledCamera;
    private MapDragCamera mapDragCamera;
    [Header("Starter selection (blocks other screens)")]
    [SerializeField] private ChooseZyramonController chooseZyramon;

    [Header("Team roster (drag interaction)")]
    [SerializeField] private TeamRosterUI teamRosterUI;
    [Header("Team detail data binding")]
    [SerializeField] private TeamDetailUI teamDetailUI;

    private ScreenState state;
    private bool initialized;
    private bool lastBattleActive;
    private bool pointerDown;
    private Vector2 pointerStart;

    private Vector3 itemsOriginalPosition;
    private Vector3 teamOriginalPosition;
    private Vector3 detailOriginalPosition;
    private bool originalPositionsCaptured;
    private bool savedMapDragEnabled;
    private bool hasSavedMapDrag;

    // World map remains visible beneath Items, but must not receive input.
    public static bool IsMapInteractionBlocked { get; private set; }

    public int SelectedZyraIndex { get; private set; } = -1;

    private void Awake()
    {
        ResolveCamera();
        if (teamRosterUI == null && team != null) teamRosterUI = team.GetComponent<TeamRosterUI>();
        if (teamDetailUI == null && teamDetail != null) teamDetailUI = teamDetail.GetComponent<TeamDetailUI>();
        if (chooseZyramon == null) chooseZyramon = FindObjectOfType<ChooseZyramonController>(true);
        CaptureMenuPositions();
        if (btnTeam != null) btnTeam.onClick.AddListener(OpenTeam);
        if (btnItems != null) btnItems.onClick.AddListener(OpenItems);
    }

    private void Start()
    {
        lastBattleActive = IsBattleActive();
        if (debugLogs) Debug.Log($"[GameScreen] Start | battleActive={lastBattleActive} " +
            $"battleComponentEnabled={(battleSystem != null && battleSystem.GetComponent<BattleWorldController>() != null ? battleSystem.GetComponent<BattleWorldController>().enabled.ToString() : "N/A")}, " +
            $"introComplete={TutorialProgressStore.IsIntroductionCompleted()}, " +
            $"mapRoot={(mapNode != null ? mapNode.name : "NULL")}", this);
        // Recover old scenes where BattleWorldController was disabled by an invalid encounter.
        if (lastBattleActive && battleSystem != null)
        {
            var controller = battleSystem.GetComponent<BattleWorldController>();
            if (controller != null && !controller.enabled)
            {
                Debug.LogWarning("[GameScreen] Battle root active but BattleWorldController disabled. " +
                    "Closing stale BattleSystem to restore map input.", this);
                battleSystem.SetActive(false);
                lastBattleActive = false;
            }
        }
        SetScreen(lastBattleActive ? ScreenState.Battle : ScreenState.Map);
        // Scene/prefab may have serialized MapDragCamera disabled during testing.
        // On the actual map, initialize it to the usable state.
        RestoreMapDragWhenAvailable();
    }

    private void OnDestroy()
    {
        if (btnTeam != null) btnTeam.onClick.RemoveListener(OpenTeam);
        if (btnItems != null) btnItems.onClick.RemoveListener(OpenItems);
        IsMapInteractionBlocked = false;
    }

    private void ResolveCamera()
    {
        if (battleCameraController == null && battleCameraManager != null)
            battleCameraController = battleCameraManager.GetComponent<BattleCameraController>();
        if (battleCameraController == null) return;

        // BattleCameraManager is NOT a Camera: use the Camera owned by its controller.
        controlledCamera = battleCameraController.ManagedCamera;
        if (controlledCamera != null && mapDragCamera == null)
            mapDragCamera = controlledCamera.GetComponent<MapDragCamera>();
    }

    private bool IsBattleActive() => battleSystem != null && battleSystem.activeInHierarchy;
    private static bool IsMenu(ScreenState s) =>
        s == ScreenState.Items || s == ScreenState.Team || s == ScreenState.TeamDetail;

    private void Update()
    {
        bool battleActive = IsBattleActive();
        if (!initialized || battleActive != lastBattleActive)
        {
            lastBattleActive = battleActive;
            SetScreen(battleActive ? ScreenState.Battle : ScreenState.Map);
        }

        // During starter selection, sprite-only ChooseZyramon has exclusive input.
        RefreshMapButtonVisibility();
        RestoreMapDragWhenAvailable();
        if (debugLogs && Time.unscaledTime >= nextDebugHeartbeat)
        {
            nextDebugHeartbeat = Time.unscaledTime + debugHeartbeatSeconds;
            ResolveCamera();
            Debug.Log($"[GameScreen][State] screen={state}, battleActive={battleActive}, " +
                $"mapActive={(mapNode != null && mapNode.activeInHierarchy)}, " +
                $"settingsBlock={SplashSettingsUI.IsMapInputBlocked}, " +
                $"starterBlock={IsChoosingStarter()}, mapInputBlock={IsMapInteractionBlocked}, " +
                $"dragEnabled={(mapDragCamera != null ? mapDragCamera.enabled.ToString() : "NULL")}, " +
                $"savedDragLock={hasSavedMapDrag}, " +
                $"introComplete={TutorialProgressStore.IsIntroductionCompleted()}, " +
                $"teamButton={(btnTeam != null && btnTeam.gameObject.activeInHierarchy)}, " +
                $"itemsButton={(btnItems != null && btnItems.gameObject.activeInHierarchy)}", this);
        }
        if (IsChoosingStarter()) return;
        if (!IsMenu(state)) return;
        // Align only the menu roots. The map camera and map sprites NEVER move.
        AlignMenuToCamera();
        // Prevent opening TeamDetail when a sprite is being dragged/swapped.
        if (state == ScreenState.Team && teamRosterUI != null && teamRosterUI.SuppressNavigationClick)
            return;
        if (!TryGetTap(out Vector2 screenPoint)) return;

        if (state == ScreenState.Items)
        {
            if (Hit(itemsClose, screenPoint)) CloseItems();
            return;
        }
        if (state == ScreenState.Team)
        {
            if (Hit(teamMap, screenPoint)) { BackToMap(); return; }
            // All nine occupied views are clickable, including 6 Pane_thumb storage slots.
            // TeamRosterUI owns the visual-to-roster mapping (1/2/3 member layout
            // and saved swaps), so do not guess the index from a GameObject name.
            if (teamRosterUI != null)
            {
                int selected = teamRosterUI.MemberIndexAtScreenPoint(screenPoint);
                if (selected >= 0) OpenTeamDetail(selected);
            }
            else
            {
                // Backwards-compatible fallback when TeamRosterUI isn't assigned.
                if (Hit(zyra1, screenPoint)) { OpenTeamDetail(0); return; }
                if (Hit(zyra2, screenPoint)) { OpenTeamDetail(1); return; }
                if (Hit(zyra3, screenPoint)) { OpenTeamDetail(2); return; }
            }
            return;
        }
        if (state == ScreenState.TeamDetail && Hit(detailAll, screenPoint)) BackToTeam();
    }

    private void SetScreen(ScreenState next)
    {
        if (initialized && state == next) return;
        ScreenState previous = state;
        bool wasInitialized = initialized;
        initialized = true;

        if (IsMenu(next))
        {
            if (!wasInitialized || !IsMenu(previous)) LockMapDrag();
            AlignMenuToCamera();
        }
        else
        {
            RestoreMenuPositions();
            // Never override BattleCameraController while Battle is active.
            // If Battle starts from a menu, restore drag AFTER Battle exits.
            if (next == ScreenState.Map)
            {
                RestoreMapDrag();
                RestoreMapDragWhenAvailable();
            }
        }

        state = next;
        SetActive(mapNode, next == ScreenState.Map || next == ScreenState.Items);
        SetActive(items, next == ScreenState.Items);
        SetActive(team, next == ScreenState.Team);
        SetActive(teamDetail, next == ScreenState.TeamDetail);
        if (next == ScreenState.TeamDetail && teamDetailUI != null)
            teamDetailUI.ShowForIndex(SelectedZyraIndex);

        RefreshMapButtonVisibility();
        if (debugLogs) Debug.Log($"[GameScreen] {previous} -> {next} | " +
            $"mapActive={(mapNode != null && mapNode.activeInHierarchy)} " +
            $"battleActive={IsBattleActive()} blocked={IsMapInteractionBlocked}", this);
    }

    private bool IsChoosingStarter() =>
        chooseZyramon != null && chooseZyramon.IsChoosing;

    private void RefreshMapButtonVisibility()
    {
        // A SpriteRenderer overlay does not block InputSystem clicks by itself.
        // Keep MapNode active behind Items, while blocking map node input.
        IsMapInteractionBlocked = state != ScreenState.Map || IsChoosingStarter();
        bool show = state == ScreenState.Map && !IsChoosingStarter();
        if (btnTeam != null && btnTeam.gameObject.activeSelf != show)
            btnTeam.gameObject.SetActive(show);
        if (btnItems != null && btnItems.gameObject.activeSelf != show)
            btnItems.gameObject.SetActive(show);
    }

    private void CaptureMenuPositions()
    {
        if (originalPositionsCaptured) return;
        if (items != null) itemsOriginalPosition = items.transform.position;
        if (team != null) teamOriginalPosition = team.transform.position;
        if (teamDetail != null) detailOriginalPosition = teamDetail.transform.position;
        originalPositionsCaptured = true;
    }

    private void LockMapDrag()
    {
        ResolveCamera();
        if (mapDragCamera == null || hasSavedMapDrag) return;
        savedMapDragEnabled = mapDragCamera.enabled;
        hasSavedMapDrag = true;
        mapDragCamera.enabled = false;
    }

    private void RestoreMapDrag()
    {
        if (!hasSavedMapDrag) return;
        ResolveCamera();
        if (mapDragCamera != null) mapDragCamera.enabled = savedMapDragEnabled;
        hasSavedMapDrag = false;
    }

    // Repair a MapDragCamera left disabled in the scene or after an interrupted
    // UI/Battle transition. Never change camera position or zoom here.
    // Do not override tutorial, settings, starter selection, menu or battle locks.
    private void RestoreMapDragWhenAvailable()
    {
        if (!initialized || state != ScreenState.Map || IsBattleActive() ||
            IsChoosingStarter() || SplashSettingsUI.IsMapInputBlocked ||
            !TutorialProgressStore.IsIntroductionCompleted() || hasSavedMapDrag)
            return;
        ResolveCamera();
        if (mapDragCamera != null && !mapDragCamera.enabled)
        {
            mapDragCamera.enabled = true;
            if (debugLogs) Debug.Log("[GameScreen][Drag] MapDragCamera re-enabled on Map screen.", this);
        }
    }

    private void AlignMenuToCamera()
    {
        CaptureMenuPositions();
        ResolveCamera();
        if (controlledCamera == null)
        {
            Debug.LogWarning("[GameScreen] BattleCameraManager has no managed Camera.", this);
            return;
        }

        // A menu authored at Camera (0,0) should follow the camera's X/Y.
        // Preserve each menu's own original offset and its Z value.
        Vector3 cameraPosition = controlledCamera.transform.position;
        Vector3 delta = new Vector3(
            cameraPosition.x - menuDesignCameraPosition.x,
            cameraPosition.y - menuDesignCameraPosition.y,
            0f
        );
        if (items != null) items.transform.position = itemsOriginalPosition + delta;
        if (team != null) team.transform.position = teamOriginalPosition + delta;
        if (teamDetail != null) teamDetail.transform.position = detailOriginalPosition + delta;
    }

    private void RestoreMenuPositions()
    {
        if (!originalPositionsCaptured) return;
        if (items != null) items.transform.position = itemsOriginalPosition;
        if (team != null) team.transform.position = teamOriginalPosition;
        if (teamDetail != null) teamDetail.transform.position = detailOriginalPosition;
    }

    private static void SetActive(GameObject target, bool visible)
    {
        if (target != null && target.activeSelf != visible) target.SetActive(visible);
    }

    public void OpenItems()
    {
        if (debugLogs) Debug.Log($"[GameScreen][Click] Items | state={state}, battle={IsBattleActive()}, starter={IsChoosingStarter()}", this);
        if (!IsBattleActive() && !IsChoosingStarter() && state == ScreenState.Map) SetScreen(ScreenState.Items);
    }
    public void CloseItems()
    {
        if (state == ScreenState.Items) SetScreen(ScreenState.Map);
    }
    public void OpenTeam()
    {
        if (debugLogs) Debug.Log($"[GameScreen][Click] Team | state={state}, battle={IsBattleActive()}, starter={IsChoosingStarter()}", this);
        if (!IsBattleActive() && !IsChoosingStarter() && state == ScreenState.Map) SetScreen(ScreenState.Team);
    }
    public void BackToMap()
    {
        if (!IsBattleActive()) SetScreen(ScreenState.Map);
    }
    public void OpenTeamDetail(int index)
    {
        if (state != ScreenState.Team || index < 0 || index >= ZyramonPlayerRoster.Count) return;
        SelectedZyraIndex = index;
        SetScreen(ScreenState.TeamDetail);
    }
    public void BackToTeam()
    {
        if (state == ScreenState.TeamDetail) SetScreen(ScreenState.Team);
    }
    public void NotifyBattleStarted() => SetScreen(ScreenState.Battle);
    public void NotifyBattleEnded()
    {
        if (!IsBattleActive()) SetScreen(ScreenState.Map);
    }

    private bool TryGetTap(out Vector2 screenPoint)
    {
        screenPoint = default;
        bool down = false, up = false;
        var touch = Touchscreen.current?.primaryTouch;
        if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
        {
            down = touch.press.wasPressedThisFrame;
            up = touch.press.wasReleasedThisFrame;
            screenPoint = touch.position.ReadValue();
        }
        else if (Mouse.current != null)
        {
            down = Mouse.current.leftButton.wasPressedThisFrame;
            up = Mouse.current.leftButton.wasReleasedThisFrame;
            screenPoint = Mouse.current.position.ReadValue();
        }
        if (down) { pointerDown = true; pointerStart = screenPoint; }
        if (!up) return false;
        bool valid = pointerDown && Vector2.Distance(pointerStart, screenPoint) <= maxTapMovement;
        pointerDown = false;
        return valid;
    }

    private bool Hit(GameObject target, Vector2 screenPoint)
    {
        if (target == null || !target.activeInHierarchy) return false;
        ResolveCamera();
        if (controlledCamera == null) return false;
        foreach (SpriteRenderer sr in target.GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr == null || sr.sprite == null || !sr.enabled) continue;
            float depth = Vector3.Dot(sr.bounds.center - controlledCamera.transform.position,
                                      controlledCamera.transform.forward);
            if (depth <= 0f) continue;
            Vector3 point = controlledCamera.ScreenToWorldPoint(
                new Vector3(screenPoint.x, screenPoint.y, depth));
            Bounds b = sr.bounds;
            if (point.x >= b.min.x && point.x <= b.max.x &&
                point.y >= b.min.y && point.y <= b.max.y) return true;
        }
        return false;
    }
}
