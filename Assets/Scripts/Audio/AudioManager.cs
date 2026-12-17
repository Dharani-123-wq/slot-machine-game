using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Plays the sound effects. Every clip is optional: a missing clip simply means silence,
    /// so the game never throws because of audio.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioSource effectsSource;
        [SerializeField] private AudioSource spinLoopSource;

        [Header("Clips")]
        [SerializeField] private AudioClip leverPull;
        [SerializeField] private AudioClip reelSpinLoop;
        [SerializeField] private AudioClip reelStop;
        [SerializeField] private AudioClip win;
        [SerializeField] private AudioClip jackpot;
        [SerializeField] private AudioClip lose;
        [SerializeField] private AudioClip click;

        [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;

        private void Awake()
        {
            if (spinLoopSource != null)
            {
                spinLoopSource.clip = reelSpinLoop;
                spinLoopSource.loop = true;
                spinLoopSource.playOnAwake = false;
            }
        }

        public void PlayLeverPull() { PlayEffect(leverPull); }
        public void PlayReelStop() { PlayEffect(reelStop); }
        public void PlayWin(bool isJackpot) { PlayEffect(isJackpot && jackpot != null ? jackpot : win); }
        public void PlayLose() { PlayEffect(lose); }
        public void PlayClick() { PlayEffect(click); }

        public void StartSpinLoop()
        {
            if (spinLoopSource == null || reelSpinLoop == null || spinLoopSource.isPlaying) return;
            spinLoopSource.volume = volume * 0.6f;
            spinLoopSource.Play();
        }

        public void StopSpinLoop()
        {
            if (spinLoopSource != null) spinLoopSource.Stop();
        }

        private void PlayEffect(AudioClip clip)
        {
            if (clip == null || effectsSource == null) return;
            effectsSource.PlayOneShot(clip, volume);
        }
    }
}
