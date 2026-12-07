using System.Collections;
using UnityEngine;

namespace CyberWatch.Audio
{
    /// <summary>
    /// One stereo music loop owned by MainMenu_Scene. The menu waits for FadeOutAndStop
    /// before changing scenes, so music never carries into the cinematic or gameplay.
    /// Its own volume also follows the existing master/ambience gain in GameAudio.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class MenuBackgroundMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip music;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.25f;
        [SerializeField, Min(0f)] private float fadeInSeconds = 2f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.6f;

        private AudioSource source;
        private Coroutine fadeIn;
        private float gain;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = 0f;
        }

        private void OnEnable()
        {
            if (music == null)
                return;

            gain = 0f;
            source.clip = music;
            source.Play();
            fadeIn = StartCoroutine(FadeTo(1f, fadeInSeconds));
        }

        private void Update() => ApplyVolume();

        public IEnumerator FadeOutAndStop()
        {
            if (source == null || !source.isPlaying)
                yield break;

            if (fadeIn != null)
            {
                StopCoroutine(fadeIn);
                fadeIn = null;
            }

            yield return FadeTo(0f, fadeOutSeconds);
            source.Stop();
        }

        private IEnumerator FadeTo(float target, float seconds)
        {
            float from = gain;
            for (float elapsed = 0f; elapsed < seconds;)
            {
                elapsed += Time.unscaledDeltaTime;
                gain = Mathf.SmoothStep(from, target, Mathf.Clamp01(elapsed / seconds));
                ApplyVolume();
                yield return null;
            }
            gain = target;
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            if (source == null)
                return;
            float channel = GameAudio.Available ? GameAudio.Volume(AudioChannel.Ambience) : 1f;
            source.volume = Mathf.Clamp01(musicVolume) * gain * channel;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            fadeIn = null;
            gain = 0f;
            if (source != null)
            {
                source.Stop();
                source.volume = 0f;
            }
        }
    }
}
