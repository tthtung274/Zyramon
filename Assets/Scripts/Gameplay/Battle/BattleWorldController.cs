using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using Zyramon.Data;

// SRP: orchestrates ONE battle + SpriteRenderer view/input; combat formulas stay in BattleCombatRules.
// OOP Encapsulation: species assets immutable, combat state created per entry.
// Observer: TutorialManager listens to BattleEscaped/TutorialBattleCompleted.
public sealed class BattleWorldController : MonoBehaviour
{
    public event Action BattleEscaped;
    public event Action TutorialBattleCompleted;

    [Serializable]
    private class StatsView
    {
        public GameObject root;
        public SpriteRenderer typeBackground, hpBackground, hpFill;
        public TMP_Text nameText, levelText;
        private Vector3 scale, position;
        public void Init()
        {
            if (root != null)
            {
                if (typeBackground == null) typeBackground = FindSprite(root.transform, "TypeBackground");
                if (hpBackground == null) hpBackground = FindSprite(root.transform, "HealthBar/Background");
                if (hpFill == null) hpFill = FindSprite(root.transform, "HealthBar/Fill");
                if (nameText == null) nameText = FindText(root.transform, "Txt_Name");
                if (levelText == null) levelText = FindText(root.transform, "Txt_Level");
            }
            if (hpFill != null) { scale = hpFill.transform.localScale; position = hpFill.transform.localPosition; }
        }
        public void Show(BattleUnit unit, Sprite fire, Sprite water, Sprite grass)
        {
            if (root != null) root.SetActive(unit != null);
            if (unit == null) return;
            if (typeBackground != null) typeBackground.sprite = ForElement(unit.Element, fire, water, grass);
            if (nameText != null) nameText.text = unit.Species.displayName;
            if (levelText != null) levelText.text = "Lv" + unit.Level;
            Fill(hpFill, scale, position, (float)unit.HP / Mathf.Max(1, unit.MaxHP));
        }
    }
    [Serializable]
    private class PartyView
    {
        public GameObject root;
        public SpriteRenderer background, icon, healthFill;
        public TMP_Text nameText, levelText;
        private Vector3 scale, position;
        public void Init()
        {
            if (root == null) return;
            Transform t = root.transform;
            if (background == null) background = FindSprite(t, "Background");
            if (icon == null) icon = FindSprite(t, "Icon");
            if (healthFill == null) healthFill = FindSprite(t, "HealthBar/Fill");
            if (nameText == null) nameText = FindText(t, "Txt_Name");
            if (levelText == null) levelText = FindText(t, "Txt_Level");
            if (healthFill != null) { scale = healthFill.transform.localScale; position = healthFill.transform.localPosition; }
        }
        public void Show(OwnedBattleUnit owner, Sprite fire, Sprite water, Sprite grass)
        {
            if (root != null) root.SetActive(owner != null);
            if (owner == null) return;
            var u = owner.Unit;
            if (background != null) background.sprite = ForElement(u.Element, fire, water, grass);
            if (icon != null) icon.sprite = u.Species.avatarSprite;
            if (nameText != null) nameText.text = u.Species.displayName;
            if (levelText != null) levelText.text = "Lv" + u.Level;
            Fill(healthFill, scale, position, (float)u.HP / Mathf.Max(1, u.MaxHP));
        }
    }
    private static SpriteRenderer FindSprite(Transform root, string path)
    { var t = root.Find(path); return t == null ? null : t.GetComponent<SpriteRenderer>(); }
    private static TMP_Text FindText(Transform root, string path)
    { var t = root.Find(path); return t == null ? null : t.GetComponent<TMP_Text>(); }
    private static Sprite ForElement(Element e, Sprite f, Sprite w, Sprite g) =>
        e == Element.Fire ? f : e == Element.Water ? w : e == Element.Grass ? g : null;
    // Works for CENTER pivot and positive X scale.
    private static void Fill(SpriteRenderer sr, Vector3 scale, Vector3 position, float ratio)
    {
        if (sr == null) return;
        ratio = Mathf.Clamp01(ratio);
        sr.transform.localScale = new Vector3(scale.x * ratio, scale.y, scale.z);
        float width = sr.sprite == null ? 0 : sr.sprite.bounds.size.x * scale.x;
        sr.transform.localPosition = position + Vector3.left * (width * (1f - ratio) * .5f);
    }

