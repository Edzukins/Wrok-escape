using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class EnemyAlertMusic : MonoBehaviour
{
    [SerializeField] private AudioClip alertMusic;
    [SerializeField, Range(0f, 1f)] private float maxVolume = 0.65f;
    [SerializeField] private float fadeInTime = 0.4f;
    [SerializeField] private float fadeOutTime = 0.8f;

    private AudioSource audioSource;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0f;

        if (alertMusic != null)
        {
            audioSource.clip = alertMusic;
        }
    }

    private void OnEnable()
    {
        EnemyAI.OnAnyEnemyAlertChanged += HandleEnemyAlertChanged;
        GameManager manager = GameManager.Instance;
        if (manager != null)
        {
            manager.OnGameOver += HandleGameOver;
        }
    }

    private void OnDisable()
    {
        EnemyAI.OnAnyEnemyAlertChanged -= HandleEnemyAlertChanged;
        GameManager manager = GameManager.Instance;
        if (manager != null)
        {
            manager.OnGameOver -= HandleGameOver;
        }
    }

    private void HandleEnemyAlertChanged(bool alerted)
    {
        if (alerted)
        {
            FadeTo(maxVolume, fadeInTime, true);
        }
        else
        {
            FadeTo(0f, fadeOutTime, false);
        }
    }

    private void HandleGameOver(bool playerWon)
    {
        FadeTo(0f, fadeOutTime, false);
    }

    private void FadeTo(float targetVolume, float duration, bool shouldPlay)
    {
        if (audioSource == null)
        {
            return;
        }

        if (alertMusic != null && audioSource.clip != alertMusic)
        {
            audioSource.clip = alertMusic;
        }

        if (audioSource.clip == null)
        {
            return;
        }

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        fadeRoutine = StartCoroutine(FadeRoutine(targetVolume, duration, shouldPlay));
    }

    private IEnumerator FadeRoutine(float targetVolume, float duration, bool shouldPlay)
    {
        if (shouldPlay && !audioSource.isPlaying)
        {
            audioSource.Play();
        }

        float startVolume = audioSource.volume;
        float timer = 0f;
        duration = Mathf.Max(0.01f, duration);

        while (timer < duration)
        {
            timer += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, targetVolume, timer / duration);
            yield return null;
        }

        audioSource.volume = targetVolume;

        if (Mathf.Approximately(targetVolume, 0f))
        {
            audioSource.Stop();
        }

        fadeRoutine = null;
    }
}
