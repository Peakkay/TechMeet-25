using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public class SceneMusic
{
    [Tooltip("Scene build index (use the index from Build Settings)")]
    public int sceneIndex;
    public AudioClip clip;
}

public class audiomanager : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource SFXSource;

    [Header("Per-scene music")]
    [Tooltip("Assign scene build indices and their corresponding music clips here.")]
    [SerializeField] private List<SceneMusic> sceneMusic = new List<SceneMusic>();

    [Header("Defaults")]
    [Tooltip("Fallback clip if no entry exists for the current scene.")]
    [SerializeField] private AudioClip defaultMusic;
    [Tooltip("Volume for music (0..1)")]
    [Range(0f, 1f)] public float musicVolume = 1f;

    private void Awake()
    {
        // This audiomanager is intended to be a child of your GameManager so we do NOT use DontDestroyOnLoad or a singleton here.

        if (musicSource == null)
            musicSource = gameObject.AddComponent<AudioSource>();

        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.volume = musicVolume;

        // Immediately set music for the currently active scene (by index)
        PlayMusicForScene(SceneManager.GetActiveScene().buildIndex);

        // Listen for scene changes
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        // Clean up subscription when destroyed
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusicForScene(scene.buildIndex);
    }

    /// <summary>
    /// Choose and play the clip associated with sceneIndex, or default if none found.
    /// </summary>
    public void PlayMusicForScene(int sceneIndex)
    {
        var clip = GetClipForScene(sceneIndex) ?? defaultMusic;

        if (clip == null)
        {
            Debug.LogWarning($"[audiomanager] No music clip assigned for scene index '{sceneIndex}' and no defaultMusic set.");
            return;
        }

        if (musicSource.clip == clip && musicSource.isPlaying)
            return; // already playing this track

        musicSource.clip = clip;
        musicSource.volume = musicVolume;
        musicSource.Play();
        Debug.Log($"[audiomanager] Playing music for scene index: {sceneIndex} -> {clip.name}");
    }

    private AudioClip GetClipForScene(int sceneIndex)
    {
        for (int i = 0; i < sceneMusic.Count; i++)
        {
            var entry = sceneMusic[i];
            if (entry != null && entry.sceneIndex == sceneIndex)
                return entry.clip;
        }
        return null;
    }

    // Public API for SFX playback
    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (SFXSource == null) return;
        SFXSource.PlayOneShot(clip, volume);
    }
}