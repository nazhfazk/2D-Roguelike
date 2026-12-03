using System;
using UnityEngine;

public enum EventChoiceKind
{
    Exchange,
    LockerRisk,
    EquipmentSalvage,
    Leave
}

[Serializable]
public sealed class EventChoice
{
    [SerializeField] private string id;
    [SerializeField] private string label;
    [SerializeField] private EventChoiceKind kind;
    [SerializeField, Min(0)] private int airCost;
    [SerializeField, Min(0)] private int healthCost;
    [SerializeField, Min(0)] private int healthRecovery;
    [SerializeField, Min(0)] private int airRecovery;
    [SerializeField, Min(0)] private int staminaRecovery;
    [SerializeField, Range(0f, 1f)] private float successChance;
    [SerializeField, Min(0)] private int failureDamage;
    [SerializeField, TextArea] private string successMessage;
    [SerializeField, TextArea] private string failureMessage;

    public string Id => id;
    public string Label => label;
    public EventChoiceKind Kind => kind;
    public int AirCost => airCost;
    public int HealthCost => healthCost;
    public int HealthRecovery => healthRecovery;
    public int AirRecovery => airRecovery;
    public int StaminaRecovery => staminaRecovery;
    public float SuccessChance => successChance;
    public int FailureDamage => failureDamage;
    public string SuccessMessage => successMessage;
    public string FailureMessage => failureMessage;
}