    [Header("Encounter assets - NOT species assets")]
    [SerializeField] private BattleEncounterData tutorialEncounter;
    [SerializeField] private BattleEncounterData normalEncounter;
    [Header("Camera manager (GameObject, as before)")]
    [SerializeField] private GameObject battleCamera;
    [Header("Background")]
    [SerializeField] private SpriteRenderer battleBackground;
    [Header("Player / Enemy sprites and stats")]
    [SerializeField] private SpriteRenderer playerSprite, enemySprite;
    [SerializeField] private StatsView playerStats = new StatsView(), enemyStats = new StatsView();
    [Header("Stats element backgrounds")]
    [SerializeField] private Sprite statsFire, statsWater, statsGrass;
    [Header("Party backgrounds (different 3 sprites)")]
    [SerializeField] private Sprite partyFire, partyWater, partyGrass;
    [Header("PLAYER party visuals only (Enemy is DATA ONLY)")]
    [SerializeField] private GameObject partySlots;
    [SerializeField] private PartyView party01 = new PartyView(), party02 = new PartyView();
    [Header("Turns")]
    [SerializeField] private GameObject turnIndicator1, turnIndicator2;
    [Header("3 icon-only ability sprites")]
    [SerializeField] private GameObject abilities;
    [SerializeField] private SpriteRenderer ability01, ability02, ability03;
    [Header("More menu: all sprites, no UI Buttons")]
    [SerializeField] private SpriteRenderer btnMore, btnBack, btnCatch, btnEscape;
    [Header("Catch availability (9 roster max / Zyraball stock)")]
    [SerializeField] private Sprite catchDisabledSprite;
    private Sprite catchEnabledSprite;
    private Sprite runtimeBattleBackground;
    private BattleEncounterData runtimeWildEncounter;
    [SerializeField] private GameObject moreMenu;
    [Header("Tutorial Battle Guide (manager outside BattleSystem)")]
    [SerializeField] private TutorialBattleGuide tutorialGuide;
    [Header("Catch (only if the Enemy has exactly 1 roster member)")]
    [SerializeField] private CatchSystemController catchSystem;
    // Hook for future inventory: invoked ONCE per valid throw, not for a hidden Catch button.
    public event Action CaptureUsed;
    [Header("Effect reports: separate for each attacker")]
    [SerializeField] private GameObject playerStrong, playerWeak, enemyStrong, enemyWeak;
    [Header("Skill effect reports: each attacker has separate tags")]
    [SerializeField] private GameObject playerBuff, playerDebuff;
    [FormerlySerializedAs("playerReflect")]
    [SerializeField] private GameObject playerDodge;
    [SerializeField] private GameObject enemyBuff, enemyDebuff;
    [FormerlySerializedAs("enemyReflect")]
    [SerializeField] private GameObject enemyDodge;
    [Header("Damage reaction tags: belong to the attacker or victim as noted")]
    [SerializeField] private GameObject playerBoostedHit, playerWeakened;
    [FormerlySerializedAs("playerReflected")]
    [SerializeField] private GameObject playerMiss;
    [SerializeField] private GameObject enemyBoostedHit, enemyWeakened;
    [FormerlySerializedAs("enemyReflected")]
    [SerializeField] private GameObject enemyMiss;
    [SerializeField, Min(.05f)] private float reportSeconds = .6f;
    [Header("Battle results, overlaid on battle")]
    [SerializeField] private GameObject battleResultSystem, win, lose;
    [SerializeField] private SpriteRenderer winNext, loseNext;
    [Header("Level Up (overlaid on battle)")]
    [SerializeField] private LevelUpSystem levelUpSystem;
    [Header("Animation")]
    [SerializeField, Min(.02f)] private float lungeDistance = .33f;
    [SerializeField, Min(.02f)] private float lungeDuration = .22f;
    [SerializeField, Min(0)] private float enemyThinkDelay = .4f;
    [SerializeField, Min(0)] private float koDelay = .3f;
    [SerializeField, Min(0)] private float maxClickMovementPixels = 20f;

    private Camera inputCamera;
    private OwnedBattleUnit[] playerTeam;
    private BattleUnit[] enemyTeam;
    private int activePlayer, activeEnemy;
    private readonly HashSet<int> participants = new HashSet<int>();
    private readonly int[] visibleSkills = new int[3];
    private readonly int[] displayedPartyIndices = new int[2];
    private bool playerTurn, moreOpen, busy, forcingSwitch, battleFinished, resultShowing, winResult;
    private bool pointerDown;
    private Vector2 pointerStart;
    private Coroutine battleRoutine;
    private BattleEncounterData currentEncounter;
    private bool isTutorialBattle;
    private bool encounterOverridePending;
    [Header("Battle startup diagnostics")]
    [SerializeField] private bool debugStartup = true;
    private bool openingDialogueFinished;
    private Coroutine pendingTutorialStart;
    private bool canCatchEnemy;
    // During tutorial, capture remains pending until the starter has been chosen.
    private ZyramonSpeciesData pendingCapturedSpecies;
    private int pendingCapturedLevel;

    private void Awake()
    {
        inputCamera = Camera.main;
        if (btnCatch != null) catchEnabledSprite = btnCatch.sprite;
        playerStats.Init(); enemyStats.Init(); party01.Init(); party02.Init();
        if (battleCamera == null) Debug.LogWarning("Battle Camera: drag BattleCameraManager GameObject", this);
    }
    private void OnEnable()
    {
        bool overridden = encounterOverridePending;
        bool introComplete = TutorialProgressStore.IsIntroductionCompleted();
        if (debugStartup)
            Debug.Log($"[BattleInit] OnEnable | override={overridden}, introComplete={introComplete}, " +
                      $"tutorialAsset={DescribeEncounter(tutorialEncounter)}, " +
                      $"normalAsset={DescribeEncounter(normalEncounter)}, " +
                      $"active={gameObject.activeInHierarchy}", this);

        if (!overridden)
        {
            // NormalEncounter.asset is a TEMPLATE, intentionally without a player/enemy.
            // It must never start a battle just because the BattleSystem was enabled.
            if (introComplete)
            {
                Debug.LogWarning("[BattleInit] BattleSystem opened without StartWildEncounter. " +
                    "NormalEncounter is only a template. Closing battle and returning input to Map.", this);
                gameObject.SetActive(false);
                return;
            }
            isTutorialBattle = true;
            currentEncounter = tutorialEncounter;
        }
        else if (debugStartup)
            Debug.Log($"[BattleInit] Explicit encounter | tutorial={isTutorialBattle}, " +
                      $"encounter={DescribeEncounter(currentEncounter)}", this);

        encounterOverridePending = false;
        if (!IsEncounterValid(currentEncounter))
        {
            Debug.LogError("[BattleInit] Invalid encounter: " + DescribeEncounter(currentEncounter) +
                ". Disabling BattleSystem GAMEOBJECT (not component) so Map buttons are usable. " +
                "Check Tutorial Encounter in Inspector, or call StartWildEncounter to populate Normal Encounter.", this);
            gameObject.SetActive(false);
            return;
        }

        InitializeBattle();
        if (debugStartup) Debug.Log($"[BattleInit] Battle initialized: " +
            $"{currentEncounter.name} | tutorial={isTutorialBattle}", this);
        if (openingDialogueFinished && isTutorialBattle)
            QueueTutorialStart();
    }

