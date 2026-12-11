using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// SRP: world-space EXP presentation only. EXP calculations and saving belong to ZyramonExperience.
// Only shows living, damaging-hit participants who earned EXP and are not already maxed.
public sealed class LevelUpSystem : MonoBehaviour
{
    [Header("LevelUpSystem children")]
    [SerializeField] private SpriteRenderer zyramon;
    [SerializeField] private SpriteRenderer xpBackground;
    [SerializeField] private SpriteRenderer xpFill;
    [SerializeField] private GameObject badgeLevelup;
    [SerializeField] private TMP_Text txtLevel;

    [Header("Character drawing (above battle background)")]
    [SerializeField] private int characterSortingOrder = 100;

    [Header("Manual Next - SpriteRenderer")]
    [SerializeField] private SpriteRenderer btnNext;
    [SerializeField, Min(0f)] private float maxClickMovementPixels = 20f;

    [Header("Animation")]
    [SerializeField, Min(.02f)] private float expPerSecond = 100f;
    [SerializeField, Min(.05f)] private float minimumExpAnimationSeconds = 1f;
    [SerializeField, Min(0f)] private float badgeDuration = .55f;
    [SerializeField, Min(0f)] private float betweenZyramon = .8f;
    [SerializeField, Min(0f)] private float finishDelay = .6f;

    private Coroutine routine;
    private Action onNextClicked;
    private bool readyForNext;
    private bool pointerDown;
    private Vector2 pointerStart;
    private Vector3 fillScale;
    private Vector3 fillPosition;
    private Camera inputCamera;

    private void Awake()
    {
        if (zyramon == null) zyramon = FindSprite("Zyramon");
        if (xpBackground == null) xpBackground = FindSprite("XP_Bar/Background");
        if (xpFill == null) xpFill = FindSprite("XP_Bar/Fill");
        if (badgeLevelup == null) badgeLevelup = transform.Find("Badge_levelup")?.gameObject;
        if (txtLevel == null) txtLevel = transform.Find("Txt_Level")?.GetComponent<TMP_Text>();
        if (btnNext == null) btnNext = FindSprite("Btn_next");
        if (xpFill != null)
        {
            fillScale = xpFill.transform.localScale;
            fillPosition = xpFill.transform.localPosition;
        }
        inputCamera = Camera.main;
        ResetControls();
    }

    private SpriteRenderer FindSprite(string path)
    {
        return transform.Find(path)?.GetComponent<SpriteRenderer>();
    }

    private void ResetControls()
    {
        readyForNext = false;
        pointerDown = false;
        if (btnNext != null) btnNext.gameObject.SetActive(false);
        if (badgeLevelup != null) badgeLevelup.SetActive(false);
    }

    // Called by BattleWorldController when the Win Next button is pressed.
    public void Play(OwnedBattleUnit[] team, Action finished)
    {
        if (routine != null) StopCoroutine(routine);
        onNextClicked = finished;
        ResetControls();
        routine = StartCoroutine(Animate(team));
    }

