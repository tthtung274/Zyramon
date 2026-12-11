using System;
using TMPro;
using UnityEngine;
using Zyramon.Data;

// Team detail is rendered with SpriteRenderers and world-space TMP, not Canvas buttons.
public sealed class TeamDetailUI : MonoBehaviour
{
    [Serializable]
    private sealed class SkillView
    {
        public GameObject root;
        public SpriteRenderer icon;
        public TMP_Text name;
        public TMP_Text description;
        public TMP_Text unlockLevel;
        public GameObject lockedOverlay;
    }

    [Header("Zyramon")]
    [SerializeField] private SpriteRenderer front;
    [SerializeField] private SpriteRenderer elementBackground;
    [SerializeField] private Sprite fireBackground, waterBackground, grassBackground;
    [SerializeField] private TMP_Text nameText, levelText;

    [Header("Bars")]
    [SerializeField] private SpriteRenderer hpFill, expFill;

    [Header("Skills - optional manual references; auto-finds Ability/Ability_1..4")]
    [SerializeField] private SkillView skill1 = new SkillView();
    [SerializeField] private SkillView skill2 = new SkillView();
    [SerializeField] private SkillView skill3 = new SkillView();
    [SerializeField] private SkillView skill4 = new SkillView();
    [SerializeField] private bool showVietnameseSkillNames;
    [SerializeField] private bool debugLogs;

    private Vector3 baseHpScale, baseExpScale, baseExpPosition;
    private bool initialized;

    private void Awake() => Initialize();

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        if (hpFill != null) baseHpScale = hpFill.transform.localScale;
        if (expFill != null)
        {
            baseExpScale = expFill.transform.localScale;
            baseExpPosition = expFill.transform.localPosition;
        }

