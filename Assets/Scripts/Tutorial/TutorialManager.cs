
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    // STATE MACHINE:
    // Dialogue -> Battle -> Map.

    private enum TutorialState
    {
        Dialogue,
        Battle,
        Finished
    }

    [Header("Dialogue UI")]
    [SerializeField] private GameObject tutorialRoot;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Button nextButton;

    [Header("Battle")]
    [SerializeField] private BattleCameraController battleCamera;
    [SerializeField] private BattleWorldController battleController;

    [Header("Typewriter")]
    [SerializeField, Range(0.005f, 0.1f)]
    private float characterDelay = 0.035f;

    private readonly string[] dialogues =
    {
        "Welcome to Zyramon!",
        "Do you want to become a professional trainer?",
        "Let's put your skills to the test!"
    };

    private TutorialState state;
    private int dialogueIndex;
    private bool isTyping;
    private Coroutine typingCoroutine;

    public static bool IsTutorialActive { get; private set; }

    private void Awake()
    {
        // OBSERVER PATTERN:
        // Tutorial lắng nghe sự kiện UI và Battle.
        nextButton.onClick.AddListener(OnNextClicked);

        battleController.BattleEscaped += OnBattleEscaped;
        battleController.TutorialBattleCompleted +=
            OnBattleCompleted;
    }

    private void Start()
    {
        if (TutorialProgressStore.IsIntroductionCompleted())
        {
            CloseTutorial();
            return;
        }

        StartIntroduction();
    }

    private void StartIntroduction()
    {
        state = TutorialState.Dialogue;
        IsTutorialActive = true;

        tutorialRoot.SetActive(true);
        dialoguePanel.SetActive(true);

        dialogueIndex = 0;
        StartDialogue();
    }

    private void StartDialogue()
    {
        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);

        typingCoroutine = StartCoroutine(
            TypeDialogue(dialogues[dialogueIndex])
        );
    }

    private IEnumerator TypeDialogue(string message)
    {
        isTyping = true;

        dialogueText.text = message;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();

        int count = dialogueText.textInfo.characterCount;

        for (int i = 1; i <= count; i++)
        {
            dialogueText.maxVisibleCharacters = i;

            yield return new WaitForSecondsRealtime(
                characterDelay
            );
        }

        isTyping = false;
        typingCoroutine = null;
    }

    private void OnNextClicked()
    {
        if (state != TutorialState.Dialogue)
            return;

        if (isTyping)
        {
            if (typingCoroutine != null)
                StopCoroutine(typingCoroutine);

            typingCoroutine = null;
            dialogueText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
            return;
        }

        if (dialogueIndex < dialogues.Length - 1)
        {
            dialogueIndex++;
            StartDialogue();
            return;
        }

        EnterTutorialBattle();
    }

    private void EnterTutorialBattle()
    {
        state = TutorialState.Battle;

        // Ẩn toàn bộ UI hội thoại.
        tutorialRoot.SetActive(false);

        // Vẫn khóa thao tác map.
        IsTutorialActive = true;

        // Chuyển Camera về 0,0 và hiển thị Battle.
        battleCamera.EnterBattle();

        // Chưa lưu Introduction ở đây.
    }

    private void OnBattleEscaped()
    {
        if (state != TutorialState.Battle)
            return;

        // Escape chỉ thoát trận và quay lại map.
        // Không tính là hoàn thành Introduction.
        battleCamera.ExitBattle();
        CloseTutorial();
    }

    private void OnBattleCompleted()
    {
        if (state != TutorialState.Battle)
            return;

        // Chỉ lưu khi trận hướng dẫn hoàn thành.
        TutorialProgressStore.CompleteIntroduction();

        battleCamera.ExitBattle();
        CloseTutorial();
    }

    private void CloseTutorial()
    {
        state = TutorialState.Finished;
        IsTutorialActive = false;

        if (tutorialRoot != null)
            tutorialRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        nextButton.onClick.RemoveListener(OnNextClicked);

        if (battleController != null)
        {
            battleController.BattleEscaped -= OnBattleEscaped;
            battleController.TutorialBattleCompleted -=
                OnBattleCompleted;
        }

        IsTutorialActive = false;
    }
}
