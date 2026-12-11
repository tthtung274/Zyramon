using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// SRP: display the capture animation. BattleWorldController owns the result and turns.
// CatchSystem remains a SIBLING of BattleSystem; never reparent during SetActive/OnDisable.
public sealed class CatchSystemController : MonoBehaviour
{
    [Header("CatchSystem children (SpriteRenderer)")]
    [SerializeField] private GameObject overlay;
    [SerializeField] private SpriteRenderer zyraballBase;
    [SerializeField] private SpriteRenderer zyraballSuccess;
    [SerializeField] private SpriteRenderer zyraballFail;

    [Header("World-space layout")]
    [SerializeField] private Vector3 battleLocalOffset = Vector3.zero;
    [SerializeField] private int overlaySortingOrder = 500;

    [Header("Animation - three clearly visible shakes")]
    [SerializeField, Min(.1f)] private float squeezeDuration = .48f;
    [SerializeField, Range(1f, 30f)] private float shakeAngle = 11f;
    [SerializeField, Min(.01f)] private float pauseBetweenShakes = .18f;
    [SerializeField, Min(.03f)] private float whiteFlashDuration = .16f;
    [SerializeField, Min(.1f)] private float resultDuration = .85f;

    private Vector3 initialWorldPosition;
    private Quaternion initialWorldRotation;
    private Vector3 initialLocalScale;
    private Quaternion initialBallRotation;
    private Vector3 initialBallScale;
    private SpriteRenderer whiteFlash;
    private bool initialized;
    private bool attached;

    private void Awake()
    {
        InitializeReferences();
        ResetVisuals();
    }

    private void InitializeReferences()
    {
        if (initialized) return;
        if (overlay == null) overlay = transform.Find("Overlay")?.gameObject;
        if (zyraballBase == null)
            zyraballBase = transform.Find("Zyraball_base")?.GetComponent<SpriteRenderer>();
        if (zyraballSuccess == null)
            zyraballSuccess = transform.Find("Zyraball_success")?.GetComponent<SpriteRenderer>();
        if (zyraballFail == null)
            zyraballFail = transform.Find("Zyraball_fail")?.GetComponent<SpriteRenderer>();

        initialWorldPosition = transform.position;
        initialWorldRotation = transform.rotation;
        initialLocalScale = transform.localScale;
        if (zyraballBase != null)
        {
            initialBallRotation = zyraballBase.transform.localRotation;
            initialBallScale = zyraballBase.transform.localScale;
        }
        initialized = true;
    }

    private void ConfigureSorting()
    {
        SortingGroup group = GetComponent<SortingGroup>();
        if (group == null) group = gameObject.AddComponent<SortingGroup>();
        if (zyraballBase != null)
            group.sortingLayerID = zyraballBase.sortingLayerID;
        group.sortingOrder = overlaySortingOrder;

        // Overlay is below the balls even if the original Inspector sorting
        // order accidentally places it on top (the usual reason Base is invisible).
        int ballOrder = 10;
        if (overlay != null)
        {
            foreach (SpriteRenderer sr in overlay.GetComponentsInChildren<SpriteRenderer>(true))
                sr.sortingOrder = 0;
        }
        if (zyraballBase != null) zyraballBase.sortingOrder = ballOrder;
        if (zyraballSuccess != null) zyraballSuccess.sortingOrder = ballOrder;
        if (zyraballFail != null) zyraballFail.sortingOrder = ballOrder;
        if (whiteFlash != null) whiteFlash.sortingOrder = ballOrder + 1;
    }

    // Called by BattleWorldController while entering a battle.
    // NO SetParent: transform changes are safe even if BattleSystem is deactivated.
    public void AttachToBattle(Transform battleRoot)
    {
        InitializeReferences();
        if (battleRoot == null) return;
        if (!attached)
        {
            initialWorldPosition = transform.position;
            initialWorldRotation = transform.rotation;
            initialLocalScale = transform.localScale;
        }
        transform.position = battleRoot.TransformPoint(battleLocalOffset);
        transform.rotation = battleRoot.rotation;
        // Keep the sprite sizes authored in the Unity editor.
        transform.localScale = initialLocalScale;
        attached = true;
        ConfigureSorting();
        ResetVisuals();
        gameObject.SetActive(false);
    }

