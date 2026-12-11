using System;
using UnityEngine;

namespace Zyramon.Data
{
    public enum Element { Fire, Water, Grass, Neutral }
    public enum CombatRole { Attacker, Balanced, Tanker }
    public enum SkillEffect { Damage, NextAttackBuff, ActiveEnemyDamageDown, NextIncomingAttackMiss }

    [Serializable]
    public class ZyramonSkillDefinition
    {
        [Header("Identity")]
        public string nameEnglish;
        public string nameVietnamese;
        public Sprite icon;                 // Assign skill sprite here.

        [Header("Rules")]
        public Element element;             // Skill 1 must be Neutral.
        [Range(1, 10)] public int unlockLevel;
        [Min(0)] public int maxDamageAtLevel10;
        public SkillEffect effect;
        [Range(0, 100)] public int effectPercent;
        [TextArea] public string effectDescription;

        public bool IsUnlocked(int level) => level >= unlockLevel;
        public int DamageAtLevel(int level) => effect == SkillEffect.Damage
            ? ZyramonLevelScaling.Scale(maxDamageAtLevel10, level) : 0;
    }

    // ScriptableObject: immutable species template in normal gameplay.
    // SRP: holds species information only; battle execution belongs elsewhere.
    [CreateAssetMenu(fileName = "Zyramon_", menuName = "Zyramon/Species Data")]
    public sealed class ZyramonSpeciesData : ScriptableObject
    {
        [Header("Identity")]
        public string speciesId;            // Stable species identifier, not owned-monster ID.
        public string displayName;
        public string vietnameseAnimal;
        public Element element;
        public CombatRole role;
        public bool legendary;

        [Header("Sprites - assign manually")]
        public Sprite avatarSprite;
        public Sprite playerSprite;         // Back view, faces right in your art set.
        public Sprite enemySprite;          // Front view, faces left in your art set.

        [Header("Level 10 base stats")]
        [Min(1)] public int maxHPAtLevel10;

        [Header("Exactly four skills, unlock levels 1 / 2 / 4 / 7")]
        public ZyramonSkillDefinition[] skills = new ZyramonSkillDefinition[4];

        public int MaxHPAtLevel(int level) =>
            ZyramonLevelScaling.Scale(maxHPAtLevel10, level);

        public ZyramonSkillDefinition GetSkill(int index) =>
            skills != null && index >= 0 && index < skills.Length ? skills[index] : null;
    }
}
