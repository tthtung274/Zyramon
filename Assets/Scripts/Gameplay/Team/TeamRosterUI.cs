using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Zyramon.Data;

// SRP: displays the owned roster; permits drag-swap between any occupied slots.
// Uses SpriteRenderer/TMP (world-space), not Canvas UI or colliders.
[DefaultExecutionOrder(-200)]
public sealed class TeamRosterUI : MonoBehaviour
{
    [Serializable]
    private class View
    {
        public GameObject root;
        public SpriteRenderer panel, icon, front, hpFill;
        [NonSerialized] public GameObject panelRoot;
        public TMP_Text name, level, hp, slotNumber;
        [NonSerialized] public Vector3 originalHpScale;
        [NonSerialized] public bool ready;

        // Search nested prefabs too: Zyra_1 and Zyra_3 may not have identical nesting.
        private static Transform FindDeep(Transform root, string childName)
        {
            if (root == null) return null;
            if (string.Equals(root.name, childName, StringComparison.OrdinalIgnoreCase)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform FindPathOrDeep(Transform root, string path)
        {
            if (root == null) return null;
            Transform found = root.Find(path);
            if (found != null) return found;
            string[] names = path.Split('/');
            return FindDeep(root, names[names.Length - 1]);
        }

        private static SpriteRenderer SpriteAt(Transform root, string path)
        {
            Transform found = FindPathOrDeep(root, path);
            return found != null ? found.GetComponentInChildren<SpriteRenderer>(true) : null;
        }

        private static TMP_Text TextAt(Transform root, string path)
        {
            Transform found = FindPathOrDeep(root, path);
            return found != null ? found.GetComponent<TMP_Text>() : null;
        }

        public void Setup(bool main)
        {
            if (root == null) return;
            Transform t = root.transform;
            if (main)
            {
                // Pane_tooltip is a GameObject: its visibility is independent
                // from the renderer that draws the element-coloured background.
                Transform pane = t.Find("Pane_tooltip");
                if (panelRoot == null && pane != null) panelRoot = pane.gameObject;
                if (panel == null && pane != null) panel = pane.GetComponent<SpriteRenderer>();
                if (panel == null) panel = SpriteAt(t, "Pane_tooltip/TypeBackground");
                if (panel == null) panel = SpriteAt(t, "Pane_tooltip/Background");
                if (panel == null) panel = SpriteAt(t, "Pane_tooltip/Pane_bg");
                // Top front comes from an explicit per-slot binding in Awake().
                // Fallback is allowed only if that binding is not assigned.
                if (front == null) front = SpriteAt(t, "Zyramon_L");
                if (front == null) front = SpriteAt(t, "Zyramon_M");
                if (front == null) front = SpriteAt(t, "Zyramon_R");
                if (front == null) front = SpriteAt(t, "Zyramon");
                if (name == null) name = TextAt(t, "Pane_tooltip/Txt_Name");
                if (level == null) level = TextAt(t, "Pane_tooltip/Txt_Level");
                if (hpFill == null) hpFill = SpriteAt(t, "Pane_tooltip/Hpbar_fill");
                if (hp == null) hp = TextAt(t, "Pane_tooltip/Txt_HP");
                if (slotNumber == null) slotNumber = TextAt(t, "Txt_SlotNumber");
            }
            else
            {
                if (panel == null) panel = t.GetComponent<SpriteRenderer>();
                if (panel == null) panel = SpriteAt(t, "Background");
                if (icon == null) icon = SpriteAt(t, "Icon");
                if (name == null) name = TextAt(t, "Txt_Name");
                if (level == null) level = TextAt(t, "Txt_Level");
                if (hpFill == null) hpFill = SpriteAt(t, "Hpbar_fill");
                if (hp == null) hp = TextAt(t, "Txt_HP");
            }
            if (hpFill != null) originalHpScale = hpFill.transform.localScale;
            ready = true;
        }

        public void Show(ZyramonPlayerRoster.Member member, Sprite fire, Sprite water, Sprite grass, bool logDiagnostics = false)
        {
            if (root == null) return;
            if (member == null)
            {
                root.SetActive(false);
                return;
            }

            var species = ZyramonPlayerRoster.FindSpecies(member.speciesId);
            if (species == null)
            {
                root.SetActive(false);
                Debug.LogWarning("[Team] Species asset not found for ID: " + member.speciesId, root);
                return;
            }

            root.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);
            // Rebind the REAL panel on each refresh. Dragged members must never
            // carry their previous slot's element background into the new slot.
            if (panelRoot != null)
            {
                SpriteRenderer actualPanel = panelRoot.GetComponent<SpriteRenderer>();
                if (actualPanel != null) panel = actualPanel;
            }
            int levelValue = ZyramonExperience.LevelFromTotal(member.totalExp);
            if (name != null) { name.enabled = true; name.text = species.displayName; }
            if (level != null) { level.enabled = true; level.text = "Lv" + levelValue; }

            // Explicitly replace template art for EVERY top slot.
            if (front != null)
            {
                // Team uses Front, never the Back battle sprite.
                front.sprite = species.enemySprite;
                front.enabled = front.sprite != null;
                if (front.sprite == null)
                    Debug.LogWarning($"[Team] {species.displayName}: enemySprite (Front) is missing in asset {species.name}.", root);
            }
            else
                Debug.LogWarning("[Team] Missing Front SpriteRenderer in " + root.name + ". Drag the actual character SpriteRenderer into Top Slot's Front field.", root);

            if (icon != null)
            {
                icon.sprite = species.avatarSprite;
                icon.enabled = icon.sprite != null;
            }

            Sprite selected = species.element == Element.Fire ? fire :
                              species.element == Element.Water ? water : grass;
            if (panel != null)
            {
                // Do not keep an old template background when no element sprite is assigned.
                panel.sprite = selected;
                panel.enabled = selected != null;
                if (selected == null)
                    Debug.LogWarning("[Team] Missing element background asset for " + species.displayName, root);
            }
            else
                Debug.LogWarning("[Team] Missing element background SpriteRenderer under " + root.name + ". Assign Top Element Background; if Pane_tooltip is Empty, add a SpriteRenderer to its intended background object.", root);
            if (logDiagnostics)
            {
                string selectedName = selected == null ? "NULL" : selected.name;
                string paneName = panelRoot == null ? "NULL" : panelRoot.name;
                string rendererName = panel == null ? "NULL" : panel.name;
                string spriteName = panel == null || panel.sprite == null ? "NULL" : panel.sprite.name;
                string layerName = panel == null ? "N/A" : panel.sortingLayerName;
                string order = panel == null ? "N/A" : panel.sortingOrder.ToString();
                string alpha = panel == null ? "N/A" : panel.color.a.ToString("F2");
                string scale = panel == null ? "N/A" : panel.transform.lossyScale.ToString("F3");
                string pos = panel == null ? "N/A" : panel.transform.position.ToString("F2");
                string frontOrder = front == null ? "N/A" : front.sortingOrder.ToString();
                string frontLayer = front == null ? "N/A" : front.sortingLayerName;
                bool paneActive = panelRoot != null && panelRoot.activeInHierarchy;
                bool rendererActive = panel != null && panel.gameObject.activeInHierarchy;
                bool rendererEnabled = panel != null && panel.enabled;
                Debug.Log($"[Team][PANE] slot={root.name} species={species.displayName} element={species.element} " +
                          $"chosenSprite={selectedName}, paneRoot={paneName} active={paneActive}, " +
                          $"renderer={rendererName} active={rendererActive} enabled={rendererEnabled}, " +
                          $"assignedSprite={spriteName}, alpha={alpha}, scale={scale}, worldPos={pos}, " +
                          $"layer={layerName} order={order}, frontLayer={frontLayer} frontOrder={frontOrder}", root);
                if (selected == null)
                    Debug.LogError($"[Team][PANE] {root.name}: Missing Sprite asset for {species.element}. Assign Top Fire/Water/Grass on TeamRosterUI.", root);
                if (panel == null)
                    Debug.LogError($"[Team][PANE] {root.name}: Pane Element SpriteRenderer is NULL.", root);
                else
                {
                    if (!rendererActive || !rendererEnabled)
                        Debug.LogWarning($"[Team][PANE] {root.name}: Pane SpriteRenderer is inactive or disabled.", panel);
                    if (panel.color.a <= .01f)
                        Debug.LogWarning($"[Team][PANE] {root.name}: SpriteRenderer alpha is effectively zero.", panel);
                    if (panel.transform.lossyScale.x == 0 || panel.transform.lossyScale.y == 0)
                        Debug.LogWarning($"[Team][PANE] {root.name}: Pane scale is zero.", panel);
                    if (front != null && panel.sortingLayerID == front.sortingLayerID && panel.sortingOrder < front.sortingOrder)
                        Debug.LogWarning($"[Team][PANE] {root.name}: Pane draws BEHIND Front in same sorting layer (Pane order {panel.sortingOrder}, Front {front.sortingOrder}). This may be intended depending on layout.", panel);
                }
            }

            if (front != null && front.sprite != null && front.sprite.name.IndexOf(species.displayName, StringComparison.OrdinalIgnoreCase) < 0)
                Debug.LogWarning($"[Team] Check sprite asset: {species.displayName} uses Front sprite '{front.sprite.name}' from '{species.name}'.", root);

            if (hpFill != null)
            {
                hpFill.enabled = true;
                hpFill.transform.localScale = originalHpScale;
            }
            int maxHP = species.MaxHPAtLevel(levelValue);
            if (hp != null) hp.text = maxHP + "/" + maxHP;
        }
    }

