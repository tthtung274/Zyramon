using System;
using System.Collections.Generic;
using UnityEngine;
using Zyramon.Data;

// OOP: Runtime instance is distinct from the shared ScriptableObject species template.
// SRP: Pure battle state, damage calculations, cooldowns and enemy decision-making.
public sealed class BattleUnit
{
    public readonly ZyramonSpeciesData Species;
    public readonly int Level;
    public readonly int MaxHP;
    public int HP { get; private set; }
    public float NextAttackMultiplier { get; private set; } = 1f;
    public float OutgoingMultiplier { get; private set; } = 1f;
    public int OutgoingDebuffAttacksLeft { get; private set; }
    public bool DodgeNextAttack { get; private set; }
    private readonly int[] cooldowns = new int[4];

    public bool IsAlive => HP > 0;
    public Element Element => Species.element;

    public BattleUnit(ZyramonSpeciesData species, int level)
    {
        Species = species ?? throw new ArgumentNullException(nameof(species));
        Level = Mathf.Clamp(level, 1, 10);
        MaxHP = species.MaxHPAtLevel(Level);
        HP = MaxHP;
    }

    public ZyramonSkillDefinition Skill(int index) => Species.GetSkill(index);
    public bool IsUnlocked(int index) => Skill(index)?.IsUnlocked(Level) ?? false;
    public bool IsReady(int index) => IsAlive && IsUnlocked(index) && cooldowns[index] == 0;
    public int Cooldown(int index) => index >= 0 && index < 4 ? cooldowns[index] : 0;

    // Cooldown semantics: Skill 3 waits exactly one future OWN turn;
    // Skill 4 waits randomly one or two future OWN turns.
    // At use set 2 or 2..3; decrement at the BEGINNING of each subsequent own turn.
    public void StartOwnTurn()
    {
        for (int i = 0; i < cooldowns.Length; i++)
            if (cooldowns[i] > 0) cooldowns[i]--;
    }

    public void MarkUsed(int index)
    {
        if (index == 2) cooldowns[index] = 2;
        if (index == 3) cooldowns[index] = UnityEngine.Random.Range(2, 4);
    }

    public void ReceiveDamage(int damage) => HP = Mathf.Max(0, HP - Mathf.Max(0, damage));
    public void SetHP(int hp) => HP = Mathf.Clamp(hp, 0, MaxHP);
    public void ResetOnBench()
    {
        // Debuffs target the active monster only; switching out clears the debuff.
        OutgoingMultiplier = 1f;
        OutgoingDebuffAttacksLeft = 0;
    }

    public void ApplyBuff(int percent) => NextAttackMultiplier = 1f + percent / 100f;
    public void ApplyDebuff(int percent, int attacks = 2)
    {
        OutgoingMultiplier = 1f - percent / 100f;
        OutgoingDebuffAttacksLeft = attacks;
    }
    public void ApplyDodge() => DodgeNextAttack = true;
    public bool ConsumeDodge()
    {
        if (!DodgeNextAttack) return false;
        DodgeNextAttack = false;
        return true;
    }
    public void ConsumeOutgoingAfterDamageSkill()
    {
        NextAttackMultiplier = 1f;
        if (OutgoingDebuffAttacksLeft > 0 && --OutgoingDebuffAttacksLeft == 0)
            OutgoingMultiplier = 1f;
    }
}

public struct BattleActionResult
{
    public int damage;
    public bool missed;
    public int effectiveness; // 1=strong, -1=weak, 0=neutral
    public SkillEffect effect;
    // Flags produced when a DAMAGE skill resolves (never when casting a status skill).
    public bool boostedHit;  // Attacker consumed a damage buff and landed the hit.
    public bool weakenedHit; // Attacker dealt damage while under a damage debuff.
    public bool reflectedHit; // Legacy compatibility flag: defender Dodged (attacker MISSED).
}

public static class BattleCombatRules
{
    // User rule: Fire > Grass > Water > Fire; only elemental attacks benefit.
    public static int Effectiveness(Element attack, Element defender)
    {
        if (attack == Element.Neutral || attack == defender) return 0;
        if ((attack == Element.Fire && defender == Element.Grass) ||
            (attack == Element.Grass && defender == Element.Water) ||
            (attack == Element.Water && defender == Element.Fire)) return 1;
        if ((defender == Element.Fire && attack == Element.Grass) ||
            (defender == Element.Grass && attack == Element.Water) ||
            (defender == Element.Water && attack == Element.Fire)) return -1;
        return 0;
    }

    // Round positive values with .5 rounded up, matching ZyramonLevelScaling.
    private static int RoundDamage(float value) => Mathf.Max(1, Mathf.FloorToInt(value + 0.5f));

