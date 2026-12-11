using System;
using System.Collections.Generic;
using UnityEngine;
using Zyramon.Data;

// SRP: persists owned Zyramon and their party ordering. No UI responsibilities.
public static class ZyramonPlayerRoster
{
    public const int MaxOwned = 9;
    private const string SaveKey = "Zyramon.PlayerRoster.v1";

    [Serializable]
    public class Member
    {
        public string ownershipId;
        public string speciesId;
        public int totalExp;
    }

    [Serializable]
    private class SaveData
    {
        public List<Member> members = new List<Member>();
    }

    private static SaveData Read()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json)) return new SaveData();
        try
        {
            var data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            if (data.members == null) data.members = new List<Member>();
            return data;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[Roster] Failed to read: " + exception.Message);
            return new SaveData();
        }
    }

    private static void Write(SaveData data)
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static List<Member> GetAll()
    {
        var members = Read().members;
        foreach (var member in members)
            member.totalExp = ZyramonExperience.LoadTotal(member.ownershipId, 1);
        if (members.Count > MaxOwned)
            members.RemoveRange(MaxOwned, members.Count - MaxOwned); // Display only; don't delete old saves.
        return members;
    }

    public static int Count => Mathf.Min(Read().members.Count, MaxOwned);

    // 0..2 are the battle slots; 3..8 are the storage slots.
    // Swap persists across scenes and application launches.
    public static bool Swap(int indexA, int indexB)
    {
        var data = Read();
        int count = Mathf.Min(data.members.Count, MaxOwned);
        if (indexA < 0 || indexB < 0 || indexA >= count || indexB >= count)
            return false;
        if (indexA == indexB) return false;
        (data.members[indexA], data.members[indexB]) =
            (data.members[indexB], data.members[indexA]);
        Write(data);
        return true;
    }

    public static bool AddCaught(ZyramonSpeciesData species, int level)
    {
        if (species == null || string.IsNullOrWhiteSpace(species.speciesId)) return false;
        var data = Read();
        if (data.members.Count >= MaxOwned) return false;
        string id = "caught_" + Guid.NewGuid().ToString("N");
        int exp = ZyramonExperience.TotalForLevel(Mathf.Clamp(level, 1, 10));
        data.members.Add(new Member { ownershipId = id, speciesId = species.speciesId, totalExp = exp });
        Write(data);
        ZyramonExperience.SaveTotal(id, exp);
        return true;
    }

    public static bool AddStarter(ZyramonSpeciesData species, int initialLevel = 3)
    {
        if (species == null || string.IsNullOrWhiteSpace(species.speciesId)) return false;
        var data = Read();
        if (data.members.Count >= MaxOwned) return false;
        const string id = "tutorial_starter_01";
        foreach (var member in data.members)
            if (member.ownershipId == id) return false;
        int exp = ZyramonExperience.TotalForLevel(Mathf.Clamp(initialLevel, 1, 10));
        data.members.Add(new Member { ownershipId = id, speciesId = species.speciesId, totalExp = exp });
        Write(data);
        ZyramonExperience.SaveTotal(id, exp);
        return true;
    }

    public static ZyramonSpeciesData FindSpecies(string speciesId)
    {
        if (string.IsNullOrEmpty(speciesId)) return null;
        foreach (var species in Resources.LoadAll<ZyramonSpeciesData>("ZyramonData"))
            if (species != null && species.speciesId == speciesId) return species;
        return null;
    }

#if UNITY_EDITOR
    public static void ResetForTesting()
    {
        foreach (var member in Read().members)
            PlayerPrefs.DeleteKey(ZyramonExperience.Key(member.ownershipId));
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }
#endif
}