    [Header("Battle Camera Manager (GameObject)")]
    [SerializeField] private GameObject battleCameraManager;
    [Header("HUD")]
    [SerializeField] private TMP_Text ownedCountText;
    [Header("Top: Zyra_1, Zyra_2, Zyra_3")]
    [SerializeField] private GameObject zyra1, zyra2, zyra3;
    [Header("Storage: team_slot_1 .. team_slot_6")]
    [SerializeField] private GameObject storageRoot;
    [Header("Element background sprites for top")]
    [SerializeField] private Sprite topFire, topWater, topGrass;
    [Header("Element background sprites for storage")]
    [SerializeField] private Sprite storageFire, storageWater, storageGrass;
    [Header("Drag to swap (top-to-top from 2 owned; storage from 4)")]
    [SerializeField, Min(4)] private float dragThresholdPixels = 15f;
    [SerializeField] private bool debugLogs;

    [Header("Top Front Sprites - DRAG EXACTLY L / M / R")]
    [SerializeField] private SpriteRenderer zyramonL;
    [SerializeField] private SpriteRenderer zyramonM;
    [SerializeField] private SpriteRenderer zyramonR;

    [Header("Top Pane_tooltip GameObjects (visibility)")]
    [SerializeField] private GameObject paneTooltip1;
    [SerializeField] private GameObject paneTooltip2;
    [SerializeField] private GameObject paneTooltip3;

