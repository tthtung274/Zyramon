#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Zyramon.Data;

// Editor factory: creates 18 editable ScriptableObject assets, keeping sprites assigned
// on existing assets. Does not implement battle logic, cooldown, or owned-monster IDs.
public static class ZyramonDataGenerator
{
    private const string Folder = "Assets/Resources/ZyramonData";

    private sealed class SkillRow
    {
        public readonly string English, Vietnamese;
        public readonly int Damage;
        public readonly SkillEffect Effect;
        public readonly int Percent;
        public SkillRow(string en, string vi, int damage, SkillEffect effect = SkillEffect.Damage, int percent = 0)
        { English = en; Vietnamese = vi; Damage = damage; Effect = effect; Percent = percent; }
    }

    private sealed class SpeciesRow
    {
        public readonly string Name, Animal;
        public readonly Element Element;
        public readonly CombatRole Role;
        public readonly bool Legendary;
        public readonly int HP;
        public readonly SkillRow[] Skills;
        public SpeciesRow(string name, string animal, Element element, CombatRole role, int hp, bool legendary, params SkillRow[] skills)
        { Name = name; Animal = animal; Element = element; Role = role; HP = hp; Legendary = legendary; Skills = skills; }
    }

    private static SkillRow D(string en, string vi, int dmg) => new SkillRow(en, vi, dmg);
    private static SkillRow B(string en, string vi, int pct) => new SkillRow(en, vi, 0, SkillEffect.NextAttackBuff, pct);
    private static SkillRow W(string en, string vi, int pct) => new SkillRow(en, vi, 0, SkillEffect.ActiveEnemyDamageDown, pct);
    private static SkillRow M(string en, string vi) => new SkillRow(en, vi, 0, SkillEffect.NextIncomingAttackMiss, 100);

    private static readonly SpeciesRow[] Roster = {
        new SpeciesRow("Flarex","Cáo", Element.Fire, CombatRole.Attacker,105,false,
            D("Scratch","Cào",20), D("Ember","Tia Lửa",24), B("Blaze Rush","Hỏa Tốc",20), D("Flame Claw","Vuốt Lửa",34)),
        new SpeciesRow("Tigron","Hổ", Element.Fire, CombatRole.Attacker,115,false,
            D("Scratch","Cào",22), D("Burning Coal","Than Hồng",26), B("Tiger Fury","Cuồng Hổ",25), D("Inferno Fang","Hổ Diệm Trảo",37)),
        new SpeciesRow("Pyrolion","Sư tử", Element.Fire, CombatRole.Attacker,125,false,
            D("Scratch","Cào",23), D("Heat Wave","Hơi Nóng",27), B("Royal Flame","Uy Quyền",30), D("Lion Inferno","Sư Tử Hỏa",39)),
        new SpeciesRow("Ignispike","Nhím", Element.Fire, CombatRole.Balanced,135,false,
            D("Tackle","Húc",18), D("Burning Coal","Than Hồng",22), D("Fire Spikes","Gai Lửa",26), D("Spiked Inferno","Bão Gai Lửa",33)),
        new SpeciesRow("Magmillo","Tê tê", Element.Fire, CombatRole.Tanker,170,false,
            D("Tail Whip","Quất Đuôi",14), D("Heat Wave","Hơi Nóng",17), D("Magma Armor","Giáp Nham",20), D("Lava Roll","Lăn Dung Nham",26)),
        new SpeciesRow("Ignarion","Phượng hoàng", Element.Fire, CombatRole.Attacker,195,true,
            D("Peck","Mổ",25), D("Ember","Tia Lửa",30), D("Phoenix Blaze","Phượng Viêm",37), D("Heavenly Inferno","Thiên Hỏa",46)),
        new SpeciesRow("Quaxel","Vịt", Element.Water, CombatRole.Balanced,125,false,
            D("Peck","Mổ",17), D("Bubble Burst","Bong Bóng",21), W("Weakening Bubble","Bọt Yếu",20), D("Wave Dance","Vũ Điệu Sóng",31)),
        new SpeciesRow("Aquatter","Rái cá", Element.Water, CombatRole.Attacker,110,false,
            D("Scratch","Cào",21), D("Water Jet","Tia Nước",25), D("Aqua Claw","Vuốt Thủy",29), D("Hydro Strike","Thủy Kích",36)),
        new SpeciesRow("Dolphinix","Cá heo", Element.Water, CombatRole.Attacker,115,false,
            D("Tail Whip","Quất Đuôi",22), D("Wave Splash","Sóng Vỗ",26), D("Wave Dash","Lướt Sóng",31), D("Tidal Rush","Thủy Triều",38)),
        new SpeciesRow("Buffaloam","Trâu nước", Element.Water, CombatRole.Tanker,175,false,
            D("Tackle","Húc",15), D("Wave Splash","Sóng Vỗ",18), W("Water Pressure","Áp Lực Nước",25), D("Aqua Charge","Thủy Ngưu Xung Kích",27)),
        new SpeciesRow("Crabast","Cua", Element.Water, CombatRole.Tanker,160,false,
            D("Scratch","Cào",14), D("Water Jet","Tia Nước",17), W("Crushing Grip","Kìm Thủy",30), D("Ocean Crusher","Kẹp Đại Dương",25)),
        new SpeciesRow("Thaloryn","Cá voi", Element.Water, CombatRole.Tanker,220,true,
            D("Tail Whip","Quất Đuôi",17), D("Wave Splash","Sóng Vỗ",21), D("Ocean Quake","Hải Chấn",25), D("Great Deluge","Đại Hồng Thủy",32)),
        new SpeciesRow("Leafawn","Hươu", Element.Grass, CombatRole.Balanced,125,false,
            D("Tackle","Húc",17), D("Vine Whip","Dây Leo",21), M("Forest Mist","Sương Rừng"), D("Nature Charge","Lộc Linh Kích",31)),
        new SpeciesRow("Camoleaf","Tắc kè hoa", Element.Grass, CombatRole.Balanced,130,false,
            D("Tail Whip","Quất Đuôi",18), D("Razor Leaf","Lá Sắc",22), D("Thorn Tongue","Lưỡi Gai",26), D("Camouflage Strike","Rừng Ngụy Trang",33)),
        new SpeciesRow("Owleaf","Cú mèo", Element.Grass, CombatRole.Attacker,110,false,
            D("Peck","Mổ",21), D("Razor Leaf","Lá Sắc",25), M("Phantom Leaves","Ảo Diệp"), D("Leaf Tempest","Vũ Bão Lá",36)),
        new SpeciesRow("Mosshell","Rùa", Element.Grass, CombatRole.Tanker,175,false,
            D("Tackle","Húc",14), D("Vine Whip","Dây Leo",17), D("Moss Shield","Mai Rêu",20), D("Forest Quake","Địa Mộc Chấn",25)),
        new SpeciesRow("Thornoc","Tê giác", Element.Grass, CombatRole.Tanker,165,false,
            D("Tackle","Húc",15), D("Thorn Shot","Gai Nhọn",18), M("Thorn Dust","Bụi Gai"), D("Thorn Rampage","Tê Giác Gai",27)),
        new SpeciesRow("Sylvora","Sao la", Element.Grass, CombatRole.Balanced,205,true,
            D("Tackle","Húc",21), D("Thorn Shot","Gai Nhọn",25), D("Spirit Forest","Linh Mộc",30), D("Nature's Wrath","Thiên Nhiên Thịnh Nộ",38))
    };

