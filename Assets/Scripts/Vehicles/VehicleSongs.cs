using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// In-vehicle radio. Starts when the player gets in, stops when they get out, and cycles through
/// <see cref="audioClips"/>. The song icon is tinted to show whether the radio is on.
/// </summary>
public class VehicleSongs : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip[] audioClips = new AudioClip[0];
    int currentAudioClipIndex;
    public Image vehicleSongIconImage;
    public Color activatedDriftColor = new Color(1f, 0.6f, 0f);
    public Color deactivatedDriftColor = Color.white;

    [Range(0f, 1f)] public float volume = 0.6f;
    [Tooltip("Load clips from Resources/Radio when none are assigned.")]
    public bool autoLoadFromResources = true;

    /// <summary>Raised with the current track name (or "Radio Off") so the HUD can show it.</summary>
    public static event Action<string> OnStationChanged;

    VehicleBase vehicle;
    bool songEnabled = true;
    bool playing;

    public bool IsPlaying => playing;
    public string CurrentTrackName =>
        playing && audioClips.Length > 0 && audioClips[currentAudioClipIndex] != null ? audioClips[currentAudioClipIndex].name : "Radio Off";

    void Awake()
    {
        vehicle = GetComponentInParent<VehicleBase>();
        if ((audioClips == null || audioClips.Length == 0) && autoLoadFromResources)
            audioClips = Resources.LoadAll<AudioClip>("Radio");
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }
        audioSource.loop = false;
        audioSource.volume = volume;
        if (audioClips.Length > 0) currentAudioClipIndex = UnityEngine.Random.Range(0, audioClips.Length);
    }

    void OnEnable()
    {
        if (vehicle == null) vehicle = GetComponentInParent<VehicleBase>();
        if (vehicle == null) return;
        vehicle.OnPlayerEntered += HandleEntered;
        vehicle.OnPlayerExited += HandleExited;
    }

    void OnDisable()
    {
        if (vehicle != null)
        {
            vehicle.OnPlayerEntered -= HandleEntered;
            vehicle.OnPlayerExited -= HandleExited;
        }
        OnHandleVehicleSong(false);
    }

    void HandleEntered(VehicleBase v) => OnHandleVehicleSong(songEnabled);

    void HandleExited(VehicleBase v) => OnHandleVehicleSong(false);

    /// <summary>Starts or stops playback (called on enter/exit).</summary>
    public void OnHandleVehicleSong(bool playSong)
    {
        if (audioSource == null) return;
        if (playSong && audioClips != null && audioClips.Length > 0)
        {
            currentAudioClipIndex = Mathf.Clamp(currentAudioClipIndex, 0, audioClips.Length - 1);
            ToggleVehicleSong(true);
        }
        else
        {
            if (audioSource.isPlaying) audioSource.Stop();
            playing = false;
            UpdateIcon();
            OnStationChanged?.Invoke(CurrentTrackName);
        }
    }

    public void NextAudioClip()
    {
        if (audioClips == null || audioClips.Length == 0) return;
        currentAudioClipIndex = (currentAudioClipIndex + 1) % audioClips.Length;
        if (playing) ToggleVehicleSong(true);
    }

    /// <summary>Radio button: on plays the current clip, off stops it (remembered for the next ride).</summary>
    public void ToggleVehicleSong(bool isPlaying)
    {
        songEnabled = isPlaying;
        playing = isPlaying && audioClips != null && audioClips.Length > 0 && audioSource != null;
        if (playing)
        {
            audioSource.clip = audioClips[currentAudioClipIndex];
            audioSource.volume = volume;
            if (audioSource.clip != null) audioSource.Play();
        }
        else if (audioSource != null) audioSource.Stop();
        UpdateIcon();
        OnStationChanged?.Invoke(CurrentTrackName);
    }

    void UpdateIcon()
    {
        if (vehicleSongIconImage != null) vehicleSongIconImage.color = playing ? activatedDriftColor : deactivatedDriftColor;
    }

    void Update()
    {
        if (vehicle == null || !vehicle.IsPlayerDriven) return;
        // Radio key: off -> next track ... -> off is handled as next track while on, toggle on while off.
        if (GameInput.Pressed(GameInput.Radio))
        {
            if (!playing) ToggleVehicleSong(true);
            else if (currentAudioClipIndex == audioClips.Length - 1) ToggleVehicleSong(false);
            else NextAudioClip();
        }
        // Auto-advance when a track finishes.
        if (playing && audioSource != null && !audioSource.isPlaying && audioSource.clip != null && Application.isFocused)
            NextAudioClip();
    }
}