    [Header("Top Element Background SpriteRenderers")]
    [SerializeField] private SpriteRenderer paneElement1;
    [SerializeField] private SpriteRenderer paneElement2;
    [SerializeField] private SpriteRenderer paneElement3;

    [Header("Additional Top References (optional)")]
    [SerializeField] private View topSlot1 = new View();
    [SerializeField] private View topSlot2 = new View();
    [SerializeField] private View topSlot3 = new View();

    private View[] top;
    private readonly View[] lower = { new View(), new View(), new View(), new View(), new View(), new View() };
    private readonly int[] topIndex = { -1, -1, -1 };
    private List<ZyramonPlayerRoster.Member> members = new List<ZyramonPlayerRoster.Member>();
    private Camera inputCamera;
    private bool pressHeld, dragging;
    private int draggedIndex = -1;
    private Transform draggedTransform;
    private Vector3 originalDragPosition;
    private Vector3 originalDragScale;
    private Vector3 dragOffset;
    private Vector2 pointerStart;
    private int blockedClickFrame = -1;

    // GameScreenManager uses this to avoid opening TeamDetail after a drag.
    public bool SuppressNavigationClick => dragging || blockedClickFrame == Time.frameCount;
    // Translate a tap on any occupied Top/Storage view to its saved roster index.
    // Navigation remains in GameScreenManager; this does not interfere with dragging.
    public int MemberIndexAtScreenPoint(Vector2 screenPoint)
    {
        if (!isActiveAndEnabled || dragging || pressHeld ||
            blockedClickFrame == Time.frameCount || GetCamera() == null)
            return -1;
        return HitIndex(screenPoint);
    }

