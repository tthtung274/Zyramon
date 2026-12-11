#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Zyramon.Data;

// Generates a genuine Unity .asset with the project's existing BattleEncounterData type.
// Run once; battle fills player/enemy entries on a temporary runtime clone.
public static class CreateNormalEncounterAsset
{
    [MenuItem("Zyramon/Create Normal Encounter Asset")]
    private static void Create()
    {
        const string directory = "Assets/Resources/ZyramonData";
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(directory))
            AssetDatabase.CreateFolder("Assets/Resources", "ZyramonData");
        string path = AssetDatabase.GenerateUniqueAssetPath(directory + "/NormalEncounter.asset");
        var asset = ScriptableObject.CreateInstance<BattleEncounterData>();
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
        Debug.Log("[WildBattle] Normal Encounter asset created at " + path);
    }
}
#endif
