using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Open-world streaming and minimap.
/// Sections are either child GameObjects (toggled active) or additive scenes (loaded/unloaded)
/// based on player distance with hysteresis. The minimap is a top-down orthographic camera
/// rendering to a RenderTexture, with UI markers for the player, police and custom targets.
/// </summary>
public class MapManager : MonoBehaviour
{
    [Serializable]
    public class MapSection
    {
        public string name = "Section";
        [Tooltip("Scene object root for this section (toggled active).")]
        public GameObject root;
        [Tooltip("Additive scene name (must be in Build Settings). Used if root is null.")]
        public string sceneName;
        public Bounds bounds = new Bounds(Vector3.zero, new Vector3(200f, 50f, 200f));
        [Tooltip("Always loaded (e.g. the city hub).")]
        public bool alwaysLoaded;

        [NonSerialized] public bool loaded;
        [NonSerialized] public bool busy;
    }

    public class Marker
    {
        public Transform target;
        public RectTransform icon;
        public bool clampToEdge;
        public bool rotateWithTarget;
    }

    public static MapManager Instance { get; private set; }

    [Header("Streaming")]
    public Transform player;
    public List<MapSection> sections = new List<MapSection>();
    [Tooltip("Children of this transform become sections automatically if the list is empty.")]
    public Transform autoSectionRoot;
    public float loadDistance = 180f;
    public float unloadHysteresis = 40f;
    public float checkInterval = 0.5f;
    [Tooltip("Rebuild NavMeshSurfaces after a section is loaded.")]
    public bool rebuildNavMeshOnLoad = true;

    [Header("Minimap")]
    public Camera minimapCamera;
    public RawImage minimapImage;
    public int minimapResolution = 256;
    public float minimapHeight = 150f;
    public float minimapSizeOnFoot = 45f;
    public float minimapSizeInVehicle = 90f;
    public bool rotateWithCamera = true;
    public Color playerMarkerColor = Color.white;
    public Color policeMarkerColor = new Color(0.2f, 0.4f, 1f);
    public Color enemyMarkerColor = Color.red;
    public Color vehicleMarkerColor = new Color(0.4f, 0.9f, 0.4f);

    public event Action<MapSection> OnSectionLoaded;
    public event Action<MapSection> OnSectionUnloaded;

