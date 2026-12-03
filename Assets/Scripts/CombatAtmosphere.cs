using UnityEngine;

public sealed class CombatAtmosphere : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] corridorLayers;
    [SerializeField] private ParticleSystem silt;
    [SerializeField] private Color bossTint = new Color(.79f, .86f, .98f);
    [SerializeField] private Color bossSiltColor = new Color(.52f, .72f, .88f, .46f);
    [SerializeField, Min(0f)] private float bossSiltEmissionMultiplier = 1.2f;

    [SerializeField] private ParticleSystem impact;
    [SerializeField] private SpriteRenderer impactAnchor;
    [SerializeField] private Vector2 impactOffset = new Vector2(.15f, -.1f);
    [SerializeField, Min(1)] private int hitParticles = 10;
    [SerializeField, Min(1)] private int counterParticles = 17;

    private Color[] normalColors;
    private ParticleSystem.MinMaxGradient normalSiltColor;
    private float normalSiltEmission;
    private bool bossAtmosphere;

    private void Awake()
    {
        normalColors = new Color[corridorLayers.Length];
        for (int i = 0; i < corridorLayers.Length; i++)
            normalColors[i] = corridorLayers[i].color;

        normalSiltColor = silt.main.startColor;
        normalSiltEmission = silt.emission.rateOverTimeMultiplier;
    }

    internal void SetBossAtmosphere(bool active)
    {
        if (bossAtmosphere == active)
            return;

        bossAtmosphere = active;
        for (int i = 0; i < corridorLayers.Length; i++)
        {
            Color color = normalColors[i];
            if (active)
            {
                color.r *= bossTint.r;
                color.g *= bossTint.g;
                color.b *= bossTint.b;
            }
            corridorLayers[i].color = color;
        }

        var main = silt.main;
        main.startColor = active ? new ParticleSystem.MinMaxGradient(bossSiltColor) : normalSiltColor;
        var emission = silt.emission;
        emission.rateOverTimeMultiplier = normalSiltEmission * (active ? bossSiltEmissionMultiplier : 1f);
    }

    internal void PlayImpact(bool counter)
    {
        // World simulation leaves an earlier burst at its point of contact.
        impact.transform.position = impactAnchor.bounds.center + (Vector3)impactOffset;
        if (!impact.isPlaying)
            impact.Play();
        impact.Emit(counter ? counterParticles : hitParticles);
    }

    internal void ClearImpacts() => impact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
}