    public int SelectedTeamMemberCount => Mathf.Min(members.Count, 3);
    public int MemberIndexForTopSlot(int visualIndex) =>
        visualIndex >= 0 && visualIndex < 3 ? topIndex[visualIndex] : -1;

    private void Awake()
    {
        top = new[] { topSlot1, topSlot2, topSlot3 };
        top[0].root = zyra1 != null ? zyra1 : transform.Find("Zyra_1")?.gameObject;
        top[1].root = zyra2 != null ? zyra2 : transform.Find("Zyra_2")?.gameObject;
        top[2].root = zyra3 != null ? zyra3 : transform.Find("Zyra_3")?.gameObject;
        // Explicit assignments take priority over previous / template references.
        top[0].front = zyramonL != null ? zyramonL : top[0].front;
        top[1].front = zyramonM != null ? zyramonM : top[1].front;
        top[2].front = zyramonR != null ? zyramonR : top[2].front;
        top[0].panelRoot = paneTooltip1;
        top[1].panelRoot = paneTooltip2;
        top[2].panelRoot = paneTooltip3;
        top[0].panel = paneElement1 != null ? paneElement1 : top[0].panel;
        top[1].panel = paneElement2 != null ? paneElement2 : top[1].panel;
        top[2].panel = paneElement3 != null ? paneElement3 : top[2].panel;

        if (storageRoot == null) storageRoot = transform.Find("Bg_team_slots")?.gameObject;
        for (int i = 0; i < 3; i++)
        {
            top[i].Setup(true);
            if (debugLogs && top[i].root != null)
                Debug.Log($"[Team] {top[i].root.name}: Front={(top[i].front != null ? top[i].front.name : "NULL")}, Panel={(top[i].panel != null ? top[i].panel.name : "NULL")}", top[i].root);
        }
        for (int i = 0; i < 6; i++)
        {
            if (storageRoot != null)
                lower[i].root = storageRoot.transform.Find("team_slot_" + (i + 1) + "/Pane_thumb")?.gameObject;
            lower[i].Setup(false);
        }
        if (ownedCountText == null)
            ownedCountText = transform.Find("Hud_mons/Text (TMP)")?.GetComponent<TMP_Text>();
    }

    private void OnEnable() => Refresh();
    private void OnDisable() => CancelDrag();

    public void Refresh()
    {
        if (dragging) CancelDrag();
        members = ZyramonPlayerRoster.GetAll();
        int count = members.Count;
        if (debugLogs)
        {
            Debug.Log("[Team] Saved roster count=" + count + " (not the number of Encounter entries).", this);
            for (int i = 0; i < members.Count; i++)
                Debug.Log($"[Team] #{i + 1}: speciesId={members[i].speciesId}, ownershipId={members[i].ownershipId}, totalExp={members[i].totalExp}", this);
        }
        if (debugLogs)
        {
            Debug.Log($"[Team][SPRITES] Top Fire={(topFire != null ? topFire.name : "NULL")}, " +
                      $"Water={(topWater != null ? topWater.name : "NULL")}, " +
                      $"Grass={(topGrass != null ? topGrass.name : "NULL")}; " +
                      $"Storage Fire={(storageFire != null ? storageFire.name : "NULL")}, " +
                      $"Water={(storageWater != null ? storageWater.name : "NULL")}, " +
                      $"Grass={(storageGrass != null ? storageGrass.name : "NULL")}", this);
            SpriteRenderer[] other = GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in other)
            {
                if (sr == null || sr.name != "bg_team") continue;
                Debug.Log($"[Team][BACKGROUND] {sr.name}: layer={sr.sortingLayerName}, order={sr.sortingOrder}, " +
                          $"alpha={sr.color.a:F2}, worldZ={sr.transform.position.z:F2}, sprite={(sr.sprite != null ? sr.sprite.name : "NULL")}", sr);
            }
        }
        if (ownedCountText != null) ownedCountText.text = count + "/9";
        CacheTopX();
        for (int i = 0; i < 3; i++) topIndex[i] = -1;