    RenderTexture minimapRT;
    Coroutine checkRoutine;
    readonly List<Marker> markers = new List<Marker>();
    readonly Dictionary<Transform, Marker> autoMarkers = new Dictionary<Transform, Marker>();
    Marker playerMarker;
    PlayerController playerController;
    Sprite markerSprite, arrowSprite;
    float nextAutoMarkerScan;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (minimapRT != null) { minimapRT.Release(); Destroy(minimapRT); }
    }

    // ---------------- Streaming ----------------

    public void StartStreaming(Transform target)
    {
        player = target;
        playerController = target != null ? target.GetComponent<PlayerController>() : null;
        if (sections.Count == 0 && autoSectionRoot != null) CollectSections(autoSectionRoot);
        foreach (var s in sections)
        {
            // Treat already-active roots as loaded.
            if (s.root != null) s.loaded = s.root.activeSelf;
            else if (!string.IsNullOrEmpty(s.sceneName)) s.loaded = SceneManager.GetSceneByName(s.sceneName).isLoaded;
        }
        if (checkRoutine != null) StopCoroutine(checkRoutine);
        checkRoutine = StartCoroutine(Check());
    }

    public void CollectSections(Transform root)
    {
        foreach (Transform child in root)
        {
            var b = ComputeBounds(child.gameObject);
            sections.Add(new MapSection { name = child.name, root = child.gameObject, bounds = b });
        }
    }

    static Bounds ComputeBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 50f);
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    IEnumerator Check()
    {
        var wait = new WaitForSeconds(checkInterval);
        while (true)
        {
            if (player != null)
            {
                Vector3 p = player.position;
                foreach (var s in sections)
                {
                    if (s.busy) continue;
                    float d = Mathf.Sqrt(s.bounds.SqrDistance(p));
                    bool shouldLoad = s.alwaysLoaded || d < loadDistance;
                    bool shouldUnload = !s.alwaysLoaded && d > loadDistance + unloadHysteresis;
                    if (shouldLoad && !s.loaded) StartCoroutine(LoadSection(s));
                    else if (shouldUnload && s.loaded) StartCoroutine(UnloadSection(s));
                }
            }
            yield return wait;
        }
    }

    IEnumerator LoadSection(MapSection s)
    {
        s.busy = true;
        if (s.root != null) s.root.SetActive(true);
        else if (!string.IsNullOrEmpty(s.sceneName) && Application.CanStreamedLevelBeLoaded(s.sceneName))
        {
            var op = SceneManager.LoadSceneAsync(s.sceneName, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
        }
        s.loaded = true;
        s.busy = false;
        if (rebuildNavMeshOnLoad) RebuildNavMeshIn(s);
        OnSectionLoaded?.Invoke(s);
    }

    IEnumerator UnloadSection(MapSection s)
    {
        s.busy = true;
        if (s.root != null) s.root.SetActive(false);
        else if (!string.IsNullOrEmpty(s.sceneName))
        {
            var scene = SceneManager.GetSceneByName(s.sceneName);
            if (scene.isLoaded)
            {
                var op = SceneManager.UnloadSceneAsync(scene);
                while (op != null && !op.isDone) yield return null;
            }
        }
        s.loaded = false;
        s.busy = false;
        OnSectionUnloaded?.Invoke(s);
    }

    void RebuildNavMeshIn(MapSection s)
    {
        if (s.root == null) return;
        foreach (var surface in s.root.GetComponentsInChildren<Unity.AI.Navigation.NavMeshSurface>())
            if (surface.navMeshData == null) surface.BuildNavMesh();
    }

    public bool IsLoadedAt(Vector3 pos)
    {
        foreach (var s in sections) if (s.bounds.Contains(pos)) return s.loaded;
        return true;
    }

    // ---------------- Minimap ----------------

    /// <summary>Hooks the minimap to a RawImage (normally created by HUDController).</summary>
    public void BindMinimap(RawImage image)
    {
        minimapImage = image;
        EnsureMinimapCamera();
        minimapImage.texture = minimapRT;
        markerSprite = UIFactory.CircleSprite;
        arrowSprite = UIFactory.ArrowSprite;
        if (player != null && playerMarker == null)
            playerMarker = RegisterMarker(player, playerMarkerColor, 14f, true, arrowSprite, true);
    }

    void EnsureMinimapCamera()
    {
        if (minimapRT == null)
        {
            minimapRT = new RenderTexture(minimapResolution, minimapResolution, 16, RenderTextureFormat.ARGB32) { name = "MinimapRT" };
            minimapRT.Create();
        }
        if (minimapCamera == null)
        {
            var go = new GameObject("MinimapCamera");
            go.transform.SetParent(transform, false);
            minimapCamera = go.AddComponent<Camera>();
            minimapCamera.orthographic = true;
            minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            minimapCamera.backgroundColor = new Color(0.12f, 0.14f, 0.12f);
            minimapCamera.nearClipPlane = 1f;
            minimapCamera.farClipPlane = minimapHeight + 100f;
            minimapCamera.depth = -10;
            minimapCamera.allowHDR = false;
            minimapCamera.allowMSAA = false;
            minimapCamera.useOcclusionCulling = false;
        }
        minimapCamera.targetTexture = minimapRT;
        minimapCamera.orthographicSize = minimapSizeOnFoot;
    }

    public Marker RegisterMarker(Transform target, Color color, float size = 10f, bool clampToEdge = false,
        Sprite sprite = null, bool rotateWithTarget = false)
    {
        if (minimapImage == null || target == null) return null;
        var go = new GameObject("Marker_" + target.name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(minimapImage.rectTransform, false);
        rt.sizeDelta = new Vector2(size, size);
        var img = go.GetComponent<Image>();
        img.sprite = sprite != null ? sprite : markerSprite;
        img.color = color;
        img.raycastTarget = false;
        var m = new Marker { target = target, icon = rt, clampToEdge = clampToEdge, rotateWithTarget = rotateWithTarget };
        markers.Add(m);
        return m;
    }

    public void UnregisterMarker(Marker m)
    {
        if (m == null) return;
        markers.Remove(m);
        if (m.icon != null) Destroy(m.icon.gameObject);
    }

    void LateUpdate()
    {
        if (minimapCamera == null || player == null) return;

        bool inVehicle = playerController != null && playerController.IsInVehicle;
        float size = inVehicle ? minimapSizeInVehicle : minimapSizeOnFoot;
        minimapCamera.orthographicSize = Mathf.Lerp(minimapCamera.orthographicSize, size, Time.deltaTime * 2f);

        Vector3 focus = inVehicle && playerController.CurrentVehicle != null ? playerController.CurrentVehicle.transform.position : player.position;
        float yaw = 0f;
        if (rotateWithCamera && Camera.main != null) yaw = Camera.main.transform.eulerAngles.y;
        minimapCamera.transform.SetPositionAndRotation(focus + Vector3.up * minimapHeight, Quaternion.Euler(90f, yaw, 0f));

        if (Time.time >= nextAutoMarkerScan) { nextAutoMarkerScan = Time.time + 0.5f; ScanAutoMarkers(); }
        UpdateMarkers(yaw);
    }

    void ScanAutoMarkers()
    {
        var mgr = NPCManager.Instance;
        var live = new HashSet<Transform>();
        if (mgr != null)
        {
            foreach (var n in mgr.ActiveNPCs)
            {
                if (n == null || n.IsDead) continue;
                bool police = n.role == NPCRole.Police && WantedSystem.Level > 0;
                bool hostile = n.IsHostileToPlayer && n.role != NPCRole.Police;
                bool follower = n.role == NPCRole.Follower;
                if (!police && !hostile && !follower) continue;
                live.Add(n.transform);
                if (!autoMarkers.ContainsKey(n.transform))
                {
                    Color c = police ? policeMarkerColor : follower ? vehicleMarkerColor : enemyMarkerColor;
                    var m = RegisterMarker(n.transform, c, 8f, police);
                    if (m != null) autoMarkers[n.transform] = m;
                }
            }
        }
        var remove = new List<Transform>();
        foreach (var kv in autoMarkers) if (kv.Key == null || !live.Contains(kv.Key)) remove.Add(kv.Key);
        foreach (var t in remove) { UnregisterMarker(autoMarkers[t]); autoMarkers.Remove(t); }
    }

    void UpdateMarkers(float mapYaw)
    {
        if (minimapImage == null) return;
        Rect rect = minimapImage.rectTransform.rect;
        Vector2 half = rect.size * 0.5f;
        for (int i = markers.Count - 1; i >= 0; i--)
        {
            var m = markers[i];
            if (m.icon == null) { markers.RemoveAt(i); continue; }
            if (m.target == null || !m.target.gameObject.activeInHierarchy) { m.icon.gameObject.SetActive(false); continue; }

            Transform t = m == playerMarker && playerController != null && playerController.IsInVehicle && playerController.CurrentVehicle != null
                ? playerController.CurrentVehicle.transform : m.target;
            Vector3 vp = minimapCamera.WorldToViewportPoint(t.position);
            Vector2 local = new Vector2((vp.x - 0.5f) * rect.width, (vp.y - 0.5f) * rect.height);
            bool inside = Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y;
            if (!inside && !m.clampToEdge) { m.icon.gameObject.SetActive(false); continue; }
            if (!inside)
            {
                float k = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(local.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(local.y)));
                local *= k * 0.95f;
            }
            m.icon.gameObject.SetActive(true);
            m.icon.anchoredPosition = local;
            m.icon.localRotation = m.rotateWithTarget ? Quaternion.Euler(0f, 0f, mapYaw - t.eulerAngles.y) : Quaternion.identity;
        }
    }

    // ---------------- Utility ----------------

    /// <summary>Nearest point on the NavMesh, used for safe spawns/respawns.</summary>
    public static Vector3 SnapToWalkable(Vector3 pos, float maxDistance = 10f)
    {
        return NavMesh.SamplePosition(pos, out var hit, maxDistance, NavMesh.AllAreas) ? hit.position : pos;
    }
}