    private static bool IsEncounterValid(BattleEncounterData encounter) =>
        encounter != null && encounter.player != null && encounter.player.species != null &&
        encounter.enemy != null && encounter.enemy.species != null;

    private static string DescribeEncounter(BattleEncounterData encounter)
    {
        if (encounter == null) return "NULL";
        string player = encounter.player == null ? "NULL" :
            encounter.player.species == null ? "SPECIES NULL" : encounter.player.species.displayName;
        string enemy = encounter.enemy == null ? "NULL" :
            encounter.enemy.species == null ? "SPECIES NULL" : encounter.enemy.species.displayName;
        return encounter.name + "(player=" + player + ", enemy=" + enemy + ")";
    }

    // The opening-dialogue bridge sends this signal ONLY when TutorialRoot closes.
    // Unlike OnEnable, this is a reliable indication that all three opening lines ended.
    public void MarkOpeningDialogueFinished()
    {
        openingDialogueFinished = true;
        Debug.Log($"[Zyramon Tutorial] INTRO FINISHED signal | battleActive={gameObject.activeInHierarchy} | tutorial={isTutorialBattle}", this);
        if (isActiveAndEnabled && isTutorialBattle)
            QueueTutorialStart();
    }

    private void QueueTutorialStart()
    {
        if (pendingTutorialStart != null) return;
        pendingTutorialStart = StartCoroutine(BeginGuideAfterIntroSignal());
    }

    private IEnumerator BeginGuideAfterIntroSignal()
    {
        // Allow the old dialogue panel to finish hiding and Battle initialization to settle.
        yield return null;
        pendingTutorialStart = null;
        if (!openingDialogueFinished || !isActiveAndEnabled || !isTutorialBattle) yield break;
        Debug.Log("[Zyramon Tutorial] INTRO FINISHED + Battle ACTIVE -> Starting guide", this);
        StartBattleTutorialAfterIntroduction();
    }

    // Called by TutorialManager AFTER its third opening dialogue and EnterBattle().
    // This is intentionally NOT called from OnEnable or the camera controller.
    public void StartBattleTutorialAfterIntroduction()
    {
        Debug.Log($"[Zyramon Tutorial] Start requested | tutorial={isTutorialBattle} " +
                  $"| battleActive={gameObject.activeInHierarchy}", this);

        if (!isTutorialBattle)
        {
            Debug.Log("[Zyramon Tutorial] Skipped: normal encounter.", this);
            return;
        }
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy)
        {
            Debug.LogWarning("[Zyramon Tutorial] Cannot start: BattleSystem inactive.", this);
            return;
        }
        if (tutorialGuide == null)
        {
            Debug.LogError("[Zyramon Tutorial] Tutorial Guide reference missing.", this);
            return;
        }
        if (tutorialGuide.IsTutorialActive)
        {
            Debug.Log("[Zyramon Tutorial] Guide already started; ignoring duplicate.", this);
            return;
        }

