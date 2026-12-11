using System;
using System.Collections.Generic;
using UnityEngine;

// Persistent inventory. The UI and Catch system use this same API.
// SRP: only manages types (IDs) and quantities; no Sprite or scene references.
public static class ItemInventory
{
    public const string ZyraballId = "zyraball";
    public const int InitialZyraballs = 10;
    public const int MaxQuantity = 999999;
    private const string SaveKey = "Zyramon.ItemInventory.v1";

    [Serializable]
    private sealed class ItemStack
    {
        public string id;
        public int quantity;
    }

    [Serializable]
    private sealed class SaveData
    {
        public List<ItemStack> items = new List<ItemStack>();
    }

    public static event Action Changed;

    private static bool loaded;
    private static SaveData data;

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        string json = PlayerPrefs.GetString(SaveKey, "");

        if (!string.IsNullOrEmpty(json))
        {
            try { data = JsonUtility.FromJson<SaveData>(json); }
            catch (Exception ex) { Debug.LogWarning("[Items] Invalid save: " + ex.Message); }
        }
        if (data == null) data = new SaveData();
        if (data.items == null) data.items = new List<ItemStack>();

        // Create the starter inventory only when no inventory save exists.
        // An amount of 0 remains 0 on subsequent launches.
        if (string.IsNullOrEmpty(json))
        {
            data.items.Add(new ItemStack { id = ZyraballId, quantity = InitialZyraballs });
            Save();
        }
    }

    private static void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    private static ItemStack Find(string id)
    {
        return data.items.Find(x => x != null && x.id == id);
    }

    public static int GetQuantity(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return 0;
        EnsureLoaded();
        ItemStack stack = Find(itemId);
        return stack == null ? 0 : Mathf.Max(0, stack.quantity);
    }

    public static bool Has(string itemId, int quantity = 1)
    {
        return quantity > 0 && GetQuantity(itemId) >= quantity;
    }

    public static bool Add(string itemId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0) return false;
        EnsureLoaded();
        ItemStack stack = Find(itemId);
        if (stack == null)
        {
            stack = new ItemStack { id = itemId, quantity = 0 };
            data.items.Add(stack);
        }
        if (stack.quantity > MaxQuantity - quantity) return false;
        stack.quantity += quantity;
        Save();
        Changed?.Invoke();
        return true;
    }

    // Atomic check-and-decrement. Call only once a Catch throw is accepted.
    public static bool TryConsume(string itemId, int quantity = 1)
    {
        if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0) return false;
        EnsureLoaded();
        ItemStack stack = Find(itemId);
        if (stack == null || stack.quantity < quantity) return false;
        stack.quantity -= quantity;
        Save();
        Changed?.Invoke();
        return true;
    }

    // Returns every owned stack with a positive quantity, in save order.
    public static List<string> GetOwnedItemIds()
    {
        EnsureLoaded();
        List<string> result = new List<string>();
        foreach (ItemStack stack in data.items)
            if (stack != null && !string.IsNullOrWhiteSpace(stack.id) && stack.quantity > 0)
                result.Add(stack.id);
        return result;
    }

#if UNITY_EDITOR
    // Use explicitly from editor tests only; does not reset when opening Items.
    public static void ResetForTesting()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        loaded = false;
        data = null;
        EnsureLoaded();
        Changed?.Invoke();
        Debug.Log("[Items] Reset test inventory to 10 Zyraballs.");
    }

    [UnityEditor.MenuItem("Zyramon/Reset Zyraball (10)")]
    public static void ResetZyraballMenu()
    {
        ResetForTesting();
    }
#endif
}
