using System.Collections.Generic;
using UnityEngine;

/// <summary>Sound effects used by the laboratory. Clip files live in Audio/Resources/BrainLabAudio.</summary>
public enum BrainLabSound
{
    Hover,
    Grab,
    Release,
    Click,
    Correct,
    Wrong,
    Complete,
    Door,
    Portal,
    Zone
}

/// <summary>
/// Persistent audio service: background music that keeps playing across scene changes,
/// a pool of 3D (spatial) sources for interaction effects and a 2D source for UI clicks.
/// </summary>
public sealed class BrainLabAudio : MonoBehaviour
{
    const string ClipFolder = "BrainLabAudio/";
    const string MusicClip = "music_ambient_loop";
    const int SpatialPoolSize = 10;
    const float MusicVolume = 0.32f;

    static BrainLabAudio _instance;

    readonly Dictionary<BrainLabSound, AudioClip> _clips = new();
    readonly List<AudioSource> _spatialPool = new();
    AudioSource _music;
    AudioSource _ui;
    int _nextSpatial;

    public static void EnsureExists()
    {
        if (_instance != null || !Application.isPlaying)
            return;

        var go = new GameObject("BrainLabAudio");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<BrainLabAudio>();
    }

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        _music = gameObject.AddComponent<AudioSource>();
        _music.playOnAwake = false;
        _music.loop = true;
        _music.spatialBlend = 0f;
        _music.volume = MusicVolume;
        _music.priority = 0;
        _music.clip = Resources.Load<AudioClip>(ClipFolder + MusicClip);
        if (_music.clip != null)
            _music.Play();
        else
            Debug.LogWarning("BrainLabAudio: background music clip is missing.");

        _ui = gameObject.AddComponent<AudioSource>();
        _ui.playOnAwake = false;
        _ui.spatialBlend = 0f;

        for (var i = 0; i < SpatialPoolSize; i++)
        {
            var child = new GameObject("SpatialSfx" + i);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 0.7f;
            source.maxDistance = 20f;
            source.dopplerLevel = 0f;
            _spatialPool.Add(source);
        }
    }

    void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    AudioClip GetClip(BrainLabSound sound)
    {
        if (_clips.TryGetValue(sound, out var clip))
            return clip;

        clip = Resources.Load<AudioClip>(ClipFolder + "sfx_" + sound.ToString().ToLowerInvariant());
        _clips[sound] = clip;
        return clip;
    }

    /// <summary>Plays a spatial effect at a world position (spatialBlend = 1).</summary>
    public static void PlayAt(BrainLabSound sound, Vector3 position, float volume = 1f)
    {
        EnsureExists();
        if (_instance == null)
            return;

        var clip = _instance.GetClip(sound);
        if (clip == null)
            return;

        var source = _instance._spatialPool[_instance._nextSpatial];
        _instance._nextSpatial = (_instance._nextSpatial + 1) % _instance._spatialPool.Count;
        source.transform.position = position;
        source.pitch = Random.Range(0.97f, 1.03f);
        source.PlayOneShot(clip, volume);
    }

    /// <summary>Plays a non-spatial effect (interface feedback).</summary>
    public static void PlayUi(BrainLabSound sound, float volume = 0.8f)
    {
        EnsureExists();
        if (_instance == null)
            return;

        var clip = _instance.GetClip(sound);
        if (clip != null)
            _instance._ui.PlayOneShot(clip, volume);
    }

    /// <summary>Adds a looping spatial source to an object in the scene (for example the hum of the brain exhibit).</summary>
    public static AudioSource AttachSpatialLoop(GameObject owner, string clipName, float volume, float maxDistance)
    {
        var clip = Resources.Load<AudioClip>(ClipFolder + clipName);
        if (owner == null || clip == null)
            return null;

        var source = owner.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 0.5f;
        source.maxDistance = maxDistance;
        source.dopplerLevel = 0f;
        source.volume = volume;
        source.Play();
        return source;
    }
}
