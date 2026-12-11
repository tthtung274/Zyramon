using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

// SRP: Map graph navigation and node press feedback.
// Dijkstra: each dot and node is one waypoint, allowing rerouting mid-lane.
// Sprite-only input: no Collider or UI Button required.
public sealed class MapNodeMovement : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private Transform mapNodeRoot;
    [SerializeField] private Transform main;
    [SerializeField] private Camera mapCamera;
    [SerializeField] private Transform startingNode;

    [Header("Movement")]
    [SerializeField] private float landingYOffset = 0.2f;
    [SerializeField, Min(0.05f)] private float jumpDuration = 0.22f;
    [SerializeField, Min(0f)] private float jumpHeight = 0.18f;
    [SerializeField, Min(1f)] private float maxTapMovement = 20f;

    [Header("Movement Sway")]
    [SerializeField, Range(0f, 30f)] private float swayAngle = 9f;
    [SerializeField, Min(0f)] private float swayCyclesPerJump = 1f;

    [Header("Node Press Scale")]
    [SerializeField, Range(0.5f, 1f)] private float pressedScale = 0.95f;

    [Header("Debug")]
    [SerializeField] private bool showLogs = true;

    private static readonly Regex NodePattern = new Regex(@"^N\d+[GFW]$", RegexOptions.IgnoreCase);
    private static readonly Regex LanePattern = new Regex(@"^(N\d+[GFW])_(N\d+[GFW])$", RegexOptions.IgnoreCase);

    // Every node and every lane dot gets its own graph vertex.
    // One graph edge always corresponds to one physical hop.
    private readonly Dictionary<string, Transform> waypoints =
        new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<string>> links =
        new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Transform> nodes =
        new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);

    private Transform pressedNodeSprite;
    private Vector3 pressedNodeOriginalScale;
    private string pressedNodeId;

    // Emitted only when travel ENDS on a named node (never while crossing it).
    public event Action<string> ArrivedAtNode;
    public string CurrentNodeId => currentWaypoint;

    private string currentWaypoint;
    private string destination;
    private Coroutine travel;
    private bool pointerDown;
    private Vector2 pointerStart;
    private Quaternion restingLocalRotation;

    private void Awake()
    {
        if (main != null) restingLocalRotation = main.localRotation;
        if (mapCamera == null) mapCamera = Camera.main;
        BuildGraph();
    }

    private void Start()
    {
        if (main == null || nodes.Count == 0) return;
        restingLocalRotation = main.localRotation;
        currentWaypoint = startingNode != null && nodes.ContainsKey(startingNode.name)
            ? startingNode.name : FindNearestNode(main.position);
        Log("Start at " + currentWaypoint + ". Main retains its initial position.");
    }

    [ContextMenu("Rebuild Node Graph")]
    public void BuildGraph()
    {
        waypoints.Clear();
        links.Clear();
        nodes.Clear();
        if (mapNodeRoot == null)
        {
            Debug.LogError("[MapNode] Assign MapNodeRoot.", this);
            return;
        }

        foreach (Transform child in mapNodeRoot)
        {
            if (!NodePattern.IsMatch(child.name)) continue;
            nodes[child.name] = child;
            AddWaypoint(child.name, child);
        }

        int laneCount = 0;
        foreach (Transform lane in mapNodeRoot)
        {
            Match match = LanePattern.Match(lane.name);
            if (!match.Success) continue;
            string a = match.Groups[1].Value;
            string b = match.Groups[2].Value;
            if (!nodes.ContainsKey(a) || !nodes.ContainsKey(b))
            {
                Debug.LogWarning("[MapNode] Missing endpoint for " + lane.name, lane);
                continue;
            }

            var dots = new List<Transform>();
            foreach (Transform child in lane.GetComponentsInChildren<Transform>(true))
            {
                if (child == lane || child.name.IndexOf("dot", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (child.GetComponent<SpriteRenderer>() != null) dots.Add(child);
            }
            Vector3 start = nodes[a].position;
            Vector3 direction = nodes[b].position - start;
            dots.Sort((x, y) => Vector3.Dot(x.position - start, direction)
                .CompareTo(Vector3.Dot(y.position - start, direction)));

            string previous = a;
            for (int i = 0; i < dots.Count; i++)
            {
                string dotId = lane.name + "::dot::" + i;
                AddWaypoint(dotId, dots[i]);
                Connect(previous, dotId);
                previous = dotId;
            }
            Connect(previous, b);
            laneCount++;
            Log(lane.name + " has " + dots.Count + " dot(s).");
        }
        Log("Graph: " + nodes.Count + " nodes, " + laneCount + " lanes, " + waypoints.Count + " waypoints.");
    }

    private void AddWaypoint(string id, Transform t)
    {
        waypoints[id] = t;
        links[id] = new List<string>();
    }

    private void Connect(string a, string b)
    {
        links[a].Add(b);
        links[b].Add(a);
    }

    private void Update()
    {
        // UI Settings disables new map interactions, not an existing travel coroutine.
        if (SplashSettingsUI.IsMapInputBlocked || GameScreenManager.IsMapInteractionBlocked)
        {
            ReleaseNodeVisual();
            pointerDown = false;
            return;
        }
        if (main == null || mapCamera == null) return;

        bool down = false, up = false;
        Vector2 screen = default;
        var touch = Touchscreen.current?.primaryTouch;
        if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
        {
            down = touch.press.wasPressedThisFrame;
            up = touch.press.wasReleasedThisFrame;
            screen = touch.position.ReadValue();
        }
        else if (Mouse.current != null)
        {
            down = Mouse.current.leftButton.wasPressedThisFrame;
            up = Mouse.current.leftButton.wasReleasedThisFrame;
            screen = Mouse.current.position.ReadValue();
        }

        if (down)
        {
            ReleaseNodeVisual();
            pointerDown = !IsOverUnityUI(screen);
            pointerStart = screen;
            if (pointerDown)
            {
                pressedNodeId = FindTappedNode(screen, out pressedNodeSprite);
                if (pressedNodeSprite != null)
                {
                    pressedNodeOriginalScale = pressedNodeSprite.localScale;
                    pressedNodeSprite.localScale = pressedNodeOriginalScale * pressedScale;
                }
            }
        }

        if (!up) return;

        string selectedOnDown = pressedNodeId;
        bool wasPointerDown = pointerDown;
        ReleaseNodeVisual(); // Restore immediately on finger/mouse release.
        pointerDown = false;

        if (!wasPointerDown || selectedOnDown == null ||
            IsOverUnityUI(screen) ||
            Vector2.Distance(pointerStart, screen) > maxTapMovement)
            return;

        string selectedOnUp = FindTappedNode(screen, out _);
        if (string.Equals(selectedOnDown, selectedOnUp, StringComparison.OrdinalIgnoreCase))
            SelectNode(selectedOnDown);
    }

    private void ReleaseNodeVisual()
    {
        if (pressedNodeSprite != null)
            pressedNodeSprite.localScale = pressedNodeOriginalScale;
        pressedNodeSprite = null;
        pressedNodeId = null;
    }

    private static bool IsOverUnityUI(Vector2 screen)
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null) return false;
        var pointer = new PointerEventData(eventSystem) { position = screen };
        var hits = new List<RaycastResult>();
        eventSystem.RaycastAll(pointer, hits);
        return hits.Count > 0;
    }

    private string FindTappedNode(Vector2 screen, out Transform visual)
    {
        string selected = null;
        visual = null;
        float nearestDepth = float.PositiveInfinity;
        foreach (var pair in nodes)
        {
            Transform circle = pair.Value.Find("node_0");
            if (circle == null) circle = pair.Value;
            foreach (var sr in circle.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (!sr.enabled || !sr.gameObject.activeInHierarchy || sr.sprite == null) continue;
                if (!ScreenHitsSprite(screen, sr, out float depth) || depth >= nearestDepth) continue;
                nearestDepth = depth;
                selected = pair.Key;
                // Scale only the visible sprite, never the parent node/marker.
                visual = sr.transform;
            }
        }
        return selected;
    }

    private void SelectNode(string selected)
    {
        if (string.IsNullOrEmpty(currentWaypoint))
            currentWaypoint = FindNearestNode(main.position);
        if (!waypoints.ContainsKey(selected) || !waypoints.ContainsKey(currentWaypoint)) return;

        // Reroute after finishing the current jump onto its next dot/node.
        destination = selected;
        Log("Destination changed to " + destination + " (current waypoint " + currentWaypoint + ")");
        if (travel == null) travel = StartCoroutine(Travel());
    }

    private bool ScreenHitsSprite(Vector2 screen, SpriteRenderer sr, out float depth)
    {
        depth = Vector3.Dot(sr.bounds.center - mapCamera.transform.position, mapCamera.transform.forward);
        if (depth <= 0f) return false;
        Vector3 p = mapCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        Bounds b = sr.bounds;
        return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
    }

    // Finds the next hop, not the whole journey. The next hop can change at every landing.
    private string FindNextWaypoint(string from, string to)
    {
        if (from.Equals(to, StringComparison.OrdinalIgnoreCase)) return null;
        if (!links.ContainsKey(from) || !links.ContainsKey(to)) return null;
        var queue = new Queue<string>();
        var previous = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        previous[from] = null;
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            string u = queue.Dequeue();
            if (u.Equals(to, StringComparison.OrdinalIgnoreCase)) break;
            foreach (string v in links[u])
            {
                if (previous.ContainsKey(v)) continue;
                previous[v] = u;
                queue.Enqueue(v);
            }
        }
        if (!previous.ContainsKey(to)) return null;
        string cursor = to;
        while (previous[cursor] != null &&
               !previous[cursor].Equals(from, StringComparison.OrdinalIgnoreCase))
            cursor = previous[cursor];
        return cursor;
    }

    private IEnumerator Travel()
    {
        while (!string.IsNullOrEmpty(destination))
        {
            string next = FindNextWaypoint(currentWaypoint, destination);
            if (next == null)
            {
                if (!currentWaypoint.Equals(destination, StringComparison.OrdinalIgnoreCase))
                    Debug.LogWarning("[MapNode] No path from " + currentWaypoint + " to " + destination, this);
                else
                {
                    // Supports starting Main offset from its declared starting node.
                    Vector3 p = waypoints[destination].position;
                    if (Vector2.Distance(main.position, new Vector2(p.x, p.y + landingYOffset)) > 0.05f)
                        yield return JumpTo(p);
                }
                destination = null;
                break;
            }

            // If the user taps another node during JumpTo, this hop completes
            // and the loop immediately re-routes from the landed dot/node.
            yield return JumpTo(waypoints[next].position);
            currentWaypoint = next;
        }
        if (!string.IsNullOrEmpty(currentWaypoint)) Log("Stopped at " + currentWaypoint);
        travel = null;
        if (!string.IsNullOrEmpty(currentWaypoint) && nodes.ContainsKey(currentWaypoint))
            ArrivedAtNode?.Invoke(currentWaypoint);
    }

    private IEnumerator JumpTo(Vector3 targetObjectPosition)
    {
        Vector3 start = main.position;
        Vector3 end = new Vector3(targetObjectPosition.x, targetObjectPosition.y + landingYOffset, start.z);
        float elapsed = 0f;
        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / jumpDuration);
            Vector3 p = Vector3.Lerp(start, end, t);
            p.y += jumpHeight * 4f * t * (1f - t);
            main.position = p;
            float angle = swayAngle * Mathf.Sin(t * Mathf.PI * 2f * swayCyclesPerJump);
            main.localRotation = restingLocalRotation * Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
        main.position = end;
        main.localRotation = restingLocalRotation;
    }

    private void OnDisable()
    {
        if (travel != null) { StopCoroutine(travel); travel = null; }
        ReleaseNodeVisual();
        if (main != null) main.localRotation = restingLocalRotation;
        destination = null;
        pointerDown = false;
    }

    private string FindNearestNode(Vector3 position)
    {
        string bestId = null;
        float best = float.PositiveInfinity;
        foreach (var pair in nodes)
        {
            float d = (pair.Value.position - position).sqrMagnitude;
            if (d < best) { best = d; bestId = pair.Key; }
        }
        return bestId;
    }

    private void Log(string message)
    {
        if (showLogs) Debug.Log("[MapNode] " + message, this);
    }
}
