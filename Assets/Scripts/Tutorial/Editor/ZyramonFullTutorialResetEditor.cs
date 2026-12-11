#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Editor-only test tool. Does not touch Music/Sound/Language settings.
public static class ZyramonFullTutorialResetEditor
{
    [MenuItem("Zyramon/Testing/Reset Tutorial and Player Roster")]
    public static void Reset()
    {
        PlayerPrefs.DeleteKey("Zyramon_TutorialProgress");
        ZyramonPlayerRoster.ResetForTesting();
        PlayerPrefs.Save();
        Debug.Log("[Zyramon] Tutorial and player roster reset. Encounter-level test data with other ownership IDs is unchanged.");
    }
}
#endif