        if (count == 1) topIndex[1] = 0; // only center Zyra_2
        else if (count == 2) { topIndex[0] = 0; topIndex[2] = 1; }
        else for (int i = 0; i < Mathf.Min(3, count); i++) topIndex[i] = i;

        for (int i = 0; i < 3; i++)
        {
            top[i].Show(topIndex[i] >= 0 ? members[topIndex[i]] : null, topFire, topWater, topGrass, debugLogs);
            if (top[i].slotNumber != null && topIndex[i] >= 0)
                top[i].slotNumber.text = (topIndex[i] + 1).ToString();
        }
        for (int i = 0; i < 6; i++)
            lower[i].Show(i + 3 < count ? members[i + 3] : null,
                storageFire, storageWater, storageGrass, debugLogs);

        // When exactly 2 members, use the requested compact X positions.
        if (count == 2)
        {
            if (top[0].root != null) SetX(top[0].root.transform, .5f);
            if (top[2].root != null) SetX(top[2].root.transform, -.5f);
        }
        else RestoreTopX();
    }

    // Keep each coloured pane bound to the species occupying THIS visual slot.
    // Other menu scripts can toggle/reassign sprite renderers later in the frame.
    private void LateUpdate()
    {
        if (dragging || top == null || members == null || members.Count == 0) return;
        for (int i = 0; i < top.Length; i++)
        {
            int index = topIndex[i];
            if (index < 0 || index >= members.Count || top[i].root == null) continue;
            var species = ZyramonPlayerRoster.FindSpecies(members[index].speciesId);
            if (species == null) continue;
            GameObject paneRoot = top[i].panelRoot;
            SpriteRenderer actualPanel = paneRoot != null ? paneRoot.GetComponent<SpriteRenderer>() : top[i].panel;
            if (actualPanel == null) continue;
            Sprite expected = species.element == Element.Fire ? topFire :
                              species.element == Element.Water ? topWater : topGrass;
            if (actualPanel.sprite != expected || actualPanel.enabled != (expected != null))
            {
                actualPanel.sprite = expected;
                actualPanel.enabled = expected != null;
                if (debugLogs) Debug.Log($"[Team][SYNC] {top[i].root.name}: {species.displayName} -> {species.element} / {(expected != null ? expected.name : "NULL")}", this);
            }
        }
    }

    private bool cachedTopX;
    private readonly float[] initialTopX = new float[3];
    private void CacheTopX()
    {
        if (cachedTopX) return;
        for (int i = 0; i < 3; i++)
            if (top[i].root != null) initialTopX[i] = top[i].root.transform.localPosition.x;
        cachedTopX = true;
    }
    private void RestoreTopX()
    {
        CacheTopX();
        for (int i = 0; i < 3; i++)
            if (top[i].root != null) SetX(top[i].root.transform, initialTopX[i]);
    }
    private static void SetX(Transform t, float x)
    {
        Vector3 p = t.localPosition; p.x = x; t.localPosition = p;
    }

    private Camera GetCamera()
    {
        if (inputCamera != null) return inputCamera;
        if (battleCameraManager == null) return null;
        var controller = battleCameraManager.GetComponent<BattleCameraController>();
        inputCamera = controller != null ? controller.ManagedCamera : null;
        return inputCamera;
    }

