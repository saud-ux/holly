using UnityEngine;

namespace PCLockdown.Core
{
    /// <summary>
    /// Linear 3D Proximity Voice Chat model (4m - 35m adjustable from Settings).
    /// Any player further than MaxHearingDistance has gain 0.0 (completely silent).
    /// Wire AttachRemoteAudio(AudioSource) to your voice SDK (Vivox / Photon / Dissonance).
    /// </summary>
    public class ProximityVoiceManager : MonoBehaviour
    {
        public static ProximityVoiceManager Instance { get; private set; }

        [SerializeField] private float minFullVolumeMeters = 2.0f;
        [SerializeField] private float maxHearingMeters = 18.0f;
        [SerializeField] private bool micMuted = false;

        public float MaxHearingMeters => maxHearingMeters;
        public bool IsMicMuted => micMuted;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            maxHearingMeters = Mathf.Clamp(PCPanicConfig.ProximityVoiceMeters, 4f, 35f);
        }

        public void SetMaxHearingDistance(float meters)
        {
            maxHearingMeters = Mathf.Clamp(meters, 4f, 35f);
            PCPanicConfig.ProximityVoiceMeters = maxHearingMeters;
        }

        public void SetMicMuted(bool muted)
        {
            micMuted = muted;
        }

        /// <summary>
        /// Computes linear 3D audio gain between listener and speaker.
        /// Returns 0.0 when speaker is beyond maxHearingMeters.
        /// </summary>
        public float ComputeLinearGain(Vector3 listenerPos, Vector3 speakerPos, bool inMeetingOverride = false)
        {
            if (inMeetingOverride) return 1.0f;
            float dist = Vector3.Distance(listenerPos, speakerPos);
            if (dist >= maxHearingMeters) return 0f;
            if (dist <= minFullVolumeMeters) return 1f;
            return 1f - ((dist - minFullVolumeMeters) / Mathf.Max(0.01f, maxHearingMeters - minFullVolumeMeters));
        }

        public void ConfigureAudioSource(AudioSource src)
        {
            if (src == null) return;
            src.spatialBlend = 1.0f; // 3D audio
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = minFullVolumeMeters;
            src.maxDistance = maxHearingMeters;
        }
    }
}