    [MenuItem("Zyramon/Data/Create Missing 18 Species Assets")]
    public static void CreateMissingAssets()
    {
        EnsureFolders();
        int created = 0;
        foreach (SpeciesRow row in Roster)
        {
            string path = Folder + "/" + row.Name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<ZyramonSpeciesData>(path) != null)
                continue; // Never overwrite manually assigned sprites/data.

            var data = ScriptableObject.CreateInstance<ZyramonSpeciesData>();
            data.speciesId = row.Name.ToLowerInvariant();
            data.displayName = row.Name;
            data.vietnameseAnimal = row.Animal;
            data.element = row.Element;
            data.role = row.Role;
            data.legendary = row.Legendary;
            data.maxHPAtLevel10 = row.HP;
            data.skills = new ZyramonSkillDefinition[4];
            int[] unlockLevels = { 1, 2, 4, 7 };
            for (int i = 0; i < 4; ++i)
            {
                var source = row.Skills[i];
                data.skills[i] = new ZyramonSkillDefinition
                {
                    nameEnglish = source.English,
                    nameVietnamese = source.Vietnamese,
                    unlockLevel = unlockLevels[i],
                    element = i == 0 ? Element.Neutral : row.Element,
                    maxDamageAtLevel10 = source.Damage,
                    effect = source.Effect,
                    effectPercent = source.Percent,
                    effectDescription = Description(source)
                };
            }
            AssetDatabase.CreateAsset(data, path);
            created++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Zyramon] Created {created} new species assets in {Folder}. Existing assets were left untouched.");
    }

    private static string Description(SkillRow row)
    {
        switch (row.Effect)
        {
            case SkillEffect.NextAttackBuff: return $"Next damaging attack +{row.Percent}% damage. Not stackable.";
            case SkillEffect.ActiveEnemyDamageDown: return $"Immediately reduce CURRENT active opponent's damage by {row.Percent}%. Does not affect reserves. Duration to be implemented in battle logic.";
            case SkillEffect.NextIncomingAttackMiss: return "Opponent's next attempted attack is guaranteed to miss (no damage).";
            default: return "Direct damage, scaled by level.";
        }
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Resources", "ZyramonData");
    }
}
#endif
