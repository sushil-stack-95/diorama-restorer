using UnityEngine;

namespace DioramaRestorer.Core
{
    /// <summary>
    /// Velocity-mapped ASMR scrub loops, pentatonic snap chimes, and configurable
    /// mobile haptics (SDD v1.1 §1.4).
    /// </summary>
    public sealed class AudioHapticsService : MonoBehaviour
    {
        private static readonly float[] PentatonicSemitones = { 0f, 2f, 4f, 7f, 9f, 12f };

        [SerializeField] private AudioSource scrubSource;
        [SerializeField] private AudioSource chimeSource;
        [SerializeField] private AudioClip snapChimeClip;
        [SerializeField] private AudioClip blockedThudClip;
        [SerializeField] private AudioClip showcaseFanfareClip;

        private int _snapComboIndex;
        private float _lastSnapTime = -99f;
        private float _masterVolume = 0.85f;
        private string _hapticsMode = "subtle";

        public void ApplySettings(PlayerSettingsData settings)
        {
            if (settings == null) return;
            _masterVolume = Mathf.Clamp01(settings.sfxVolume);
            _hapticsMode = settings.haptics ?? "subtle";
        }

        public void UpdateScrubFeedback(bool isScrubbing, float pointerSpeedPxPerSec, RestorationTool tool)
        {
            if (scrubSource == null) return;

            if (!isScrubbing || pointerSpeedPxPerSec < 8f)
            {
                scrubSource.volume = Mathf.MoveTowards(scrubSource.volume, 0f, Time.deltaTime * 8f);
                return;
            }

            float normalized = Mathf.Clamp01(pointerSpeedPxPerSec / 900f);
            float basePitch = tool switch
            {
                RestorationTool.SoftBrush => 0.9f,
                RestorationTool.RustScraper => 0.7f,
                RestorationTool.SpongePolish => 1.15f,
                RestorationTool.PaintTouchUp => 1.0f,
                _ => 1.0f
            };

            scrubSource.pitch = basePitch + normalized * 0.45f;
            scrubSource.volume = Mathf.Lerp(0.15f, 0.7f, normalized) * _masterVolume;
            if (!scrubSource.isPlaying) scrubSource.Play();
        }

        public void PlaySnapChime()
        {
            if (Time.time - _lastSnapTime > 6f) _snapComboIndex = 0;
            _lastSnapTime = Time.time;

            if (chimeSource != null && snapChimeClip != null)
            {
                float semitones = PentatonicSemitones[_snapComboIndex % PentatonicSemitones.Length];
                chimeSource.pitch = Mathf.Pow(2f, semitones / 12f);
                chimeSource.PlayOneShot(snapChimeClip, _masterVolume);
            }

            _snapComboIndex++;
            TriggerHaptic(HapticStrength.Medium);
        }

        public void PlayBlockedFeedback()
        {
            if (chimeSource != null && blockedThudClip != null)
            {
                chimeSource.pitch = 0.85f;
                chimeSource.PlayOneShot(blockedThudClip, 0.6f * _masterVolume);
            }
            TriggerHaptic(HapticStrength.Light);
        }

        public void PlayShowcaseFanfare()
        {
            if (chimeSource != null && showcaseFanfareClip != null)
            {
                chimeSource.pitch = 1f;
                chimeSource.PlayOneShot(showcaseFanfareClip, _masterVolume);
            }
            TriggerHaptic(HapticStrength.Heavy);
        }

        public enum HapticStrength { Light, Medium, Heavy }

        public void TriggerHaptic(HapticStrength strength)
        {
            if (_hapticsMode == "off") return;
#if UNITY_ANDROID && !UNITY_EDITOR
            // Plug in NiceVibrations / Android VibrationEffect API using _hapticsMode scaling.
            Handheld.Vibrate();
#endif
        }
    }
}