        tutorialGuide.BindBattle(this);
        tutorialGuide.BeginTutorialBattle();
        Debug.Log("[Zyramon Tutorial] Started after third introduction dialogue.", this);
    }

    // Future random encounters use exactly the same entry point.
    public void StartEncounter(BattleEncounterData encounter, bool tutorial = false)
    {
        if (!IsEncounterValid(encounter))
        {
            Debug.LogError("[BattleInit] StartEncounter rejected: " + DescribeEncounter(encounter), this);
            return;
        }
        if (debugStartup) Debug.Log("[BattleInit] StartEncounter accepted: " +
            DescribeEncounter(encounter) + ", tutorial=" + tutorial, this);
        currentEncounter = encounter;
        if (encounter != runtimeWildEncounter) runtimeBattleBackground = null;
        isTutorialBattle = tutorial;
        if (!gameObject.activeSelf)
        {
            encounterOverridePending = true;
            gameObject.SetActive(true);
        }
        else InitializeBattle();
    }
    // Uses the normalEncounter ScriptableObject as a TEMPLATE, never overwrites asset data.
    // Creates a runtime battle based on the actual 1..3 party members and map enemy.
    public bool StartWildEncounter(ZyramonSpeciesData enemySpecies, int enemyLevel, Sprite background)
    {
        if (enemySpecies == null || normalEncounter == null)
        {
            Debug.LogError($"[WildBattle] Cannot start: enemySpecies={(enemySpecies != null ? enemySpecies.name : "NULL")}, " +
                $"normalEncounter={(normalEncounter != null ? normalEncounter.name : "NULL")}", this);
            return false;
        }
        var owned = ZyramonPlayerRoster.GetAll();
        if (owned.Count == 0) return false;
        var entries = new List<BattleEncounterData.Entry>();
        for (int i = 0; i < Mathf.Min(3, owned.Count); i++)
        {
            var member = owned[i];
            var species = ZyramonPlayerRoster.FindSpecies(member.speciesId);
            if (species == null) continue;
            entries.Add(new BattleEncounterData.Entry
            {
                ownershipId = member.ownershipId,
                species = species,
                initialLevel = ZyramonExperience.LevelFromTotal(member.totalExp)
            });
        }
        if (entries.Count == 0) return false;
        if (runtimeWildEncounter != null) Destroy(runtimeWildEncounter);
        runtimeWildEncounter = Instantiate(normalEncounter);
        runtimeWildEncounter.name = "Normal Encounter (Runtime)";
        runtimeWildEncounter.player = entries[0];
        runtimeWildEncounter.playerReserve01 = entries.Count > 1 ? entries[1] : null;
        runtimeWildEncounter.playerReserve02 = entries.Count > 2 ? entries[2] : null;
        runtimeWildEncounter.enemy = new BattleEncounterData.Entry
        {
            species = enemySpecies,
            initialLevel = Mathf.Clamp(enemyLevel, 1, 10)
        };
        runtimeWildEncounter.enemyReserve01 = null;
        runtimeWildEncounter.enemyReserve02 = null;
        runtimeBattleBackground = background;
        if (debugStartup)
            Debug.Log($"[WildBattle] Prepared runtime | enemy={enemySpecies.displayName} Lv{enemyLevel}, " +
                      $"party={entries.Count}, bg={(background != null ? background.name : "NULL")}, " +
                      $"encounter={DescribeEncounter(runtimeWildEncounter)}", this);
        StartEncounter(runtimeWildEncounter, false);
        return true;
    }

    private bool CanUseCatch() => canCatchEnemy && EnemyUnit != null && EnemyUnit.IsAlive &&
        ZyramonPlayerRoster.Count < ZyramonPlayerRoster.MaxOwned &&
        ItemInventory.Has(ItemInventory.ZyraballId);

    private void UpdateCatchButton()
    {
        if (btnCatch == null) return;
        if (catchEnabledSprite == null) catchEnabledSprite = btnCatch.sprite;
        if (catchDisabledSprite != null)
            btnCatch.sprite = CanUseCatch() ? catchEnabledSprite : catchDisabledSprite;
    }

    private void InitializeBattle()
    {
        if (!IsEncounterValid(currentEncounter))
        {
            Debug.LogError("[BattleInit] InitializeBattle rejected: " + DescribeEncounter(currentEncounter), this);
            gameObject.SetActive(false);
            return;
        }
        if (battleRoutine != null) StopCoroutine(battleRoutine);
        playerTeam = new[] { MakeOwned(currentEncounter.player), MakeOwned(currentEncounter.playerReserve01), MakeOwned(currentEncounter.playerReserve02) };
        enemyTeam = new[] { MakeEnemy(currentEncounter.enemy), MakeEnemy(currentEncounter.enemyReserve01), MakeEnemy(currentEncounter.enemyReserve02) };
        // Check encounter roster, NOT just surviving units: any reserve disables Catch.
        int enemyRosterCount = 0;
        foreach (BattleUnit unit in enemyTeam) if (unit != null) enemyRosterCount++;
        canCatchEnemy = enemyRosterCount == 1;
        if (catchSystem != null) catchSystem.AttachToBattle(transform);
        pendingCapturedSpecies = null; pendingCapturedLevel = 0;
        activePlayer = activeEnemy = 0; participants.Clear();
        playerTurn = true; moreOpen = busy = forcingSwitch = battleFinished = resultShowing = false;
        if (battleBackground != null) battleBackground.sprite = runtimeBattleBackground != null && !isTutorialBattle
            ? runtimeBattleBackground : currentEncounter.ActiveBackground;
        if (battleResultSystem != null) battleResultSystem.SetActive(false);
        if (win != null) win.SetActive(false); if (lose != null) lose.SetActive(false);
        if (levelUpSystem != null) levelUpSystem.gameObject.SetActive(false);
        if (catchSystem != null) catchSystem.gameObject.SetActive(false);
        HideReports(); CloseMore();
        PlayerUnit.StartOwnTurn();
        RefreshAll(); RollSkills();
        if (tutorialGuide != null)
        {
            tutorialGuide.BindBattle(this);
            // Do not show battle guide while the three opening dialogues are playing.
            // BattleCameraController calls NotifyBattleEntered() only after EnterBattle().
            tutorialGuide.CancelTutorial();
        }
    }
    // Keep compatibility with old BattleCameraController; does not start tutorial.
    public void NotifyBattleEntered()
    {
        Debug.Log("[Zyramon Tutorial] Camera entered battle; guide waits for TutorialManager.", this);
    }

    private static OwnedBattleUnit MakeOwned(BattleEncounterData.Entry e) => e != null && e.species != null ? new OwnedBattleUnit(e) : null;
    private static BattleUnit MakeEnemy(BattleEncounterData.Entry e) => e != null && e.species != null ? new BattleUnit(e.species, e.initialLevel) : null;
    private BattleUnit PlayerUnit => playerTeam[activePlayer].Unit;
    private BattleUnit EnemyUnit => enemyTeam[activeEnemy];
    private void RefreshAll()
    {
        if (playerTeam == null || enemyTeam == null) return;
        playerStats.Show(PlayerUnit, statsFire, statsWater, statsGrass);
        enemyStats.Show(EnemyUnit, statsFire, statsWater, statsGrass);
        if (playerSprite != null) { playerSprite.sprite = PlayerUnit.Species.playerSprite; playerSprite.enabled = PlayerUnit.IsAlive; }
        if (enemySprite != null) { enemySprite.sprite = EnemyUnit.Species.enemySprite; enemySprite.enabled = EnemyUnit.IsAlive; }
        // Party view contains exactly the two BENCHED units, even after switching.
        int count = 0;
        for (int i = 0; i < playerTeam.Length; i++)
            if (i != activePlayer && playerTeam[i] != null && count < 2) displayedPartyIndices[count++] = i;
        for (int i = count; i < 2; i++) displayedPartyIndices[i] = -1;
        if (partySlots != null) partySlots.SetActive(count > 0);
        party01.Show(displayedPartyIndices[0] >= 0 ? playerTeam[displayedPartyIndices[0]] : null, partyFire, partyWater, partyGrass);
        party02.Show(displayedPartyIndices[1] >= 0 ? playerTeam[displayedPartyIndices[1]] : null, partyFire, partyWater, partyGrass);
        if (turnIndicator1 != null) turnIndicator1.SetActive(!playerTurn);
        if (turnIndicator2 != null) turnIndicator2.SetActive(playerTurn);
    }
    private void RollSkills()
    {
        for (int i = 0; i < 3; i++) visibleSkills[i] = -1;
        var selected = BattleCombatRules.RollPlayerSlots(PlayerUnit);
        for (int i = 0; i < Mathf.Min(3, selected.Length); i++) visibleSkills[i] = selected[i];
        SpriteRenderer[] images = { ability01, ability02, ability03 };
        for (int i = 0; i < 3; i++)
        {
            if (images[i] == null) continue;
            var skill = visibleSkills[i] >= 0 ? PlayerUnit.Skill(visibleSkills[i]) : null;
            images[i].gameObject.SetActive(skill != null);
            if (skill != null) images[i].sprite = skill.icon;
        }
    }
    private void OpenMore(bool force = false)
    {
        if (!playerTurn && !force) return;
        moreOpen = true; forcingSwitch = force;
        if (abilities != null) abilities.SetActive(false);
        if (btnMore != null) btnMore.gameObject.SetActive(false);
        if (moreMenu != null) moreMenu.SetActive(true);
        // Escape is completely unavailable throughout the tutorial battle.
        if (btnEscape != null) btnEscape.gameObject.SetActive(!isTutorialBattle);
        if (tutorialGuide != null && isTutorialBattle) tutorialGuide.OnMoreOpened();
        UpdateCatchButton();
        if (btnCatch != null) btnCatch.gameObject.SetActive(canCatchEnemy && EnemyUnit.IsAlive);
        RefreshAll();
    }
    // Called only after the player presses Next on the Catch tutorial message.
    // Does not spend a turn; brings the existing Catch sprite into view.
    public bool OpenCatchMenuForTutorial()
    {
        if (!isTutorialBattle || battleFinished || busy || !playerTurn ||
            !canCatchEnemy || EnemyUnit == null || !EnemyUnit.IsAlive)
            return false;

        if (!moreOpen) OpenMore();
        return moreOpen && btnCatch != null && btnCatch.gameObject.activeInHierarchy;
    }

    private void CloseMore()
    {
        if (forcingSwitch) return;
        moreOpen = false;
        if (moreMenu != null) moreMenu.SetActive(false);
        if (abilities != null) abilities.SetActive(true);
        if (btnMore != null) btnMore.gameObject.SetActive(true);
    }
    private void HideReports()
    {
        GameObject[] all =
        {
            playerStrong, playerWeak, enemyStrong, enemyWeak,
            playerBuff, playerDebuff, playerDodge,
            enemyBuff, enemyDebuff, enemyDodge,
            playerBoostedHit, playerWeakened, playerMiss,
            enemyBoostedHit, enemyWeakened, enemyMiss
        };
        foreach (GameObject tag in all)
            if (tag != null) tag.SetActive(false);
    }

    // fromPlayer identifies who USED the skill. Cast tags always belong to
    // that side. Miss belongs to the ATTACKER who missed, never the dodger.
    private IEnumerator ShowReport(bool fromPlayer, BattleActionResult result)
    {
        HideReports();
        var shown = new List<GameObject>(3);

        switch (result.effect)
        {
            case SkillEffect.NextAttackBuff:
                AddTag(shown, fromPlayer ? playerBuff : enemyBuff);
                break;
            case SkillEffect.ActiveEnemyDamageDown:
                AddTag(shown, fromPlayer ? playerDebuff : enemyDebuff);
                break;
            case SkillEffect.NextIncomingAttackMiss:
                // Dodge is created on the monster USING this skill.
                AddTag(shown, fromPlayer ? playerDodge : enemyDodge);
                break;
            case SkillEffect.Damage:
                if (result.missed)
                {
                    // MISS takes precedence over ALL hit-related tags, including
                    // Strong/Weak, Boosted Hit and Weakened: no hit landed.
                    AddTag(shown, fromPlayer ? playerMiss : enemyMiss);
                    break;
                }

                // Element effectiveness is displayed on the attacker.
                if (result.effectiveness > 0)
                    AddTag(shown, fromPlayer ? playerStrong : enemyStrong);
                else if (result.effectiveness < 0)
                    AddTag(shown, fromPlayer ? playerWeak : enemyWeak);

                // Boosted Hit: the side receiving the stronger damage.
                if (result.boostedHit)
                    AddTag(shown, fromPlayer ? enemyBoostedHit : playerBoostedHit);

                // Weakened: the side receiving damage from a weakened attacker.
                if (result.weakenedHit)
                    AddTag(shown, fromPlayer ? enemyWeakened : playerWeakened);
                break;
        }

        if (shown.Count == 0) yield break;
        foreach (GameObject tag in shown) tag.SetActive(true);
        yield return new WaitForSecondsRealtime(reportSeconds);
        foreach (GameObject tag in shown)
            if (tag != null) tag.SetActive(false);
    }

    private static void AddTag(List<GameObject> shown, GameObject tag)
    {
        if (tag != null && !shown.Contains(tag)) shown.Add(tag);
    }

    private void Update()
    {
        if (!enabled || playerTeam == null) return;
        bool down = false, up = false; Vector2 pos = default;
        var touch = Touchscreen.current?.primaryTouch;
        if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
        { down = touch.press.wasPressedThisFrame; up = touch.press.wasReleasedThisFrame; pos = touch.position.ReadValue(); }
        else if (Mouse.current != null)
        { down = Mouse.current.leftButton.wasPressedThisFrame; up = Mouse.current.leftButton.wasReleasedThisFrame; pos = Mouse.current.position.ReadValue(); }
        if (down) { pointerDown = true; pointerStart = pos; }
        if (!up) return;
        if (pointerDown && Vector2.Distance(pointerStart, pos) <= maxClickMovementPixels) HandleClick(pos);
        pointerDown = false;
    }
    private void HandleClick(Vector2 screen)
    {
        if (inputCamera == null) inputCamera = Camera.main;
        if (inputCamera == null) return;
        Ray ray = inputCamera.ScreenPointToRay(screen);
        Plane plane = new Plane(-inputCamera.transform.forward, transform.position);
        if (!plane.Raycast(ray, out float distance)) return;
        Vector3 point = ray.GetPoint(distance);
        if (resultShowing)
        {
            if (winResult && Hit(winNext, point)) OnWinNext();
            else if (!winResult && Hit(loseNext, point)) ReturnToMap(false);
            return;
        }
        if (battleFinished || busy) return;
        if (tutorialGuide != null && isTutorialBattle && tutorialGuide.BlocksBattleInput) return;
        if (moreOpen)
        {
            if (TutorialAllows(TutorialBattleGuide.GuidedAction.Party) && displayedPartyIndices[0] >= 0 && Hit(party01.background, point) && IsSelectable(displayedPartyIndices[0])) { SwitchPlayer(displayedPartyIndices[0]); return; }
            if (TutorialAllows(TutorialBattleGuide.GuidedAction.Party) && displayedPartyIndices[1] >= 0 && Hit(party02.background, point) && IsSelectable(displayedPartyIndices[1])) { SwitchPlayer(displayedPartyIndices[1]); return; }
            if (forcingSwitch) return;
            if (TutorialAllows(TutorialBattleGuide.GuidedAction.Back) && Hit(btnBack, point)) { CloseMore(); return; }
            if (TutorialAllows(TutorialBattleGuide.GuidedAction.Escape) && Hit(btnEscape, point)) { ReturnToMap(false); return; }
            if (TutorialAllows(TutorialBattleGuide.GuidedAction.Catch) && CanUseCatch() && Hit(btnCatch, point))
            {
                if (catchSystem == null)
                {
                    Debug.LogWarning("Assign CatchSystemController in BattleWorldController before using Catch.", this);
                    return;
                }
                battleRoutine = StartCoroutine(AttemptCatch());
                return;
            }
            return;
        }
        if (!playerTurn) return;
        if (TutorialAllows(TutorialBattleGuide.GuidedAction.More) && Hit(btnMore, point)) { OpenMore(); return; }
        SpriteRenderer[] images = { ability01, ability02, ability03 };
        for (int i = 0; i < images.Length; i++)
        {
            if (!TutorialAllows(TutorialBattleGuide.GuidedAction.Ability) || visibleSkills[i] < 0 || !Hit(images[i], point))
                continue;

            int skillIndex = visibleSkills[i];

            // Chi duoc su dung khi ky nang da hoi xong.
            if (!PlayerUnit.IsReady(skillIndex))
                return;

            // Coroutine tu quan ly busy va playerTurn trong PlayPlayerTurn().
            if (tutorialGuide != null && isTutorialBattle) tutorialGuide.OnAbilityChosen();
            battleRoutine = StartCoroutine(PlayPlayerTurn(skillIndex));
            return;
        }
    }
    private bool TutorialAllows(TutorialBattleGuide.GuidedAction action)
    {
        // Never permit Escape during tutorial, even when regular battle inputs reopen.
        if (isTutorialBattle && action == TutorialBattleGuide.GuidedAction.Escape)
            return false;
        return !isTutorialBattle || tutorialGuide == null || tutorialGuide.AllowsAction(action);
    }

    private static bool Hit(SpriteRenderer s, Vector3 p)
    {
        if (s == null || s.sprite == null || !s.enabled || !s.gameObject.activeInHierarchy) return false;
        var b = s.bounds; return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
    }
    private bool IsSelectable(int index)
    {
        // OOP - Encapsulation:
        // Tập trung điều kiện đổi Zyramon trong một hàm.

        return playerTeam != null
            && index >= 0
            && index < playerTeam.Length
            && index != activePlayer
            && playerTeam[index] != null
            && playerTeam[index].Unit.IsAlive;
    }

    private void SwitchPlayer(int index)
    {
        if (!IsSelectable(index))
            return;

        // Lưu trạng thái con đang đấu trước khi đổi.
        // Không xóa HP hoặc EXP đã tích lũy.
        PlayerUnit.ResetOnBench();

        // Chuyển Zyramon được chọn vào trận.
        activePlayer = index;

        // STATE MACHINE:
        // Đổi Zyramon không tiêu hao lượt tấn công.
        // Không chuyển sang lượt Enemy.
        playerTurn = true;

        // Nếu đang bắt buộc đổi sau khi bị hạ,
        // Zyramon mới bắt đầu lượt của mình.
        bool wasForcedSwitch = forcingSwitch;

        forcingSwitch = false;

        if (wasForcedSwitch)
        {
            PlayerUnit.StartOwnTurn();
        }

        // Đóng MoreMenu và trả lại Ability.
        CloseMore();

        // Cập nhật Player Sprite, Stats, HP và Party.
        RefreshAll();

        // Tạo lại tối đa 3 kỹ năng hiển thị.
        RollSkills();

        // Cho người chơi tiếp tục hành động.
        busy = false;
        if (tutorialGuide != null && isTutorialBattle)
            tutorialGuide.OnPartySelected((float)EnemyUnit.HP / Mathf.Max(1, EnemyUnit.MaxHP));
    }

    // Throw consumes the player's turn, regardless of the outcome.
    // A successful catch grants the SAME EXP as defeating this enemy.
    private IEnumerator AttemptCatch()
    {
        if (!playerTurn || busy || battleFinished || !CanUseCatch() || catchSystem == null)
            yield break;
        // Consumed once a valid throw is accepted, regardless of success.
        if (!ItemInventory.TryConsume(ItemInventory.ZyraballId)) yield break;
        UpdateCatchButton();

        busy = true;
        playerTurn = false;
        CloseMore();
        if (abilities != null) abilities.SetActive(false);
        if (btnMore != null) btnMore.gameObject.SetActive(false);
        RefreshAll();

        // Use the actual current-level HP and MaxHP; sample uniformly in [0, 100).
        int chance = ZyramonCatchRules.CalculateRate(EnemyUnit.Level, EnemyUnit.HP, EnemyUnit.MaxHP);
        bool caught = ZyramonCatchRules.TryCatch(EnemyUnit.Level, EnemyUnit.HP, EnemyUnit.MaxHP);
        Debug.Log($"[Zyramon Catch] {EnemyUnit.Species.displayName}, Lv{EnemyUnit.Level}, " +
                  $"HP {EnemyUnit.HP}/{EnemyUnit.MaxHP}: {chance}% => {(caught ? "Success" : "Fail")}", this);
        CaptureUsed?.Invoke();
        if (tutorialGuide != null && isTutorialBattle) tutorialGuide.OnCatchThrown();

        if (enemySprite != null) enemySprite.enabled = false;
        yield return catchSystem.Play(caught);

        if (caught)
        {
            if (tutorialGuide != null && isTutorialBattle) tutorialGuide.OnCatchCaught();
            if (isTutorialBattle)
            {
                pendingCapturedSpecies = EnemyUnit.Species;
                pendingCapturedLevel = EnemyUnit.Level;
            }
            else if (!ZyramonPlayerRoster.AddCaught(EnemyUnit.Species, EnemyUnit.Level))
                Debug.LogWarning("Catch succeeded but roster is full or species ID missing; capture not saved.", this);
            // Catch is an enemy defeat for EXP purposes. Award only participants
            // who landed a damage hit on THIS enemy; do it exactly once.
            AwardPendingForEnemyKO();
            ShowResult(true);
            yield break;
        }

        if (enemySprite != null) enemySprite.enabled = EnemyUnit.IsAlive;
        if (tutorialGuide != null && isTutorialBattle)
            tutorialGuide.OnCatchFailed(EnemyUnit.HP * 5 >= EnemyUnit.MaxHP * 3);
        // Player spent the turn: Enemy acts before Player can choose another skill.
        yield return EnemyTurn();

        // Catch hid both controls before the animation. EnemyTurn() updates
        // turn state and skills but does NOT reactivate those GameObjects.
        // Do not close the menu if the player must choose a replacement,
        // and never show controls on the Win/Lose screens.
        if (!battleFinished && !forcingSwitch && playerTurn)
        {
            CloseMore();
            RefreshAll();
        }
    }

    private IEnumerator PlayPlayerTurn(int skillIndex)
    {
        busy = true; playerTurn = false; RefreshAll();
        // Participation is awarded only after a DAMAGE skill actually hits.
        // Buff / Debuff / Dodge, switching and missed attacks do not count.
        // Status moves (Buff/Debuff/Dodge) do not move the character.
        var chosenSkill = PlayerUnit.Skill(skillIndex);
        if (chosenSkill != null && chosenSkill.effect == SkillEffect.Damage)
            yield return Lunge(playerSprite, Vector3.right);
        var result = BattleCombatRules.Use(PlayerUnit, EnemyUnit, skillIndex);
        if (result.effect == SkillEffect.Damage && !result.missed && result.damage > 0)
            participants.Add(activePlayer);
        if (isTutorialBattle && canCatchEnemy && !EnemyUnit.IsAlive)
        {
            // Tutorial requires a living target to teach Catch.
            // Do not grant KO EXP, or briefly hide the enemy Sprite.
            EnemyUnit.SetHP(1);
        }
        RefreshAll(); yield return ShowReport(true, result);
        if (!EnemyUnit.IsAlive)
        {
            if (enemySprite != null) enemySprite.enabled = false;
            AwardPendingForEnemyKO();
            yield return new WaitForSecondsRealtime(koDelay);
            int next = FindNextEnemy();
            if (next < 0) { ShowResult(true); yield break; }
            activeEnemy = next; participants.Clear(); RefreshAll();
        }
        yield return EnemyTurn();
    }
    private IEnumerator EnemyTurn()
    {
        busy = true; playerTurn = false; RefreshAll();
        yield return new WaitForSecondsRealtime(enemyThinkDelay);
        EnemyUnit.StartOwnTurn();
        int skill = BattleCombatRules.ChooseEnemySkill(EnemyUnit, PlayerUnit);
        if (skill >= 0)
        {
            // Only actual attacks lunge; casting a status skill is stationary.
            var chosenSkill = EnemyUnit.Skill(skill);
            if (chosenSkill != null && chosenSkill.effect == SkillEffect.Damage)
                yield return Lunge(enemySprite, Vector3.left);
            var result = BattleCombatRules.Use(EnemyUnit, PlayerUnit, skill);
            RefreshAll(); yield return ShowReport(false, result);
        }
        if (!PlayerUnit.IsAlive)
        {
            playerTeam[activePlayer].LosePending();
            if (playerSprite != null) playerSprite.enabled = false;
            yield return new WaitForSecondsRealtime(koDelay);
            var choices = new List<int>();
            for (int i = 0; i < playerTeam.Length; i++) if (IsSelectable(i)) choices.Add(i);
            if (choices.Count == 0) { ShowResult(false); yield break; }
            if (choices.Count == 1)
            {
                activePlayer = choices[0]; playerTurn = true; PlayerUnit.StartOwnTurn();
                RefreshAll(); RollSkills(); busy = false;
                if (tutorialGuide != null && isTutorialBattle)
                    tutorialGuide.OnPlayerReady((float)EnemyUnit.HP / Mathf.Max(1, EnemyUnit.MaxHP));
                yield break;
            }
            forcingSwitch = true; moreOpen = false; OpenMore(true); busy = false; yield break;
        }
        playerTurn = true; PlayerUnit.StartOwnTurn(); RefreshAll(); RollSkills(); busy = false;
        if (tutorialGuide != null && isTutorialBattle)
            tutorialGuide.OnPlayerReady((float)EnemyUnit.HP / Mathf.Max(1, EnemyUnit.MaxHP));
    }
    private IEnumerator Lunge(SpriteRenderer sprite, Vector3 direction)
    {
        if (sprite == null) yield break;
        Vector3 start = sprite.transform.localPosition;
        float half = lungeDuration * .5f;
        float elapsed = 0;
        while (elapsed < half)
        { elapsed += Time.unscaledDeltaTime; sprite.transform.localPosition = Vector3.Lerp(start, start + direction * lungeDistance, Mathf.Clamp01(elapsed / half)); yield return null; }
        elapsed = 0;
        while (elapsed < half)
        { elapsed += Time.unscaledDeltaTime; sprite.transform.localPosition = Vector3.Lerp(start + direction * lungeDistance, start, Mathf.Clamp01(elapsed / half)); yield return null; }
        sprite.transform.localPosition = start;
    }
    private int FindNextEnemy()
    { for (int i = 0; i < enemyTeam.Length; i++) if (enemyTeam[i] != null && enemyTeam[i].IsAlive) return i; return -1; }
    private void AwardPendingForEnemyKO()
    {
        // Denominator counts ALL unique damage-hit participants, INCLUDING anyone
        // who later fainted; the fainted member's share is simply discarded.
        int n = participants.Count;
        if (n == 0)
        {
            Debug.Log("[Zyramon EXP] Enemy defeated/caught, but nobody landed a damage hit. EXP = 0.", this);
            return;
        }
        foreach (int i in participants)
        {
            var owner = playerTeam[i];
            if (owner == null || owner.Fainted || owner.Unit.Level >= 10) continue;
            int amount = ZyramonExperience.Award(owner.Unit.Level, EnemyUnit.Level, n);
            if (amount <= 0) continue;
            owner.AddPending(amount);
            Debug.Log($"[Zyramon EXP] {owner.Species.displayName} received pending +{amount} EXP " +
                      $"from {(n == 1 ? "one" : n.ToString())} participant(s) vs " +
                      $"{EnemyUnit.Species.displayName} Lv{EnemyUnit.Level}.", this);
        }
    }
    private void ShowResult(bool playerWon)
    {
        battleFinished = resultShowing = true; winResult = playerWon; busy = false; HideReports();
        if (moreMenu != null) moreMenu.SetActive(false);
        if (abilities != null) abilities.SetActive(false);
        if (btnMore != null) btnMore.gameObject.SetActive(false);
        if (battleResultSystem != null) battleResultSystem.SetActive(true);
        if (win != null) win.SetActive(playerWon);
        if (lose != null) lose.SetActive(!playerWon);
        if (!playerWon) foreach (var owner in playerTeam) owner?.LosePending();
    }
    private void OnWinNext()
    {
        if (!resultShowing || !winResult) return;
        if (tutorialGuide != null && isTutorialBattle &&
            tutorialGuide.InterceptWinNext(ContinueWinNext)) return;
        ContinueWinNext();
    }

    private void ContinueWinNext()
    {
        if (!resultShowing || !winResult) return;
        resultShowing = false;
        if (battleResultSystem != null) battleResultSystem.SetActive(false);
        if (levelUpSystem != null)
        {
            levelUpSystem.gameObject.SetActive(true);
            levelUpSystem.Play(playerTeam, () => ReturnToMap(true));
        }
        else { foreach (var owner in playerTeam) owner?.Commit(); ReturnToMap(true); }
    }
    private void ReturnToMap(bool victory)
    {
        // Hide BOTH overlays before TutorialManager returns the camera to the map.
        if (battleResultSystem != null) battleResultSystem.SetActive(false);
        if (levelUpSystem != null) levelUpSystem.gameObject.SetActive(false);
        if (catchSystem != null) catchSystem.DetachFromBattle();
        resultShowing = false;
        // Tutorial only completes on victory AFTER LevelUp presentation.
        if (victory && isTutorialBattle && tutorialGuide != null)
        {
            // Return map camera first; tutorial completion happens ONLY after starter selection.
            BattleEscaped?.Invoke();
            tutorialGuide.ShowStarterAfterMap(() =>
            {
                // Catch in tutorial is practice only; never add that enemy to roster.
                pendingCapturedSpecies = null;
                pendingCapturedLevel = 0;
                TutorialProgressStore.CompleteIntroduction();
                TutorialBattleCompleted?.Invoke();
            });
        }
        else if (victory && isTutorialBattle)
        {
            Debug.LogError("Tutorial guide missing. Starter must be chosen before tutorial completion.", this);
            BattleEscaped?.Invoke();
        }
        else
        {
            if (tutorialGuide != null && isTutorialBattle) tutorialGuide.CancelTutorial();
            BattleEscaped?.Invoke(); // Existing TutorialManager + BattleCameraController close the battle.
        }
    }
    private void OnDisable()
    {
        if (pendingTutorialStart != null)
        {
            StopCoroutine(pendingTutorialStart);
            pendingTutorialStart = null;
        }
        if (battleRoutine != null) StopCoroutine(battleRoutine);
        if (levelUpSystem != null) levelUpSystem.gameObject.SetActive(false);
        Debug.Log("[Zyramon Tutorial] BattleSystem.OnDisable.", this);
        if (catchSystem != null) catchSystem.DetachFromBattle();
        HideReports();
        if (runtimeWildEncounter != null)
        {
            Destroy(runtimeWildEncounter);
            runtimeWildEncounter = null;
            runtimeBattleBackground = null;
        }
    }
}
