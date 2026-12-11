using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Zyramon.Data;

// Owns map wild encounters only. No collider, Canvas or map-camera movement.
// A marker is consumed ONLY when the character stops on its node.
public sealed class MapWildEncounterManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform mapNodeRoot;
    [SerializeField] private MapNodeMovement movement;
    [SerializeField] private BattleWorldController battleWorld;
    [SerializeField] private BattleCameraController battleCamera;
    // Fixed hierarchy: N1G/marker_battle_0 and N1G/node_0.
    private const string MarkerChildName = "marker_battle_0";
    [Header("Marker batch")]
    [SerializeField, Range(4, 5)] private int minimumMarkers = 4;
    [SerializeField, Range(4, 5)] private int maximumMarkers = 5;
    [SerializeField, Range(0, 100)] private int legendaryChancePercent = 5;
    [Header("Battle backgrounds by NODE suffix")]
    [SerializeField] private Sprite grassBackground; // N1G, N2G...
    [SerializeField] private Sprite waterBackground; // N1W, N2W...
    [SerializeField] private Sprite fireBackground;  // N1F, N2F...
    [Header("Debug")]
    [SerializeField] private bool debugLogs;

    private sealed class Marker
    {
        public Transform node;
        public SpriteRenderer icon;
        public ZyramonSpeciesData species;
        public int level;
        public char region;
        public Vector3 baseLocalPosition;
    }

    private readonly Dictionary<string, Marker> active = new Dictionary<string, Marker>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SpriteRenderer> icons = new Dictionary<string, SpriteRenderer>(StringComparer.OrdinalIgnoreCase);
    private readonly List<Transform> validNodes = new List<Transform>();
    private readonly List<ZyramonSpeciesData> speciesPool = new List<ZyramonSpeciesData>();
    private readonly Dictionary<string, Vector3> baseMarkerPositions =
        new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);

    [Header("Marker idle animation")]
    [SerializeField, Min(0f)] private float markerFloatAmplitude = 0.05f;
    [SerializeField, Min(0.01f)] private float markerFloatCyclesPerSecond = 0.6f;
    [SerializeField, Range(0f, 0.4f)] private float markerEndpointHold = 0.16f;

    private string lastEncounterNodeId;
    private bool generated;
    private bool inEncounter;

    private void Awake()
    {
        if (movement == null) movement = FindFirstObjectByType<MapNodeMovement>();
        if (battleWorld == null) battleWorld = FindFirstObjectByType<BattleWorldController>(FindObjectsInactive.Include);
        if (battleCamera == null) battleCamera = FindFirstObjectByType<BattleCameraController>(FindObjectsInactive.Include);
        BuildNodeCache();
        speciesPool.AddRange(Resources.LoadAll<ZyramonSpeciesData>("ZyramonData"));
    }

    private void OnEnable()
    {
        if (movement != null) movement.ArrivedAtNode += OnArrived;
        if (battleWorld != null) battleWorld.BattleEscaped += OnBattleExited;
    }

    private void OnDisable()
    {
        if (movement != null) movement.ArrivedAtNode -= OnArrived;
        if (battleWorld != null) battleWorld.BattleEscaped -= OnBattleExited;
        HideMarkers();
        generated = false;
    }

    private void Update()
    {
        AnimateMarkers();
        // Keep tutorial encounter and starter selection completely untouched.
        if (generated || inEncounter || !TutorialProgressStore.IsIntroductionCompleted() ||
            ZyramonPlayerRoster.Count == 0) return;
        generated = true;
        GenerateBatch();
    }

    private void BuildNodeCache()
    {
        if (mapNodeRoot == null) return;
        foreach (Transform node in mapNodeRoot)
        {
            if (!TryRegion(node.name, out _)) continue;
            validNodes.Add(node);
            Transform found = node.Find(MarkerChildName);
            if (found == null)
            {
                foreach (Transform child in node.GetComponentsInChildren<Transform>(true))
                    if (child.name.Equals(MarkerChildName, StringComparison.OrdinalIgnoreCase)) { found = child; break; }
            }
            SpriteRenderer sr = found != null ? found.GetComponent<SpriteRenderer>() : null;
            if (sr != null)
            {
                sr.gameObject.SetActive(true); // Sprite only; preserve the node and its clickable circle.
                sr.enabled = false;
                icons[node.name] = sr;
                baseMarkerPositions[node.name] = sr.transform.localPosition;
            }
            else Debug.LogWarning("[WildMap] " + node.name + " is missing child SpriteRenderer '" + MarkerChildName + "'. No marker is instantiated.", node);
        }
    }

    private static bool TryRegion(string name, out char region)
    {
        region = '\0';
        if (string.IsNullOrEmpty(name) || name[0] != 'N' || name.Length < 3) return false;
        region = char.ToUpperInvariant(name[name.Length - 1]);
        if (region != 'G' && region != 'W' && region != 'F') return false;
        for (int i = 1; i < name.Length - 1; i++) if (!char.IsDigit(name[i])) return false;
        return true;
    }

    private static object ReadMember(object obj, params string[] names)
    {
        if (obj == null) return null;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        Type t = obj.GetType();
        foreach (string name in names)
        {
            FieldInfo f = t.GetField(name, flags);
            if (f != null) return f.GetValue(obj);
            PropertyInfo p = t.GetProperty(name, flags);
            if (p != null && p.GetIndexParameters().Length == 0) return p.GetValue(obj);
        }
        return null;
    }

    private static bool IsLegendary(ZyramonSpeciesData s)
    {
        object value = ReadMember(s, "legendary", "isLegendary", "IsLegendary");
        if (value is bool b) return b;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (var field in s.GetType().GetFields(flags))
            if (field.FieldType == typeof(bool) && field.Name.IndexOf("legendary", StringComparison.OrdinalIgnoreCase) >= 0)
                return (bool)field.GetValue(s);
        return false;
    }

    private static bool MatchesRegion(ZyramonSpeciesData s, char region)
    {
        object value = ReadMember(s, "element", "Element");
        if (value == null)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var field in s.GetType().GetFields(flags))
                if (field.Name.IndexOf("element", StringComparison.OrdinalIgnoreCase) >= 0)
                { value = field.GetValue(s); break; }
        }
        if (value == null) return false;
        string name = value.ToString();
        return region == 'G' ? name == "Grass" : region == 'W' ? name == "Water" : name == "Fire";
    }

    private int HighestOwnedLevel()
    {
        int highest = 1;
        foreach (var member in ZyramonPlayerRoster.GetAll())
            if (member != null) highest = Mathf.Max(highest, ZyramonExperience.LevelFromTotal(member.totalExp));
        return highest;
    }

    [ContextMenu("Regenerate Markers")]
    public void GenerateBatch()
    {
        HideMarkers();
        if (inEncounter || validNodes.Count == 0 || speciesPool.Count == 0) return;
        var candidates = new List<Transform>();
        string occupiedNode = movement != null ? movement.CurrentNodeId : null;
        foreach (Transform node in validNodes)
        {
            if (!icons.ContainsKey(node.name)) continue;
            // Never spawn at Main's current stop or the node of the previous battle.
            if (string.Equals(node.name, occupiedNode, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(node.name, lastEncounterNodeId, StringComparison.OrdinalIgnoreCase))
                continue;
            TryRegion(node.name, out char region);
            bool anyNormal = false;
            foreach (var s in speciesPool)
                if (s != null && !IsLegendary(s) && MatchesRegion(s, region)) { anyNormal = true; break; }
            if (anyNormal) candidates.Add(node);
        }
        // Randomize node positions without repeats.
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }
        int count = Mathf.Min(candidates.Count, UnityEngine.Random.Range(minimumMarkers, maximumMarkers + 1));
        int highest = HighestOwnedLevel();
        int ownedCount = ZyramonPlayerRoster.Count;
        for (int i = 0; i < count; i++)
        {
            var node = candidates[i];
            TryRegion(node.name, out char region);
            var normal = new List<ZyramonSpeciesData>();
            var legendary = new List<ZyramonSpeciesData>();
            foreach (var s in speciesPool)
            {
                if (s == null || !MatchesRegion(s, region)) continue;
                (IsLegendary(s) ? legendary : normal).Add(s);
            }
            bool chooseLegendary = legendary.Count > 0 && UnityEngine.Random.Range(0, 100) < legendaryChancePercent;
            var pool = chooseLegendary ? legendary : normal;
            if (pool.Count == 0) continue;
            ZyramonSpeciesData species = pool[UnityEngine.Random.Range(0, pool.Count)];
            bool rare = IsLegendary(species);
            // Solo: normal wild level varies from highest-2 to highest+1.
            // 2+ owned: normal wild level is highest+2.
            // Legendary: always highest+3 before the level-10 cap.
            int requestedLevel = rare
                ? highest + 3
                : ownedCount >= 2
                    ? highest + 2
                    : UnityEngine.Random.Range(highest - 2, highest + 2);
            int level = Mathf.Clamp(requestedLevel, 1, 10);
            var marker = new Marker { node = node, icon = icons[node.name], species = species, level = level, region = region };
            marker.icon.enabled = true;
            marker.baseLocalPosition = baseMarkerPositions[node.name];
            marker.icon.transform.localPosition = marker.baseLocalPosition;
            active[node.name] = marker;
            if (debugLogs) Debug.Log($"[WildMap] {node.name}: {species.displayName} Lv{level}, legendary={rare}", node);
        }
        generated = true;
        if (debugLogs)
            Debug.Log($"[WildMap] Generated {active.Count} markers. Owned={ownedCount}, highestLv={highest}; normalSolo=[{Mathf.Clamp(highest - 2, 1, 10)}..{Mathf.Clamp(highest + 1, 1, 10)}], normalParty={Mathf.Clamp(highest + 2, 1, 10)}, legendary={Mathf.Clamp(highest + 3, 1, 10)}", this);
    }

    private void AnimateMarkers()
    {
        if (active.Count == 0) return;
        // Full cycle: hold at top -> ease down -> hold at bottom -> ease up.
        // SmoothStep makes the marker slow down naturally near both extremes.
        float phase = Mathf.Repeat(Time.time * markerFloatCyclesPerSecond, 1f);
        float halfHold = markerEndpointHold;
        float offsetNormalized;
        if (phase < halfHold)
        {
            offsetNormalized = 1f; // upper peak
        }
        else if (phase < 0.5f)
        {
            float t = Mathf.InverseLerp(halfHold, 0.5f, phase);
            t = t * t * (3f - 2f * t);
            offsetNormalized = Mathf.Lerp(1f, -1f, t);
        }
        else if (phase < 0.5f + halfHold)
        {
            offsetNormalized = -1f; // lower trough
        }
        else
        {
            float t = Mathf.InverseLerp(0.5f + halfHold, 1f, phase);
            t = t * t * (3f - 2f * t);
            offsetNormalized = Mathf.Lerp(-1f, 1f, t);
        }
        float offsetY = offsetNormalized * markerFloatAmplitude;
        foreach (Marker marker in active.Values)
        {
            if (marker.icon == null || !marker.icon.enabled) continue;
            marker.icon.transform.localPosition = marker.baseLocalPosition + Vector3.up * offsetY;
        }
    }

    private void HideMarkers()
    {
        foreach (var pair in icons)
        {
            SpriteRenderer icon = pair.Value;
            if (icon == null) continue;
            if (baseMarkerPositions.TryGetValue(pair.Key, out Vector3 original))
                icon.transform.localPosition = original;
            icon.enabled = false;
        }
        active.Clear();
    }

    private void OnArrived(string nodeId)
    {
        if (inEncounter || !TutorialProgressStore.IsIntroductionCompleted() ||
            !active.TryGetValue(nodeId, out var marker)) return;
        if (battleWorld == null || battleCamera == null) return;
        active.Remove(nodeId);
        marker.icon.enabled = false;
        marker.icon.transform.localPosition = marker.baseLocalPosition;
        inEncounter = true;
        HideMarkers();
        Sprite background = marker.region == 'G' ? grassBackground : marker.region == 'W' ? waterBackground : fireBackground;
        if (!battleWorld.StartWildEncounter(marker.species, marker.level, background))
        {
            inEncounter = false;
            generated = false;
            return;
        }
        lastEncounterNodeId = nodeId;
        battleCamera.EnterBattle();
    }

    private void OnBattleExited()
    {
        if (!inEncounter) return;
        // This component initiated the battle, so it owns the exit transition.
        battleCamera.ExitBattle();
        inEncounter = false;
        generated = false;
    }
}