    private IEnumerator Animate(OwnedBattleUnit[] team)
    {
        int displayedCount = 0;
        if (team != null)
        {
            foreach (OwnedBattleUnit owner in team)
            {
                // BattleWorldController awards PendingExp only to actual damage-hit
                // participants; fainted members are excluded from the presentation.
                // A Lv10 member with 1135 EXP is already capped and is not displayed.
                if (owner == null || owner.Fainted || owner.PendingExp <= 0 ||
                    owner.TotalExp >= ZyramonExperience.TotalForLevel(10))
                    continue;
                displayedCount++;

                if (zyramon != null)
                {
                    // Front = enemySprite in ZyramonSpeciesData. playerSprite is Back.
                    zyramon.sprite = owner.Species.enemySprite;
                    zyramon.enabled = zyramon.sprite != null;
                    // Use the XP bar's sorting layer (known to render in this overlay)
                    // and draw the Front over the underlying battle arena.
                    if (xpBackground != null)
                        zyramon.sortingLayerID = xpBackground.sortingLayerID;
                    zyramon.sortingOrder = Mathf.Max(
                        characterSortingOrder,
                        xpBackground != null ? xpBackground.sortingOrder + 1 : characterSortingOrder);
                    if (zyramon.sprite == null)
                        Debug.LogWarning($"[Zyramon LevelUp] Front (enemySprite) is missing on {owner.Species.name}.", this);
                    else
                        Debug.Log($"[Zyramon LevelUp] Front={zyramon.sprite.name}, enabled={zyramon.enabled}, active={zyramon.gameObject.activeInHierarchy}, sortingLayer={zyramon.sortingLayerName}, order={zyramon.sortingOrder}, worldPos={zyramon.transform.position}", this);
                }
                if (badgeLevelup != null) badgeLevelup.SetActive(false);

                int initialLevel = owner.Unit.Level;
                int initialExp = Mathf.Clamp(owner.TotalExp, 0, 1135);
                int gainedExp = Mathf.Max(0, owner.PendingExp);
                int targetExp = Mathf.Min(1135, initialExp + gainedExp);

                // IMPORTANT: set the labels/XP fill for EACH member before beginning any animation.
                // This prevents stale Lv10/full bar from a previous use of the LevelUpSystem.
                DrawProgress(initialExp, initialLevel);
                Debug.Log($"[Zyramon LevelUp] {owner.Species.displayName}: " +
                          $"Encounter/Combat Lv={initialLevel}, saved EXP={initialExp}, " +
                          $"pending EXP=+{gainedExp}, target EXP={targetExp}", this);

                // Diagnose ownership ID or progression inconsistencies without silently changing save data.
                int levelFromExp = ZyramonExperience.LevelFromTotal(initialExp);
                if (levelFromExp != initialLevel)
                    Debug.LogWarning($"[Zyramon LevelUp] Level mismatch for {owner.Species.displayName}: " +
                                     $"Battle Lv{initialLevel} but EXP corresponds to Lv{levelFromExp}. " +
                                     "Check ownershipId and ZyramonExperience.LoadTotal().", this);

                if (targetExp > initialExp)
                    yield return AnimateExp(initialExp, targetExp);
                // No animation for a member without newly earned EXP.
                // Such a member is filtered out above.

                // Commit ONLY after the member's animation completes; retains excess EXP and HP ratio.
                if (owner.PendingExp > 0) owner.Commit();
                DrawProgress(owner.TotalExp, owner.Unit.Level);

                if (targetExp > initialExp && betweenZyramon > 0f)
                    yield return new WaitForSecondsRealtime(betweenZyramon);
            }

            // Preserve previous behavior for any pending EXP not handled above.
            foreach (OwnedBattleUnit owner in team)
                if (owner != null && !owner.Fainted && owner.PendingExp > 0) owner.Commit();
        }

        if (displayedCount == 0)
        {
            if (zyramon != null) zyramon.enabled = false;
            if (txtLevel != null) txtLevel.text = "";
            DrawFill(0f);
            Debug.Log("[Zyramon LevelUp] No eligible EXP recipients (alive, participated, positive EXP, below Lv10); skipping LevelUp overlay.", this);
            routine = null;
            // Advance to the Map / starter flow without a blank EXP screen.
            // Defer one frame so the caller can finish the Win-to-LevelUp transition.
            yield return null;
            Action completed = onNextClicked;
            onNextClicked = null;
            completed?.Invoke();
            yield break;
        }

        if (finishDelay > 0f) yield return new WaitForSecondsRealtime(finishDelay);
        routine = null;
        readyForNext = true;
        if (btnNext != null) btnNext.gameObject.SetActive(true);
        else Debug.LogWarning("[Zyramon LevelUp] Btn_next is not assigned.", this);
    }

