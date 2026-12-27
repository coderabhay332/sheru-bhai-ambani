using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MGAssets.AircraftPhysics
{
    /// <summary>Blinks a UI Image between two colours for a while (warning lights, button feedback).</summary>
    public class FlashImg : MonoBehaviour
    {
        public bool isFlashing;
        public bool flashOnEnable;
        public bool disableOnDisable = true;
        [Space] public Image image;
        [Tooltip("Blinks per second.")]
        public float speed = 4f;
        [Tooltip("Flash duration in seconds (0 = until stopped).")]
        public float seconds = 1.5f;
        public float secondsRand;
        [Space] public Color normalColor = Color.white;
        [Space] public Color flashColor = Color.red;
        [Space] public AudioClip flashSnd;
        public float volume = 1f;
        float totalTime;
        float randomTime;
        Coroutine routine;

        void Awake()
        {
            if (image == null) image = GetComponent<Image>();
            if (image != null) normalColor = image.color;
        }

        void OnEnable()
        {
            if (flashOnEnable) flash();
        }

        void OnDisable()
        {
            if (disableOnDisable) stopFlash();
        }

        public void stopFlash()
        {
            isFlashing = false;
            if (routine != null) { StopCoroutine(routine); routine = null; }
            if (image != null) image.color = normalColor;
        }

        public void flash(bool active)
        {
            if (active) flash();
            else stopFlash();
        }

        public void flash()
        {
            if (!isActiveAndEnabled) return;
            if (routine != null) StopCoroutine(routine);
            randomTime = secondsRand > 0f ? Random.Range(-secondsRand, secondsRand) : 0f;
            totalTime = 0f;
            isFlashing = true;
            if (flashSnd != null) AudioSource.PlayClipAtPoint(flashSnd, Camera.main != null ? Camera.main.transform.position : transform.position, volume);
            routine = StartCoroutine(flashCall());
        }

        IEnumerator flashCall()
        {
            float duration = seconds + randomTime;
            while (isFlashing && (seconds <= 0f || totalTime < duration))
            {
                totalTime += Time.unscaledDeltaTime;
                float k = Mathf.PingPong(totalTime * speed * 2f, 1f);
                if (image != null) image.color = Color.Lerp(normalColor, flashColor, k);
                yield return null;
            }
            routine = null;
            stopFlash();
        }
    }
}
