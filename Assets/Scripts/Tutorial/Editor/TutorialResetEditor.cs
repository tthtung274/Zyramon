
#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class TutorialResetEditor
{
    // SOLID - SRP:
    // Công cụ reset dữ liệu thử nghiệm trong Unity Editor.
    // Không được đưa chức năng reset vào bản build.

    private const string TutorialKey =
        "Zyramon_TutorialProgress";

    // Reset riêng Tutorial.
    [MenuItem("Zyramon/Testing/Reset Tutorial")]
    public static void ResetTutorial()
    {
        PlayerPrefs.DeleteKey(TutorialKey);
        PlayerPrefs.Save();

        Debug.Log("[Zyramon] Tutorial reset successfully.");
    }

    // Reset Level và EXP của các Zyramon thuộc Player.
    [MenuItem("Zyramon/Testing/Reset Level and EXP")]
    public static void ResetLevelAndEXP()
    {
        int count = ResetPlayerExperience();

        PlayerPrefs.Save();

        Debug.Log(
            $"[Zyramon] Reset Level and EXP for {count} owned Zyramon IDs."
        );
    }

    // Reset toàn bộ tiến trình phục vụ việc test.
    [MenuItem("Zyramon/Testing/Reset All Test Progress")]
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(TutorialKey);

        int count = ResetPlayerExperience();

        PlayerPrefs.Save();

        Debug.Log(
            "[Zyramon] Reset completed: " +
            $"Tutorial + {count} Zyramon ownership IDs."
        );
    }

    private static int ResetPlayerExperience()
    {
        // HashSet tránh reset trùng khi nhiều Encounter
        // sử dụng cùng một ownershipId.
        HashSet<string> ids = new HashSet<string>();

        // Tìm tất cả BattleEncounterData asset trong Project.
        string[] guids = AssetDatabase.FindAssets(
            "t:BattleEncounterData"
        );

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            BattleEncounterData encounter =
                AssetDatabase.LoadAssetAtPath<BattleEncounterData>(
                    path
                );

            if (encounter == null)
                continue;

            // Chỉ Player có Level/EXP được lưu.
            // Enemy không sử dụng ownershipId để lưu EXP.
            AddOwner(ids, encounter.player);
            AddOwner(ids, encounter.playerReserve01);
            AddOwner(ids, encounter.playerReserve02);
        }

        foreach (string id in ids)
        {
            PlayerPrefs.DeleteKey(
                ZyramonExperience.Key(id)
            );
        }

        return ids.Count;
    }

    private static void AddOwner(
        HashSet<string> ids,
        BattleEncounterData.Entry entry)
    {
        if (entry == null ||
            entry.species == null ||
            string.IsNullOrWhiteSpace(entry.ownershipId))
        {
            return;
        }

        ids.Add(entry.ownershipId);
    }
}

#endif
