using UnityEngine;

public enum EncounterType
{
    Combat,
    Event,
    Supply,
    Boss
}

[CreateAssetMenu(menuName = "Below the Bell/Encounter Definition")]
public sealed class EncounterDefinition : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private EncounterType type;
    [SerializeField] private bool riskyTravel;
    [SerializeField, TextArea] private string description;

    public string Id => id;
    public string DisplayName => displayName;
    public EncounterType Type => type;
    public bool RiskyTravel => riskyTravel;
    public string Description => description;
}
