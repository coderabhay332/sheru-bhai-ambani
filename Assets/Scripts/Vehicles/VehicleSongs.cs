using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// In-vehicle radio. Each station is its own looping AudioSource so switching keeps
/// "live" playback position. Fades in when the player enters and out when they exit.
/// </summary>
public class VehicleSongs : MonoBehaviour
{
    [Serializable]
    public class Station
    {
        public string name = "Station";
        public AudioClip[] tracks;
        [NonSerialized] public AudioSource source;
        [NonSerialized] public int trackIndex;
    }

    public List<Station> stations = new List<Station>();
    [Range(0f, 1f)] public float volume = 0.6f;
    public float fadeDuration = 0.8f;
    [Tooltip("-1 = radio off.")]
    public int currentStation = 0;
    [Tooltip("Load stations from Resources/Radio/<StationName>/ when the list is empty.")]
    public bool autoLoadFromResources = true;

    public static event Action<string> OnStationChanged;

    VehicleBase vehicle;
    Coroutine fadeRoutine;
    float masterFade;

    public string CurrentStationName =>
        currentStation >= 0 && currentStation < stations.Count ? stations[currentStation].name : "Radio Off";

    void Awake()
    {
        vehicle = GetComponentInParent<VehicleBase>();
        if (stations.Count == 0 && autoLoadFromResources) LoadFromResources();
        foreach (var st in stations) CreateSource(st);
    }

    void OnEnable()
    {
        if (vehicle == null) return;
        vehicle.OnPlayerEntered += HandleEnter;
        vehicle.OnPlayerExited += HandleExit;
    }

    void OnDisable()
    {
        if (vehicle == null) return;
        vehicle.OnPlayerEntered -= HandleEnter;
        vehicle.OnPlayerExited -= HandleExit;
    }

    void LoadFromResources()
    {
        var all = Resources.LoadAll<AudioClip>("Radio");
        if (all == null || all.Length == 0) return;
        // Group clips into stations of up to 4 tracks each.
        const int perStation = 4;
        for (int i = 0; i < all.Length; i += perStation)
        {
            int n = Mathf.Min(perStation, all.Length - i);
            var tracks = new AudioClip[n];
            Array.Copy(all, i, tracks, 0, n);
            stations.Add(new Station { name = "FM " + (91.1f + stations.Count * 2.4f).ToString("0.0"), tracks = tracks });
        }
    }

    void CreateSource(Station st)
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        src.volume = 0f;
        st.source = src;
        st.trackIndex = st.tracks != null && st.tracks.Length > 0 ? UnityEngine.Random.Range(0, st.tracks.Length) : 0;
    }

    void Update()
    {
        if (vehicle != null && vehicle.IsPlayerDriven && GameInput.Pressed(GameInput.Radio)) NextStation();

        // Keep each station "broadcasting" by advancing tracks even when muted.
        for (int i = 0; i < stations.Count; i++)
        {
            var st = stations[i];
            if (st.source == null || st.tracks == null || st.tracks.Length == 0) continue;
            if (masterFade > 0f && !st.source.isPlaying) PlayTrack(st);
            float target = (i == currentStation ? volume : 0f) * masterFade;
            st.source.volume = target;
        }
    }

    void PlayTrack(Station st)
    {
        st.trackIndex = (st.trackIndex + 1) % st.tracks.Length;
        st.source.clip = st.tracks[st.trackIndex];
        if (st.source.clip != null) st.source.Play();
    }

    public void NextStation()
    {
        if (stations.Count == 0) return;
        currentStation++;
        if (currentStation >= stations.Count) currentStation = -1;
        OnStationChanged?.Invoke(CurrentStationName);
    }

    public void SetStation(int index)
    {
        currentStation = Mathf.Clamp(index, -1, stations.Count - 1);
        OnStationChanged?.Invoke(CurrentStationName);
    }

    void HandleEnter(VehicleBase v)
    {
        Fade(1f);
        OnStationChanged?.Invoke(CurrentStationName);
    }

    void HandleExit(VehicleBase v) => Fade(0f);

    void Fade(float target)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(target));
    }

    IEnumerator FadeRoutine(float target)
    {
        float start = masterFade;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            masterFade = Mathf.Lerp(start, target, t / fadeDuration);
            yield return null;
        }
        masterFade = target;
        if (target <= 0f)
        {
            // Radio is off while nobody is driving; playback resumes on the next track when re-entered.
            foreach (var st in stations)
                if (st.source != null) st.source.Stop();
        }
        fadeRoutine = null;
    }
}
