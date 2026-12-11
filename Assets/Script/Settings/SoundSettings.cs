using System;
using UnityEngine;

public enum SoundChannel { Master, Music, Effects }

// Volumes du joueur (0 à 1), sauvegardés dans les PlayerPrefs.
// Master s'applique à tout le jeu via AudioListener.volume. Music et Effects s'appliquent aux sons qui les utilisent :
// AudioChannelVolume pour une AudioSource, ou SoundSettings.Get(SoundChannel.Effects) multiplié au volume d'un PlayOneShot.
public static class SoundSettings
{
    const string PrefsPrefix = "sound.";

    // Appelé après chaque changement de volume
    public static event Action VolumesChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => VolumesChanged = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init() => AudioListener.volume = Get(SoundChannel.Master);

    public static float Get(SoundChannel channel) => PlayerPrefs.GetFloat(Key(channel), 1f);

    public static void Set(SoundChannel channel, float volume)
    {
        volume = Mathf.Clamp01(volume);
        if (Mathf.Approximately(volume, Get(channel))) return;

        PlayerPrefs.SetFloat(Key(channel), volume);
        PlayerPrefs.Save();
        if (channel == SoundChannel.Master)
            AudioListener.volume = volume;
        VolumesChanged?.Invoke();
    }

    static string Key(SoundChannel channel) => PrefsPrefix + channel.ToString().ToLowerInvariant();
}
