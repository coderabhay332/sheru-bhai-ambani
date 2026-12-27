using UnityEngine;

/// <summary>Plays a random punch/kick clip for melee impacts.</summary>
public class MeleeSound : MonoBehaviour
{
    public AudioClip[] punchFaceClip;
    public AudioClip[] punchClip;
    public AudioClip[] kickClip;
    public AudioSource audioSource;

    public void PlaySound(SoundType soundType)
    {
        AudioClip[] set;
        switch (soundType)
        {
            case SoundType.PunchFace: set = punchFaceClip != null && punchFaceClip.Length > 0 ? punchFaceClip : punchClip; break;
            case SoundType.Kick: set = kickClip != null && kickClip.Length > 0 ? kickClip : punchClip; break;
            default: set = punchClip; break;
        }
        if (set == null || set.Length == 0) return;
        var clip = set[Random.Range(0, set.Length)];
        if (clip == null) return;
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f;
            }
        }
        audioSource.pitch = Random.Range(0.92f, 1.08f);
        audioSource.PlayOneShot(clip);
    }
}