    private void Update()
    {
        // Top members may swap as soon as there are two. Storage has members from four.
        if (members.Count < 2 || GetCamera() == null) return;
        if (!GetPointer(out bool down, out bool held, out bool up, out Vector2 screen)) return;
        if (down)
        {
            pointerStart = screen;
            draggedIndex = HitIndex(screen);
            pressHeld = draggedIndex >= 0;
        }
        if (held && pressHeld && draggedIndex >= 0)
        {
            if (!dragging && Vector2.Distance(screen, pointerStart) >= dragThresholdPixels)
                BeginDrag(screen);
            if (dragging) MoveDrag(screen);
        }
        if (up)
        {
            if (dragging)
            {
                int source = draggedIndex;
                int target = HitIndex(screen, source);
                // Accept top<->top, top<->storage and storage<->storage.
                bool validTarget = target >= 0 && target != source;
                CancelDrag();
                draggedIndex = -1;
                blockedClickFrame = Time.frameCount;
                if (validTarget && ZyramonPlayerRoster.Swap(source, target))
                {
                    if (debugLogs) Debug.Log($"[Team] Swapped roster indices {source} and {target}; refreshing every panel and sprite.", this);
                    Refresh();
                }
            }
            else { pressHeld = false; draggedIndex = -1; }
        }
    }

    private int HitIndex(Vector2 screen, int ignore = -1)
    {
        for (int i = 0; i < 3; i++)
            if (topIndex[i] >= 0 && topIndex[i] != ignore && Hit(top[i].root, screen)) return topIndex[i];
        for (int i = 0; i < 6; i++)
            if (i + 3 < members.Count && i + 3 != ignore && Hit(lower[i].root, screen)) return i + 3;
        return -1;
    }

    private void BeginDrag(Vector2 screen)
    {
        dragging = true;
        // The 1- and 2-member layouts use shifted visual slots.
        // Resolve by topIndex mapping, not by assumed array position.
        View sourceView = null;
        for (int i = 0; i < 3; i++)
            if (topIndex[i] == draggedIndex) { sourceView = top[i]; break; }
        if (sourceView == null && draggedIndex >= 3 && draggedIndex - 3 < lower.Length)
            sourceView = lower[draggedIndex - 3];
        if (sourceView == null || sourceView.root == null)
        {
            pressHeld = false;
            dragging = false;
            return;
        }
        draggedTransform = sourceView.root.transform;
        originalDragPosition = draggedTransform.position;
        originalDragScale = draggedTransform.localScale;
        dragOffset = originalDragPosition - ScreenAtDepth(screen, originalDragPosition);
        draggedTransform.localScale = originalDragScale * .95f;
    }
    private void MoveDrag(Vector2 screen)
    {
        if (draggedTransform != null)
            draggedTransform.position = ScreenAtDepth(screen, originalDragPosition) + dragOffset;
    }
    private void CancelDrag()
    {
        if (draggedTransform != null)
        {
            draggedTransform.position = originalDragPosition;
            draggedTransform.localScale = originalDragScale;
        }
        draggedTransform = null; dragging = false; pressHeld = false;
    }
    private Vector3 ScreenAtDepth(Vector2 screen, Vector3 worldReference)
    {
        Camera cam = GetCamera();
        float depth = Vector3.Dot(worldReference - cam.transform.position, cam.transform.forward);
        return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
    }
    private bool Hit(GameObject root, Vector2 screen)
    {
        if (root == null || !root.activeInHierarchy) return false;
        foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr.sprite == null || !sr.enabled) continue;
            Vector3 p = ScreenAtDepth(screen, sr.bounds.center);
            if (sr.bounds.Contains(p)) return true;
        }
        return false;
    }
    private static bool GetPointer(out bool down, out bool held, out bool up, out Vector2 position)
    {
        down = held = up = false; position = default;
        var touch = Touchscreen.current?.primaryTouch;
        if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
        {
            down = touch.press.wasPressedThisFrame;
            held = touch.press.isPressed;
            up = touch.press.wasReleasedThisFrame;
            position = touch.position.ReadValue(); return true;
        }
        if (Mouse.current == null) return false;
        down = Mouse.current.leftButton.wasPressedThisFrame;
        held = Mouse.current.leftButton.isPressed;
        up = Mouse.current.leftButton.wasReleasedThisFrame;
        position = Mouse.current.position.ReadValue();
        return true;
    }
}
