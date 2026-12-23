using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>
    /// Plays synthesized slot machine sound effects through a single AudioSource
    /// with a global mute toggle persisted via PlayerPrefs.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        private const string MutePrefKey = "SlotGame_Muted";

        [Header("SFX Clips")]
        [SerializeField] private AudioClip leverPullClip;
        [SerializeField] private AudioClip reelTickClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winChimeClip;
        [SerializeField] private AudioClip jackpotClip;

        private AudioSource _audioSource;
        public bool IsMuted { get; private set; }

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
        }

        public void ConfigureClips(
            AudioClip lever,
            AudioClip tick,
            AudioClip stop,
            AudioClip win,
            AudioClip jackpot)
        {
            leverPullClip = lever;
            reelTickClip = tick;
            reelStopClip = stop;
            winChimeClip = win;
            jackpotClip = jackpot;
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void PlayLeverPull() => PlayOneShot(leverPullClip, 0.75f);
        public void PlayReelTick() => PlayOneShot(reelTickClip, 0.25f);
        public void PlayReelStop() => PlayOneShot(reelStopClip, 0.65f);
        public void PlayWinChime() => PlayOneShot(winChimeClip, 0.85f);
        public void PlayJackpot() => PlayOneShot(jackpotClip, 0.95f);

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (IsMuted || clip == null || _audioSource == null) return;
            _audioSource.PlayOneShot(clip, volume);
        }
    }
}