    public static int PredictDamage(BattleUnit attacker, BattleUnit defender, ZyramonSkillDefinition skill)
    {
        if (skill == null || skill.effect != SkillEffect.Damage) return 0;
        int relation = Effectiveness(skill.element, defender.Element);
        float type = relation == 1 ? 1.30f : relation == -1 ? 0.80f : 1f;
        return RoundDamage(skill.DamageAtLevel(attacker.Level) * type *
                           attacker.NextAttackMultiplier * attacker.OutgoingMultiplier);
    }

    public static BattleActionResult Use(BattleUnit attacker, BattleUnit defender, int index)
    {
        var result = new BattleActionResult();
        if (!attacker.IsReady(index)) return result;
        var skill = attacker.Skill(index);
        result.effect = skill.effect;
        attacker.MarkUsed(index);
        switch (skill.effect)
        {
            case SkillEffect.NextAttackBuff:
                attacker.ApplyBuff(skill.effectPercent);
                break;
            case SkillEffect.ActiveEnemyDamageDown:
                defender.ApplyDebuff(skill.effectPercent, 2);
                break;
            case SkillEffect.NextIncomingAttackMiss:
                attacker.ApplyDodge();
                break;
            case SkillEffect.Damage:
                result.effectiveness = Effectiveness(skill.element, defender.Element);
                // Capture the active effects BEFORE ConsumeOutgoingAfterDamageSkill()
                // clears or decrements them. Only a landed attack displays
                // Boosted Hit / Weakened. A dodge produces Miss on the ATTACKER.
                bool boosted = attacker.NextAttackMultiplier > 1f;
                bool weakened = attacker.OutgoingMultiplier < 1f;
                result.missed = defender.ConsumeDodge();
                result.reflectedHit = result.missed;
                if (!result.missed)
                {
                    result.boostedHit = boosted;
                    result.weakenedHit = weakened;
                    result.damage = PredictDamage(attacker, defender, skill);
                    defender.ReceiveDamage(result.damage);
                }
                // Damage skill uses the buff/debuff even when the attack misses.
                attacker.ConsumeOutgoingAfterDamageSkill();
                break;
        }
        return result;
    }

    // Up to three slots. Skills 1/2 are allowed to repeat when special skills
    // are on cooldown. With 4 ready skills, pick 3 without duplication.
    public static int[] RollPlayerSlots(BattleUnit unit)
    {
        var candidates = new List<int>();
        for (int i = 0; i < 4; i++) if (unit.IsReady(i)) candidates.Add(i);
        if (candidates.Count == 0) return Array.Empty<int>();
        if (candidates.Count > 3)
        {
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                int tmp = candidates[i]; candidates[i] = candidates[j]; candidates[j] = tmp;
            }
            candidates.RemoveRange(3, candidates.Count - 3);
        }
        else if (candidates.Count < 3 && unit.IsReady(0) && unit.IsReady(1))
        {
            // Extra slots can duplicate basic attacks, even while 3/4 recharge.
            while (candidates.Count < 3)
                candidates.Add(UnityEngine.Random.value < .5f ? 0 : 1);
        }
        // For Lv1 only Skill1; Lv2-3 may use 1/2 (without needing 3 slots).
        if (unit.Level < 4) candidates.RemoveRange(Mathf.Min(2, candidates.Count), Mathf.Max(0, candidates.Count - 2));
        return candidates.ToArray();
    }

    // AI: maximize expected impact, not merely maximum printed damage.
    // A finishing blow wins immediately. Avoid refreshing already active effects.
    public static int ChooseEnemySkill(BattleUnit self, BattleUnit foe)
    {
        int choice = -1;
        float best = float.NegativeInfinity;
        int bestAttack = 0;
        for (int i = 0; i < 4; i++)
            if (self.IsReady(i) && self.Skill(i).effect == SkillEffect.Damage)
                bestAttack = Mathf.Max(bestAttack, PredictDamage(self, foe, self.Skill(i)));
        for (int i = 0; i < 4; i++)
        {
            if (!self.IsReady(i)) continue;
            var skill = self.Skill(i);
            float value = 0f;
            switch (skill.effect)
            {
                case SkillEffect.Damage:
                    value = foe.DodgeNextAttack ? 0f : PredictDamage(self, foe, skill);
                    if (value >= foe.HP) value += 10000f;
                    break;
                case SkillEffect.NextAttackBuff:
                    value = self.NextAttackMultiplier > 1f ? -100f : bestAttack * skill.effectPercent / 100f * 1.5f;
                    break;
                case SkillEffect.ActiveEnemyDamageDown:
                    value = foe.OutgoingDebuffAttacksLeft > 0 ? -100f :
                        Mathf.Min(foe.MaxHP * .15f, 20f) * skill.effectPercent / 25f;
                    break;
                case SkillEffect.NextIncomingAttackMiss:
                    value = self.DodgeNextAttack ? -100f :
                        Mathf.Min(foe.MaxHP * .22f, 35f);
                    break;
            }
            // Avoid deterministic order on equal alternatives.
            value += UnityEngine.Random.Range(0f, .02f);
            if (value > best) { best = value; choice = i; }
        }
        return choice;
    }
}