    // Cross each level threshold separately, showing a full bar before resetting for surplus EXP.
    private IEnumerator AnimateExp(int beginning, int target)
    {
        int current = beginning;
        while (current < target)
        {
            int level = ZyramonExperience.LevelFromTotal(current);
            int nextThreshold = level >= 10
                ? 1135
                : ZyramonExperience.TotalForLevel(level + 1);
            int segmentTarget = Mathf.Min(target, nextThreshold);
            if (segmentTarget <= current) break;

            int segmentStart = current;
            int delta = segmentTarget - segmentStart;
            float duration = Mathf.Max(minimumExpAnimationSeconds,
                                       delta / Mathf.Max(.02f, expPerSecond));
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                int shown = Mathf.FloorToInt(Mathf.Lerp(segmentStart, segmentTarget, progress));
                // Until the threshold is actually crossed, keep the old level label and its bar.
                DrawProgress(shown, level, segmentTarget == nextThreshold && shown >= nextThreshold);
                yield return null;
            }

            current = segmentTarget;
            if (current == nextThreshold && level < 10)
            {
                // A threshold was reached: show the full OLD-level bar and level-up badge.
                DrawProgressAtLevel(1f, level);
                if (badgeLevelup != null) badgeLevelup.SetActive(true);
                if (badgeDuration > 0f) yield return new WaitForSecondsRealtime(badgeDuration);
                if (badgeLevelup != null) badgeLevelup.SetActive(false);

                // Start the new level from zero progress, then animate any surplus EXP.
                DrawProgress(current, level + 1);
            }
            else
            {
                DrawProgress(current, ZyramonExperience.LevelFromTotal(current));
            }
        }
    }

    private void DrawProgress(int total, int level, bool reachedThreshold = false)
    {
        if (txtLevel != null) txtLevel.text = "Lv" + level;
        int start = ZyramonExperience.TotalForLevel(level);
        int end = ZyramonExperience.TotalForLevel(Mathf.Min(10, level + 1));
        float ratio = level >= 10 ? 1f : (float)(total - start) / Mathf.Max(1, end - start);
        if (reachedThreshold) ratio = 1f;
        DrawFill(Mathf.Clamp01(ratio));
    }

    private void DrawProgressAtLevel(float ratio, int level)
    {
        if (txtLevel != null) txtLevel.text = "Lv" + level;
        DrawFill(ratio);
    }

    private void DrawFill(float ratio)
    {
        if (xpFill == null) return;
        ratio = Mathf.Clamp01(ratio);
        xpFill.transform.localScale = new Vector3(fillScale.x * ratio, fillScale.y, fillScale.z);
        // Anchor the LEFT edge of the rendered Sprite regardless of its pivot.
        // For a center-pivot Sprite bounds.min.x < 0; for left-pivot it is ~0.
        // The previous fixed width/2 correction incorrectly shifted left-pivot
        // sprites, making XP appear to grow from the middle of the bar.
        float leftOffset = xpFill.sprite == null ? 0f :
            xpFill.sprite.bounds.min.x * fillScale.x * (1f - ratio);
        xpFill.transform.localPosition = fillPosition + Vector3.right * leftOffset;
    }

    private void Update()
    {
        if (!readyForNext || btnNext == null) return;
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
        bool clicked = pointerDown &&
                       Vector2.Distance(pointerStart, pos) <= maxClickMovementPixels &&
                       HitSprite(btnNext, pos);
        pointerDown = false;
        if (!clicked) return;
        readyForNext = false;
        btnNext.gameObject.SetActive(false);
        Action callback = onNextClicked;
        onNextClicked = null;
        callback?.Invoke();
    }

    private bool HitSprite(SpriteRenderer sprite, Vector2 screenPosition)
    {
        if (sprite == null || sprite.sprite == null || !sprite.enabled || !sprite.gameObject.activeInHierarchy)
            return false;
        if (inputCamera == null) inputCamera = Camera.main;
        if (inputCamera == null) return false;
        float distance = Vector3.Dot(sprite.bounds.center - inputCamera.transform.position,
                                     inputCamera.transform.forward);
        if (distance <= 0f) return false;
        Vector3 world = inputCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, distance));
        Bounds b = sprite.bounds;
        return world.x >= b.min.x && world.x <= b.max.x && world.y >= b.min.y && world.y <= b.max.y;
    }

    private void OnDisable()
    {
        if (routine != null) { StopCoroutine(routine); routine = null; }
        onNextClicked = null;
        ResetControls();
    }
}
