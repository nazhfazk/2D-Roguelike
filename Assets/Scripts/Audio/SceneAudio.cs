using UnityEngine;

public sealed class SceneAudio : MonoBehaviour
{
    [SerializeField] private AudioSource ambience;
    [SerializeField] private AudioSource gameplay;
    [SerializeField] private AudioSource resonance;
    [SerializeField] private AudioSource interfaceAudio;

    [SerializeField] private AudioClip thrust;
    [SerializeField] private AudioClip hit;
    [SerializeField] private AudioClip damage;
    [SerializeField] private AudioClip dodge;
    [SerializeField] private AudioClip bell;
    [SerializeField] private EnemyDefinition bellWarden;
    [SerializeField] private AudioClip click;

    [SerializeField, Range(0f, 1f)] private float thrustVolume = .48f;
    [SerializeField, Range(0f, 1f)] private float hitVolume = .65f;
    [SerializeField, Min(1f)] private float counterHitGain = 1.12f;
    [SerializeField, Range(0f, 1f)] private float damageVolume = .72f;
    [SerializeField, Range(0f, 1f)] private float dodgeVolume = .48f;
    [SerializeField, Range(0f, 1f)] private float bellVolume = .55f;
    [SerializeField, Range(0f, 1f)] private float clickVolume = .25f;

    private bool gameplayPaused;

    internal void PlayThrust() => PlayGameplay(thrust, thrustVolume);
    internal void PlayHit(bool counter) => PlayGameplay(hit, counter ? Mathf.Clamp01(hitVolume * counterHitGain) : hitVolume);
    internal void PlayDamage() => PlayGameplay(damage, damageVolume);
    internal void PlayDodge() => PlayGameplay(dodge, dodgeVolume);
    internal void PlayClick() => Play(interfaceAudio, click, clickVolume);

    internal void PlayTelegraph(EnemyDefinition enemy)
    {
        if (!gameplayPaused && bellWarden != null && enemy == bellWarden && resonance != null && !resonance.isPlaying)
            Play(resonance, bell, bellVolume);
    }

    internal void SetGameplayPaused(bool paused)
    {
        if (gameplayPaused == paused)
            return;

        gameplayPaused = paused;
        SetPaused(ambience, paused);
        SetPaused(gameplay, paused);
        SetPaused(resonance, paused);
    }

    private void PlayGameplay(AudioClip clip, float volume)
    {
        if (!gameplayPaused)
            Play(gameplay, clip, volume);
    }

    private void Play(AudioSource source, AudioClip clip, float volume)
    {
        if (isActiveAndEnabled && source != null && clip != null)
            source.PlayOneShot(clip, volume);
    }

    private static void SetPaused(AudioSource source, bool paused)
    {
        if (source == null)
            return;
        if (paused)
            source.Pause();
        else
            source.UnPause();
    }
}