        SkillView[] views = { skill1, skill2, skill3, skill4 };
        for (int i = 0; i < views.Length; i++) BindSkill(views[i], i + 1);
    }

    private void BindSkill(SkillView view, int slot)
    {
        if (view == null) return;
        Transform root = view.root != null ? view.root.transform :
            transform.Find("Ability/Ability_" + slot);
        if (root == null)
        {
            Debug.LogWarning("[TeamDetail] Missing Ability/Ability_" + slot, this);
            return;
        }
        if (view.root == null) view.root = root.gameObject;
        if (view.icon == null)
        {
            Transform iconObject = root.Find("Img_Ability");
            if (iconObject != null) view.icon = iconObject.GetComponent<SpriteRenderer>();
        }
        // One Txt_Ability can show all three values; no extra TMP objects needed.
        if (view.description == null)
        {
            Transform textObject = root.Find("Txt_Ability");
            if (textObject != null) view.description = textObject.GetComponent<TMP_Text>();
        }
        if (view.description == null)
            Debug.LogWarning("[TeamDetail] Skill " + slot + " has no Txt_Ability/Description", this);
    }

    public void ShowForIndex(int rosterIndex)
    {
        Initialize();
        var members = ZyramonPlayerRoster.GetAll();
        if (rosterIndex < 0 || rosterIndex >= members.Count)
        {
            Debug.LogWarning($"[TeamDetail] Invalid roster index {rosterIndex}", this);
            Clear();
            return;
        }

        var member = members[rosterIndex];
        ZyramonSpeciesData species = ZyramonPlayerRoster.FindSpecies(member.speciesId);
        if (species == null)
        {
            Debug.LogError("[TeamDetail] Species not found: " + member.speciesId, this);
            Clear();
            return;
        }
        int exp = Mathf.Max(0, member.totalExp);
        int level = ZyramonExperience.LevelFromTotal(exp);
        SetText(nameText, species.displayName);
        SetText(levelText, "Lv" + level);
        SetSprite(front, species.enemySprite);
        Sprite pane = species.element == Element.Fire ? fireBackground :
            species.element == Element.Water ? waterBackground :
            species.element == Element.Grass ? grassBackground : null;
        SetSprite(elementBackground, pane);
        if (hpFill != null)
        {
            hpFill.enabled = true;
            hpFill.transform.localScale = baseHpScale;
        }
        if (expFill != null)
        {
            int start = ZyramonExperience.TotalForLevel(level);
            int next = level >= 10 ? start : ZyramonExperience.TotalForLevel(level + 1);
            float fraction = level >= 10 ? 1f :
                Mathf.Clamp01((float)(exp - start) / Mathf.Max(1, next - start));
            expFill.enabled = true;
            UpdateExpFill(fraction);
        }

        SkillView[] views = { skill1, skill2, skill3, skill4 };
        for (int i = 0; i < views.Length; i++)
            DisplaySkill(views[i], species.GetSkill(i), level, i + 1);
        if (debugLogs)
            Debug.Log($"[TeamDetail] species={species.displayName}, level={level}, " +
                      $"EXP={exp}, element={species.element}", this);
    }

    // Keep the sprite's actual left edge stationary regardless of its pivot.
    // Sprite.bounds.min.x is measured in the sprite's local coordinates.
    private void UpdateExpFill(float fraction)
    {
        if (expFill == null) return;
        fraction = Mathf.Clamp01(fraction);

        float scaledX = baseExpScale.x * fraction;
        float spriteLeft = expFill.sprite != null ? expFill.sprite.bounds.min.x : 0f;
        Vector3 position = baseExpPosition;
        position.x += spriteLeft * (baseExpScale.x - scaledX);

        expFill.transform.localScale = new Vector3(
            scaledX, baseExpScale.y, baseExpScale.z);
        expFill.transform.localPosition = position;
    }

    private void DisplaySkill(SkillView view, ZyramonSkillDefinition skill, int level, int slot)
    {
        if (view == null) return;
        if (view.root != null) view.root.SetActive(skill != null);
        if (skill == null)
        {
            SetSprite(view.icon, null);
            SetText(view.name, "");
            SetText(view.description, "");
            SetText(view.unlockLevel, "");
            if (view.lockedOverlay != null) view.lockedOverlay.SetActive(false);
            return;
        }

        string skillName = showVietnameseSkillNames &&
            !string.IsNullOrWhiteSpace(skill.nameVietnamese)
            ? skill.nameVietnamese : skill.nameEnglish;
        string effect = skill.effectDescription ?? "";
        bool unlocked = skill.IsUnlocked(level);
        SetSprite(view.icon, skill.icon);

        // Txt_Ability displays name and effect; the Unlock Level TMP is reused
        // for damage once the skill becomes available.
        if (view.name != null && view.name != view.description)
        {
            SetText(view.name, skillName);
            SetText(view.description, effect);
        }
        else
        {
            SetText(view.description, skillName + "\n" + effect);
        }

        SetText(view.unlockLevel,
            unlocked ? "DMG: " + GetMaxDamage(skill) : "Unlock Lv" + skill.unlockLevel);
        if (view.lockedOverlay != null) view.lockedOverlay.SetActive(!unlocked);
        if (debugLogs)
            Debug.Log($"[TeamDetail][Skill {slot}] name={skillName}, maxDamage={GetMaxDamage(skill)}, " +
                      $"effect={effect}, text={(view.description != null ? view.description.name : "NULL")}, " +
                      $"icon={(view.icon != null ? view.icon.name : "NULL")}", this);
    }

    // The serialized damage field name can differ between data-script revisions.
    // Read the numeric field exposed by the actual skill definition, without
    // depending on an assumed C# member name such as `maxDamage`.
    private static string GetMaxDamage(ZyramonSkillDefinition skill)
    {
        if (skill == null) return "?";

        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic;

        Type type = skill.GetType();
        string[] preferred =
        {
            "maxDamageAtLevel10", "maxDamageAtLv10", "maxDamageLevel10",
            "maxDamage", "damageAtLevel10", "damageAtLv10",
            "maximumDamage", "damageMax", "baseDamage"
        };
        foreach (string candidate in preferred)
        {
            var field = type.GetField(candidate, flags);
            if (field != null && IsNumeric(field.FieldType))
                return Convert.ToString(field.GetValue(skill),
                    System.Globalization.CultureInfo.InvariantCulture);
            var prop = type.GetProperty(candidate, flags);
            if (prop != null && prop.GetIndexParameters().Length == 0 &&
                IsNumeric(prop.PropertyType))
                return Convert.ToString(prop.GetValue(skill, null),
                    System.Globalization.CultureInfo.InvariantCulture);
        }

        // Supports alternate serialized names such as damageAtMaxLevel.
        foreach (var field in type.GetFields(flags))
            if (field.Name.IndexOf("damage", StringComparison.OrdinalIgnoreCase) >= 0 &&
                field.Name.IndexOf("percent", StringComparison.OrdinalIgnoreCase) < 0 &&
                IsNumeric(field.FieldType))
                return Convert.ToString(field.GetValue(skill),
                    System.Globalization.CultureInfo.InvariantCulture);

        Debug.LogWarning("[TeamDetail] Cannot locate numeric damage field on " +
                         type.Name + ". Check ZyramonSkillDefinition source.");
        return "?";
    }

    private static bool IsNumeric(Type type) =>
        type == typeof(int) || type == typeof(float) ||
        type == typeof(double) || type == typeof(short);

    private void Clear()
    {
        SetSprite(front, null);
        SetSprite(elementBackground, null);
        SetText(nameText, "");
        SetText(levelText, "");
        SkillView[] views = { skill1, skill2, skill3, skill4 };
        for (int i = 0; i < views.Length; i++) DisplaySkill(views[i], null, 1, i + 1);
    }

    private static void SetText(TMP_Text target, string text)
    {
        if (target != null) target.text = text;
    }

    private static void SetSprite(SpriteRenderer target, Sprite sprite)
    {
        if (target == null) return;
        target.sprite = sprite;
        target.enabled = sprite != null;
    }
}