    public void DetachFromBattle()
    {
        // Never change the parent while the BattleSystem is being disabled.
        if (!initialized) return;
        ResetVisuals();
        gameObject.SetActive(false);
        if (!attached) return;
        transform.position = initialWorldPosition;
        transform.rotation = initialWorldRotation;
        transform.localScale = initialLocalScale;
        attached = false;
    }

    public IEnumerator Play(bool caught)
    {
        InitializeReferences();
        ConfigureSorting();
        ResetVisuals();
        gameObject.SetActive(true);

        if (zyraballBase == null || zyraballBase.sprite == null)
        {
            Debug.LogError("[CatchSystem] Missing Zyraball_base SpriteRenderer or sprite.", this);
            yield return new WaitForSecondsRealtime(resultDuration);
            gameObject.SetActive(false);
            yield break;
        }

        // Base must be the ONLY ball displayed until ALL 3 shakes end.
        zyraballBase.gameObject.SetActive(true);
        zyraballBase.enabled = true;
        if (zyraballSuccess != null) zyraballSuccess.gameObject.SetActive(false);
        if (zyraballFail != null) zyraballFail.gameObject.SetActive(false);

        for (int shake = 0; shake < 3; shake++)
        {
            float elapsed = 0f;
            while (elapsed < squeezeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / squeezeDuration);
                float wave = Mathf.Sin(t * Mathf.PI * 2f);
                zyraballBase.transform.localRotation = initialBallRotation *
                    Quaternion.Euler(0f, 0f, wave * shakeAngle);
                float squeeze = 1f - .12f * Mathf.Abs(wave);
                zyraballBase.transform.localScale = new Vector3(
                    initialBallScale.x * (2f - squeeze),
                    initialBallScale.y * squeeze,
                    initialBallScale.z);
                yield return null;
            }
            zyraballBase.transform.localRotation = initialBallRotation;
            zyraballBase.transform.localScale = initialBallScale;
            yield return new WaitForSecondsRealtime(pauseBetweenShakes);
        }

        if (caught)
        {
            ShowWhiteFlash();
            yield return new WaitForSecondsRealtime(whiteFlashDuration);
            if (whiteFlash != null) whiteFlash.gameObject.SetActive(false);
        }
        zyraballBase.gameObject.SetActive(false);
        if (zyraballSuccess != null)
        {
            zyraballSuccess.gameObject.SetActive(caught);
            zyraballSuccess.enabled = true;
        }
        if (zyraballFail != null)
        {
            zyraballFail.gameObject.SetActive(!caught);
            zyraballFail.enabled = true;
        }
        yield return new WaitForSecondsRealtime(resultDuration);
        ResetVisuals();
        gameObject.SetActive(false);
    }

    private void ShowWhiteFlash()
    {
        if (zyraballBase == null) return;
        if (whiteFlash == null)
        {
            GameObject obj = new GameObject("WhiteFlash_Runtime");
            obj.transform.SetParent(transform, false);
            whiteFlash = obj.AddComponent<SpriteRenderer>();
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            whiteFlash.sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1),
                new Vector2(.5f, .5f), 1f);
            whiteFlash.sortingLayerID = zyraballBase.sortingLayerID;
        }
        whiteFlash.sortingOrder = zyraballBase.sortingOrder + 1;
        whiteFlash.transform.position = zyraballBase.bounds.center;
        Vector3 size = zyraballBase.bounds.size;
        whiteFlash.transform.localScale = new Vector3(
            size.x / Mathf.Max(.0001f, Mathf.Abs(transform.lossyScale.x)),
            size.y / Mathf.Max(.0001f, Mathf.Abs(transform.lossyScale.y)), 1f);
        whiteFlash.gameObject.SetActive(true);
    }

    public void ResetVisuals()
    {
        InitializeReferences();
        if (overlay != null) overlay.SetActive(true);
        if (zyraballBase != null)
        {
            zyraballBase.transform.localRotation = initialBallRotation;
            zyraballBase.transform.localScale = initialBallScale;
            zyraballBase.enabled = true;
            zyraballBase.gameObject.SetActive(true);
        }
        if (zyraballSuccess != null) zyraballSuccess.gameObject.SetActive(false);
        if (zyraballFail != null) zyraballFail.gameObject.SetActive(false);
        if (whiteFlash != null) whiteFlash.gameObject.SetActive(false);
    }
}
