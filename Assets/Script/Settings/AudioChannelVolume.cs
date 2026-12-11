using UnityEngine;

// À mettre à côté d'une AudioSource (musique, ambiance, sons joués avec Play) : son volume suit le réglage
// Music ou Effects du menu Sound. Le volume propre de la source se règle ici, plus sur l'AudioSource.
[RequireComponent(typeof(AudioSource))]
public class AudioChannelVolume : MonoBehaviour
{
    [SerializeField] private SoundChannel channel = SoundChannel.Effects;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        SoundSettings.VolumesChanged += Apply;
        Apply();
    }

    private void OnDisable()
    {
        SoundSettings.VolumesChanged -= Apply;
    }

    private void OnValidate()
    {
        if (source != null)
            Apply();
    }

    private void Apply()
    {
        source.volume = volume * SoundSettings.Get(channel);
    }

#if UNITY_EDITOR
    // Ajout du composant : reprend le volume déjà réglé sur l'AudioSource
    private void Reset()
    {
        var audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
            volume = audioSource.volume;
    }
#endif
}
