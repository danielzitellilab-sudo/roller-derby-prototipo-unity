using UnityEngine;

namespace RollerDerby
{
    /// <summary>Separate music and SFX channels controlled by the menu's persistent toggles.</summary>
    public class RollerDerbyAudioManager : MonoBehaviour
    {
        public AudioSource MusicSource { get; private set; }
        public AudioSource SfxSource { get; private set; }

        private void Awake()
        {
            MusicSource = gameObject.AddComponent<AudioSource>();
            MusicSource.playOnAwake = false;
            MusicSource.loop = true;
            MusicSource.spatialBlend = 0f;

            SfxSource = gameObject.AddComponent<AudioSource>();
            SfxSource.playOnAwake = false;
            SfxSource.loop = false;
            SfxSource.spatialBlend = 0f;
        }

        public void ApplySettings(bool soundEnabled, bool musicEnabled)
        {
            if (MusicSource != null) MusicSource.mute = !musicEnabled;
            if (SfxSource != null) SfxSource.mute = !soundEnabled;
        }

        public void PlayMusic(AudioClip clip, float volume = 0.7f)
        {
            if (MusicSource == null) return;
            MusicSource.clip = clip;
            MusicSource.volume = Mathf.Clamp01(volume);
            if (clip != null && !MusicSource.isPlaying) MusicSource.Play();
            if (clip == null) MusicSource.Stop();
        }

        public void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (SfxSource == null || clip == null || SfxSource.mute) return;
            SfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }
    }
}
