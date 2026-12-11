using UnityEngine;

// Attach this component to the EXISTING TutorialRoot.
// When the old 3-line introduction finishes, TutorialManager normally
// deactivates TutorialRoot; this sends an explicit completion signal.
public sealed class TutorialIntroCompletionSignal : MonoBehaviour
{
    [Header("Existing BattleSystem (GameObject)")]
    [SerializeField] private GameObject battleSystem;

    private bool wasVisible;
    private bool sent;

    private void OnEnable()
    {
        wasVisible = true;
    }

    private void OnDisable()
    {
        if (!wasVisible || sent) return;
        sent = true;
        if (battleSystem == null)
        {
            Debug.LogError("[Zyramon Tutorial] Intro signal: BattleSystem reference missing.", this);
            return;
        }
        var battle = battleSystem.GetComponent<BattleWorldController>();
        if (battle == null)
        {
            Debug.LogError("[Zyramon Tutorial] Intro signal: BattleWorldController not found.", this);
            return;
        }
        Debug.Log("[Zyramon Tutorial] TutorialRoot closed -> sending intro-finished signal.", this);
        battle.MarkOpeningDialogueFinished();
    }
}
