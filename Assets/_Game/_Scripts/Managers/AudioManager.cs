using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using Utilities.Bases;

namespace Managers
{
    public class AudioManager : Singleton<AudioManager>
    {
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioMixer audioMixer;
        // TODO: Add Object Pooling for the audio sources

        private const string MASTER = "Master";
        private const string MUSIC = "Music";
        private const string SFX = "SFX";

        protected override void Awake()
        {
            base.Awake();
            StartCoroutine(NextFrame());
        }

        private IEnumerator NextFrame()
        {
            yield return null;
            LoadSavedAudioSettings();
        }

        private void LoadSavedAudioSettings()
        {
            SetMasterVolume(PlayerPrefs.GetFloat(MASTER, 1f));
            SetMusicVolume(PlayerPrefs.GetFloat(MUSIC, 1f));
            SetSFXVolume(PlayerPrefs.GetFloat(SFX, 1f));
        }

        public AudioSource PlaySFXClip(AudioClip clip, Transform spawnPoint = null, float volume = 1f)
        {
            if (clip == null)
            {
                Debug.LogWarning("Audio clip is null");
                return null;
            }

            Vector3 position = spawnPoint != null ? spawnPoint.position : transform.position;
            AudioSource audioSource = Instantiate(sfxSource, position, Quaternion.identity);
            audioSource.clip = clip;
            audioSource.volume = volume;
            audioSource.Play();

            Destroy(audioSource.gameObject, audioSource.clip.length);
            return audioSource;
        }

        public AudioSource PlaySFXClipRandomPitch(AudioClip clip, Transform spawnPoint = null, float volume = 1f)
        {
            if (clip == null)
            {
                Debug.LogWarning("Audio clip is null");
                return null;
            }

            Vector3 position = spawnPoint != null ? spawnPoint.position : transform.position;
            AudioSource audioSource = Instantiate(sfxSource, position, Quaternion.identity);
            audioSource.clip = clip;
            audioSource.pitch = Random.Range(0.9f, 1.1f);
            audioSource.volume = volume;
            audioSource.Play();

            Destroy(audioSource.gameObject, audioSource.clip.length);
            return audioSource;
        }

        public AudioSource PlayRandomSFXClip(AudioClip[] clips, Transform spawnPoint = null, float volume = 1f)
        {
            if (clips == null || clips.Length == 0)
            {
                Debug.LogWarning("Audio clips are null or empty");
                return null;
            }

            return PlaySFXClip(clips[Random.Range(0, clips.Length)], spawnPoint, volume);
        }

        public AudioSource PlayRandomSFXClipRandomPitch(AudioClip[] clips, Transform spawnPoint = null, float volume = 1f)
        {
            if (clips == null || clips.Length == 0)
            {
                Debug.LogWarning("Audio clips are null or empty");
                return null;
            }

            return PlaySFXClipRandomPitch(clips[Random.Range(0, clips.Length)], spawnPoint, volume);
        }

        internal void SetMasterVolume(float value)
        {
            audioMixer.SetFloat(MASTER, Mathf.Log10(value) * 20);
        }

        internal void SetMusicVolume(float value)
        {
            audioMixer.SetFloat(MUSIC, Mathf.Log10(value) * 20);
        }

        internal void SetSFXVolume(float value)
        {
            audioMixer.SetFloat(SFX, Mathf.Log10(value) * 20);
        }
    }
}
