using UnityEngine;

namespace UnityStandardAssets.Vehicles.Car
{
    /// <summary>
    /// Engine sound from RPM and throttle (Standard Assets design). Simple mode pitches one clip;
    /// FourChannel cross-fades low/high accel/decel clips. Sources are created only while the
    /// camera is within <see cref="maxRolloffDistance"/>.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class CarAudio : MonoBehaviour
    {
        public enum EngineAudioOptions
        {
            Simple = 0,
            FourChannel = 1
        }

        public EngineAudioOptions engineSoundStyle = EngineAudioOptions.FourChannel;
        public AudioClip lowAccelClip;
        public AudioClip lowDecelClip;
        public AudioClip highAccelClip;
        public AudioClip highDecelClip;
        public float pitchMultiplier = 1f;
        public float lowPitchMin = 1f;
        public float lowPitchMax = 6f;
        public float highPitchMultiplier = 0.25f;
        public float maxRolloffDistance = 500f;
        public float dopplerLevel = 1f;
        public bool useDoppler = true;

        AudioSource m_LowAccel;
        AudioSource m_LowDecel;
        AudioSource m_HighAccel;
        AudioSource m_HighDecel;
        bool m_StartedSound;
        CarController m_CarController;

        void Awake() => m_CarController = GetComponent<CarController>();

        void StartSound()
        {
            if (m_CarController == null) m_CarController = GetComponent<CarController>();
            m_HighAccel = SetUpEngineAudioSource(highAccelClip != null ? highAccelClip : lowAccelClip);
            if (engineSoundStyle == EngineAudioOptions.FourChannel)
            {
                m_LowAccel = SetUpEngineAudioSource(lowAccelClip);
                m_LowDecel = SetUpEngineAudioSource(lowDecelClip != null ? lowDecelClip : lowAccelClip);
                m_HighDecel = SetUpEngineAudioSource(highDecelClip != null ? highDecelClip : highAccelClip);
            }
            m_StartedSound = true;
        }

        void StopSound()
        {
            foreach (var src in new[] { m_LowAccel, m_LowDecel, m_HighAccel, m_HighDecel })
                if (src != null) Destroy(src);
            m_LowAccel = m_LowDecel = m_HighAccel = m_HighDecel = null;
            m_StartedSound = false;
        }

        void OnDisable()
        {
            if (m_StartedSound) StopSound();
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null || m_CarController == null) return;
            float camDist = (cam.transform.position - transform.position).sqrMagnitude;
            float maxSq = maxRolloffDistance * maxRolloffDistance;
            if (m_StartedSound && camDist > maxSq) StopSound();
            if (!m_StartedSound && camDist < maxSq) StartSound();
            if (!m_StartedSound) return;

            float revs = m_CarController.NormalizedRpm;
            float pitch = ULerp(lowPitchMin, lowPitchMax, revs);
            pitch = Mathf.Min(lowPitchMax, pitch);
            float doppler = useDoppler ? dopplerLevel : 0f;

            if (engineSoundStyle == EngineAudioOptions.Simple)
            {
                if (m_HighAccel == null) return;
                m_HighAccel.pitch = pitch * pitchMultiplier * highPitchMultiplier;
                m_HighAccel.dopplerLevel = doppler;
                m_HighAccel.volume = 1f;
                return;
            }

            if (m_LowAccel == null || m_LowDecel == null || m_HighAccel == null || m_HighDecel == null) return;
            m_LowAccel.pitch = pitch * pitchMultiplier;
            m_LowDecel.pitch = pitch * pitchMultiplier;
            m_HighAccel.pitch = pitch * highPitchMultiplier * pitchMultiplier;
            m_HighDecel.pitch = pitch * highPitchMultiplier * pitchMultiplier;

            float accFade = Mathf.Abs(m_CarController.AccelInput);
            float decFade = 1f - accFade;
            float highFade = Mathf.InverseLerp(0.2f, 0.8f, revs);
            float lowFade = 1f - highFade;
            highFade = 1f - (1f - highFade) * (1f - highFade);
            lowFade = 1f - (1f - lowFade) * (1f - lowFade);
            accFade = 1f - (1f - accFade) * (1f - accFade);
            decFade = 1f - (1f - decFade) * (1f - decFade);

            m_LowAccel.volume = lowFade * accFade;
            m_LowDecel.volume = lowFade * decFade;
            m_HighAccel.volume = highFade * accFade;
            m_HighDecel.volume = highFade * decFade;

            m_HighAccel.dopplerLevel = doppler;
            m_LowAccel.dopplerLevel = doppler;
            m_HighDecel.dopplerLevel = doppler;
            m_LowDecel.dopplerLevel = doppler;
        }

        AudioSource SetUpEngineAudioSource(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = 0f;
            source.loop = true;
            source.spatialBlend = 1f;
            source.minDistance = 5f;
            source.maxDistance = maxRolloffDistance;
            source.dopplerLevel = 0f;
            if (clip != null)
            {
                source.time = Random.Range(0f, clip.length * 0.99f);
                source.Play();
            }
            return source;
        }

        static float ULerp(float from, float to, float value) => (1f - value) * from + value * to;
    }
}
