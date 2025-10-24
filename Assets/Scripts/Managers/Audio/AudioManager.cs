using UnityEngine;

namespace GemsCrush
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        [Header("Source")]
        [SerializeField] private AudioSource _audioSource;
        [Header("Clips")]
        [SerializeField] private AudioClip _click;
        [SerializeField] private AudioClip _deselect;
        [SerializeField] private AudioClip _match;
        [SerializeField] private AudioClip _noMatch;
        [SerializeField] private AudioClip _woosh;
        [SerializeField] private AudioClip _pop;

        public void PlayClickSound() => _audioSource.PlayOneShot(_click);
        public void PlayDeselectSound() => _audioSource.PlayOneShot(_deselect);
        public void PlayMatchSound() => _audioSource.PlayOneShot(_match);
        public void PlayNoMatchSound() => _audioSource.PlayOneShot(_noMatch);
        public void PlayWooshSound() => PlayRandomPitch(_woosh);
        public void PlayPopSound() => PlayRandomPitch(_pop);

        private void PlayRandomPitch(AudioClip audioClip)
        {
            _audioSource.pitch = Random.Range(0.9f, 1.1f);
            _audioSource.PlayOneShot(audioClip);
            _audioSource.pitch = 1f;
        }
    }
}
