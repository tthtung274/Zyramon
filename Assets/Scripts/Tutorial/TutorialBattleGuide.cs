using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tutorial only controls step progression and which battle inputs are allowed.
// The existing TutorialCanvas is reused; no second Canvas is necessary.
public sealed class TutorialBattleGuide : MonoBehaviour
{
    public enum GuidedAction { Ability, More, Party, Back, Escape, Catch }

    private enum Step
    {
        Inactive, AbilityIntroduction, AbilityTarget, WaitFirstRound,
        MoreIntroduction, MoreTarget, ElementExplanation, PartyTarget,
        FightUntilCatch, CatchExplanation, CatchTarget,
        CatchThresholdWarning, VictoryExplanation, WaitingLevelUp,
        ChoosingStarter, Completed
    }

    [Header("Existing TutorialCanvas (do NOT assign TutorialRoot)")]
    [SerializeField] private GameObject tutorialCanvas;
    [Header("GuideDialoguePanel - separate from old DialoguePanel")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Button nextButton;
    [Header("Hand pointers (Sprite GameObjects)")]
    [SerializeField] private GameObject hand1Abilities;
    [SerializeField] private GameObject hand2More;
    [SerializeField] private GameObject hand3Party;
    [SerializeField] private GameObject hand4Catch;
    [Header("Starter selection")]
    [SerializeField] private ChooseZyramonController chooseZyramon;

    private Step step = Step.Inactive;
    private Action winNextContinuation;
    private Action tutorialFinished;
    private Coroutine chooserRoutine;
    // Assigned by BattleWorldController; no extra Inspector reference required.
    private BattleWorldController battleController;

    public void BindBattle(BattleWorldController controller)
    {
        battleController = controller;
    }

    // Prevents all Battle clicks while narration with Next is visible.
    public bool BlocksBattleInput => IsNarrationStep();
    public bool IsTutorialActive => step != Step.Inactive && step != Step.Completed;

    private void Awake()
    {
        if (tutorialCanvas == null && dialoguePanel != null)
        {
            Canvas canvas = dialoguePanel.GetComponentInParent<Canvas>(true);
            if (canvas != null) tutorialCanvas = canvas.gameObject;
        }
        if (nextButton != null) nextButton.onClick.AddListener(OnNextClicked);
        HideAll();
    }

    private void OnDestroy()
    {
        if (nextButton != null) nextButton.onClick.RemoveListener(OnNextClicked);
    }

    private bool IsNarrationStep()
    {
        switch (step)
        {
            case Step.AbilityIntroduction:
            case Step.MoreIntroduction:
            case Step.ElementExplanation:
            case Step.CatchExplanation:
            case Step.CatchThresholdWarning:
            case Step.VictoryExplanation:
                return true;
            default: return false;
        }
    }

    // Called BEFORE any click is processed by the Battle controller.
    // Only the pointed target is interactive during guided steps.
    public bool AllowsAction(GuidedAction action)
    {
        switch (step)
        {
            case Step.AbilityTarget: return action == GuidedAction.Ability;
            case Step.MoreTarget: return action == GuidedAction.More;
            case Step.PartyTarget: return action == GuidedAction.Party;
            case Step.CatchTarget: return action == GuidedAction.Catch;
            case Step.FightUntilCatch:
                return action == GuidedAction.Ability || action == GuidedAction.Catch ||
                       action == GuidedAction.More || action == GuidedAction.Party ||
                       action == GuidedAction.Back;
            case Step.Inactive:
            case Step.Completed: return true;
            default: return false;
        }
    }

    public void BeginTutorialBattle()
    {
        Debug.Log($"[Zyramon Tutorial] BeginTutorialBattle | guideActive={gameObject.activeInHierarchy} | panel={(dialoguePanel == null ? "NULL" : dialoguePanel.name)} | text={(dialogueText == null ? "NULL" : dialogueText.name)} | next={(nextButton == null ? "NULL" : nextButton.name)}", this);
        winNextContinuation = null;
        step = Step.AbilityIntroduction;
        ShowNarration("Choose an ability to attack!");
    }

    public void CancelTutorial()
    {
        step = Step.Inactive;
        winNextContinuation = null;
        if (chooserRoutine != null) StopCoroutine(chooserRoutine);
        chooserRoutine = null;
        HideAll();
    }

    public void OnAbilityChosen()
    {
        if (step != Step.AbilityTarget) return;
        step = Step.WaitFirstRound;
        HideAll();
    }

    public void OnPlayerReady(float enemyHpRatio)
    {
        if (step == Step.WaitFirstRound)
        {
            step = Step.MoreIntroduction;
            ShowNarration("Choose a Zyramon that has an advantage over your opponent.");
        }
        else if (step == Step.FightUntilCatch && enemyHpRatio < .6f)
        {
            step = Step.CatchExplanation;
            ShowNarration("The enemy is weakened. Try catching it for your team!");
        }
    }

    public void OnMoreOpened()
    {
        if (step != Step.MoreTarget) return;
        step = Step.ElementExplanation;
        ShowNarration("Fire beats Grass. Grass beats Water. Water beats Fire.");
    }

    public void OnPartySelected(float enemyHpRatio)
    {
        if (step != Step.PartyTarget) return;
        step = Step.FightUntilCatch;
        HideAll();
        if (enemyHpRatio < .6f) OnPlayerReady(enemyHpRatio);
    }

    public void OnCatchThrown()
    {
        if (step == Step.CatchTarget) HideAll();
    }

    public void OnCatchCaught() => HideAll();

    public void OnCatchFailed(bool enemyAtOrAbove60Percent)
    {
        if (enemyAtOrAbove60Percent)
        {
            step = Step.CatchThresholdWarning;
            ShowNarration("Enemy HP must be BELOW 60% to catch it. Catch chance depends on Level and remaining HP.");
        }
        else
        {
            // Failed catch below threshold: player may continue to attack or try again.
            step = Step.FightUntilCatch;
            HideAll();
        }
    }

    public bool InterceptWinNext(Action continueToLevelUp)
    {
        if (!IsTutorialActive) return false;
        if (step == Step.VictoryExplanation || step == Step.WaitingLevelUp) return true;
        winNextContinuation = continueToLevelUp;
        step = Step.VictoryExplanation;
        ShowNarration("After a battle, your Zyramon can gain EXP and level up!");
        return true;
    }

    private void OnNextClicked()
    {
        if (!IsNarrationStep()) return;
        switch (step)
        {
            case Step.AbilityIntroduction:
                step = Step.AbilityTarget;
                ShowHand(hand1Abilities);
                break;
            case Step.MoreIntroduction:
                step = Step.MoreTarget;
                ShowHand(hand2More);
                break;
            case Step.ElementExplanation:
                step = Step.PartyTarget;
                ShowHand(hand3Party);
                break;
            case Step.CatchExplanation:
                // The Catch button lives inside MoreMenu. Open that menu first,
                // then show Hand4 and restrict interaction to Catch only.
                if (battleController == null || !battleController.OpenCatchMenuForTutorial())
                {
                    Debug.LogWarning("Tutorial: cannot open the Catch menu. Check Enemy roster, turn, and Catch button.", this);
                    return;
                }
                step = Step.CatchTarget;
                ShowHand(hand4Catch);
                break;
            case Step.CatchThresholdWarning:
                // An early catch must not trap the player in a Catch-only loop.
                step = Step.FightUntilCatch;
                HideAll();
                break;
            case Step.VictoryExplanation:
                step = Step.WaitingLevelUp;
                HideAll();
                Action resume = winNextContinuation;
                winNextContinuation = null;
                resume?.Invoke();
                break;
        }
    }

    public void ShowStarterAfterMap(Action onFinished)
    {
        tutorialFinished = onFinished;
        step = Step.ChoosingStarter;
        HideAll();
        if (chooserRoutine != null) StopCoroutine(chooserRoutine);
        chooserRoutine = StartCoroutine(ShowChooserAfterCameraRestored());
    }

    private IEnumerator ShowChooserAfterCameraRestored()
    {
        yield return null;
        if (chooseZyramon == null)
        {
            Debug.LogError("Assign ChooseZyramonController before completing Tutorial.", this);
            yield break;
        }
        chooseZyramon.Show(OnStarterChosen);
        chooserRoutine = null;
    }

    private void OnStarterChosen()
    {
        step = Step.Completed;
        HideAll();
        Action callback = tutorialFinished;
        tutorialFinished = null;
        callback?.Invoke();
    }

    private void ShowNarration(string message)
    {
        HideAll();
        // The intro TutorialManager may have disabled the entire old Canvas.
        if (tutorialCanvas != null) tutorialCanvas.SetActive(true);
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        if (dialogueText != null) dialogueText.text = message;
        if (nextButton != null) nextButton.gameObject.SetActive(true);

        Debug.Log($"[Zyramon Tutorial] ShowNarration='{message}' | canvas={(tutorialCanvas == null ? "NULL" : tutorialCanvas.activeInHierarchy.ToString())} | panel={(dialoguePanel == null ? "NULL" : dialoguePanel.activeInHierarchy.ToString())} | text={(dialogueText == null ? "NULL" : dialogueText.gameObject.activeInHierarchy.ToString())} | next={(nextButton == null ? "NULL" : nextButton.gameObject.activeInHierarchy.ToString())}", this);
        if (dialoguePanel == null || dialogueText == null || nextButton == null)
            Debug.LogError("[Zyramon Tutorial] Missing GuideDialoguePanel / DialogueText / Btn_next Inspector reference.", this);
    }

    private void ShowHand(GameObject pointer)
    {
        HideAll(); // Narration must disappear BEFORE the hand shows.
        if (pointer != null) pointer.SetActive(true);
    }

    private void HideAll()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (hand1Abilities != null) hand1Abilities.SetActive(false);
        if (hand2More != null) hand2More.SetActive(false);
        if (hand3Party != null) hand3Party.SetActive(false);
        if (hand4Catch != null) hand4Catch.SetActive(false);
    }
}
