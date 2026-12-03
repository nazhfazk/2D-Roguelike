using System;
using System.Collections.Generic;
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
    [Header("Combat and Boss only")]
    [SerializeField] private EnemyDefinition enemy;
    [Header("Event only")]
    [SerializeField, TextArea] private string eventNarrative;
    [SerializeField] private Sprite eventIllustration;
    [SerializeField] private EventChoice[] eventChoices = Array.Empty<EventChoice>();

    public string Id => id;
    public string DisplayName => displayName;
    public EncounterType Type => type;
    public bool RiskyTravel => riskyTravel;
    public string Description => description;
    public EnemyDefinition Enemy => enemy;
    public string EventNarrative => eventNarrative;
    public Sprite EventIllustration => eventIllustration;
    public IReadOnlyList<EventChoice> EventChoices => Array.AsReadOnly(eventChoices ?? Array.Empty<EventChoice>());
}
