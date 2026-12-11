
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleUIController : MonoBehaviour
{
    // SOLID - SRP:
    // Chỉ quản lý giao diện và chuyển thao tác người chơi
    // thành sự kiện, không tính toán luật chiến đấu.

    // OBSERVER PATTERN:
    // Logic trận đấu có thể đăng ký những sự kiện này.
    public event Action<int> AbilitySelected;
    public event Action<int> MonsterSelected;
    public event Action CatchRequested;
    public event Action EscapeRequested;
    public event Action TutorialBattleCompleted;

    [Header("Battle Data")]
    [SerializeField] private ZyramonBattleData enemy;
    [SerializeField] private ZyramonBattleData player;

    [SerializeField]
    private ZyramonBattleData[] party =
        new ZyramonBattleData[3];

    [Header("Battle Sprites")]
    [SerializeField] private Image enemyImage;
    [SerializeField] private Image playerImage;

    [Header("Stat Panels")]
    [SerializeField] private ZyramonStatsView enemyStats;
    [SerializeField] private ZyramonStatsView playerStats;

    [Header("Turn Indicator")]
    [SerializeField] private Image turnRing;
    [SerializeField] private TMP_Text turnText;

    [Header("Ability Slots (Max 3)")]
    [SerializeField]
    private Button[] abilityButtons =
        new Button[3];

    [SerializeField]
    private Image[] abilityIcons =
        new Image[3];

    [SerializeField]
    private TMP_Text[] abilityNames =
        new TMP_Text[3];

    [Header("More Menu")]
    [SerializeField] private Button moreButton;
    [SerializeField] private GameObject moreMenu;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button catchButton;
    [SerializeField] private Button escapeButton;

    [Header("Party Slots (Max 3)")]
    [SerializeField]
    private ZyramonStatsView[] partyViews =
        new ZyramonStatsView[3];

    [SerializeField]
    private Button[] partyButtons =
        new Button[3];

    private bool isPlayerTurn = true;
    private int turnNumber = 1;

    private void Awake()
    {
        // OBSERVER PATTERN:
        // Mỗi Button thông báo đến controller khi được nhấn.

        moreButton.onClick.AddListener(OpenMore);
        closeButton.onClick.AddListener(CloseMore);

        catchButton.onClick.AddListener(OnCatchClicked);
        escapeButton.onClick.AddListener(OnEscapeClicked);

        for (int i = 0; i < abilityButtons.Length && i < 3; i++)
        {
            if (abilityButtons[i] == null)
                continue;

            int index = i;
            abilityButtons[i].onClick.AddListener(
                () => OnAbilityClicked(index)
            );
        }

        for (int i = 0; i < partyButtons.Length && i < 3; i++)
        {
            if (partyButtons[i] == null)
                continue;

            int index = i;
            partyButtons[i].onClick.AddListener(
                () => OnPartyClicked(index)
            );
        }
    }

    private void OnEnable()
    {
        RefreshBattle();
        CloseMore();
    }

    public void RefreshBattle()
    {
        // OOP - Abstraction:
        // Controller yêu cầu View hiển thị dữ liệu.
        // View tự quyết định cách hiển thị Sprite, Text, HP.

        enemyStats.Bind(enemy);
        playerStats.Bind(player);

        enemyImage.sprite = enemy?.battleSprite;
        playerImage.sprite = player?.battleSprite;

        enemyImage.enabled = enemy?.battleSprite != null;
        playerImage.enabled = player?.battleSprite != null;

        RefreshAbilities();
        RefreshParty();
        RefreshTurn();
    }

    private void RefreshAbilities()
    {
        for (int i = 0; i < abilityButtons.Length && i < 3; i++)
        {
            AbilityData ability = null;

            if (player != null &&
                player.abilities != null &&
                i < player.abilities.Length)
            {
                ability = player.abilities[i];
            }

            bool available = ability != null &&
                !string.IsNullOrWhiteSpace(ability.abilityName);

            abilityButtons[i].gameObject.SetActive(available);

            if (!available)
                continue;

            abilityNames[i].text = ability.abilityName;
            abilityIcons[i].sprite = ability.icon;
            abilityIcons[i].enabled = ability.icon != null;

            abilityButtons[i].interactable = isPlayerTurn;
        }
    }

    private void RefreshParty()
    {
        for (int i = 0; i < partyViews.Length && i < 3; i++)
        {
            ZyramonBattleData member =
                party != null && i < party.Length
                    ? party[i]
                    : null;

            partyViews[i].Bind(member);

            if (i < partyButtons.Length &&
                partyButtons[i] != null)
            {
                partyButtons[i].interactable =
                    member != null && member.currentHP > 0;
            }
        }
    }

    public void SetTurn(bool playerTurn, int number)
    {
        // STATE:
        // Lượt đi sẽ do BattleManager quyết định sau này.

        isPlayerTurn = playerTurn;
        turnNumber = Mathf.Max(1, number);

        RefreshTurn();
        RefreshAbilities();
    }

    private void RefreshTurn()
    {
        if (turnText != null)
        {
            turnText.text = isPlayerTurn
                ? $"YOUR TURN {turnNumber}"
                : $"ENEMY TURN {turnNumber}";
        }

        if (turnRing != null)
        {
            // Tạm thời thể hiện lượt bằng màu.
            turnRing.color = isPlayerTurn
                ? new Color(0.5f, 0.9f, 0.4f)
                : new Color(1f, 0.5f, 0.3f);
        }
    }

    private void OnAbilityClicked(int index)
    {
        if (!isPlayerTurn)
            return;

        // Observer Pattern:
        // Thông báo cho hệ thống Battle Logic.
        AbilitySelected?.Invoke(index);
    }

    private void OnPartyClicked(int index)
    {
        CloseMore();
        MonsterSelected?.Invoke(index);
    }

    private void OnCatchClicked()
    {
        CloseMore();
        CatchRequested?.Invoke();
    }

    private void OnEscapeClicked()
    {
        CloseMore();
        EscapeRequested?.Invoke();
    }

    public void OpenMore()
    {
        moreMenu.SetActive(true);
    }

    public void CloseMore()
    {
        moreMenu.SetActive(false);
    }

    public void FinishTutorialBattle()
    {
        // Chỉ Battle Logic được gọi khi trận đấu
        // thực sự đạt điều kiện hoàn thành.
        TutorialBattleCompleted?.Invoke();
    }

    private void OnDestroy()
    {
        moreButton.onClick.RemoveListener(OpenMore);
        closeButton.onClick.RemoveListener(CloseMore);

        catchButton.onClick.RemoveListener(OnCatchClicked);
        escapeButton.onClick.RemoveListener(OnEscapeClicked);

        // Các listener theo chỉ số chỉ thuộc những Button này.
        // Không dùng RemoveAllListeners() để tránh ảnh hưởng
        // những chức năng khác được cấu hình trong Inspector.
    }
}
