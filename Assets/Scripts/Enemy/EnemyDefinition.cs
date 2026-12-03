using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyAttackType
{
    LeftSweep,
    RightSweep,
    CenterSlam,
    DoubleStrike
}

[CreateAssetMenu(menuName = "Below the Bell/Enemy Definition")]
public sealed class EnemyDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string id;
    [SerializeField] private string displayName;

    [Header("Combat")]
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField, Min(1)] private int attackDamage = 20;
    [SerializeField, Min(0.01f)] private float idleDuration = 1.5f;
    [SerializeField, Min(0.01f)] private float telegraphDuration = 1f;
    [SerializeField, Min(0.01f)] private float recoveryDuration = 1.2f;
    [SerializeField] private EnemyAttackType[] attackSequence;
    [SerializeField, Min(0.01f)] private float doubleStrikeFollowUpTelegraphDuration = 0.8f;
    [SerializeField, Min(0.01f)] private float doubleStrikeRecoveryDuration = 2f;

    [Header("Presentation")]
    [SerializeField] private Sprite initialSprite;
    [SerializeField] private RuntimeAnimatorController idleController;
    [SerializeField, Min(0.01f)] private float visualScale = 1f;

    public string Id => id;
    public string DisplayName => displayName;
    public int MaxHealth => maxHealth;
    public int AttackDamage => attackDamage;
    public float IdleDuration => idleDuration;
    public float TelegraphDuration => telegraphDuration;
    public float RecoveryDuration => recoveryDuration;
    public float DoubleStrikeFollowUpTelegraphDuration => doubleStrikeFollowUpTelegraphDuration;
    public float DoubleStrikeRecoveryDuration => doubleStrikeRecoveryDuration;
    public IReadOnlyList<EnemyAttackType> AttackSequence => Array.AsReadOnly(attackSequence ?? Array.Empty<EnemyAttackType>());
    public Sprite InitialSprite => initialSprite;
    public RuntimeAnimatorController IdleController => idleController;
    public float VisualScale => visualScale;

    internal void Validate(string encounterId)
    {
        string context = $"Enemy definition '{name}' (ID '{id}') for encounter '{encounterId}'";
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException($"{context} needs an ID and display name.");
        if (maxHealth <= 0 || attackDamage <= 0)
            throw new ArgumentException($"{context} needs positive HP and attack damage.");
        if (!IsPositiveFinite(idleDuration) || !IsPositiveFinite(telegraphDuration) || !IsPositiveFinite(recoveryDuration))
            throw new ArgumentException($"{context} needs positive, finite attack durations.");
        if (initialSprite == null || !IsPositiveFinite(visualScale))
            throw new ArgumentException($"{context} needs an initial Sprite and positive, finite visual scale.");
        if (attackSequence == null || attackSequence.Length == 0)
            throw new ArgumentException($"{context} needs an authored attack sequence.");
        foreach (var attack in attackSequence)
        {
            if (attack is not (EnemyAttackType.LeftSweep or EnemyAttackType.RightSweep or
                EnemyAttackType.CenterSlam or EnemyAttackType.DoubleStrike))
                throw new ArgumentException($"{context} has an unsupported attack in its sequence: {attack}.");
            if (attack == EnemyAttackType.DoubleStrike &&
                (!IsPositiveFinite(doubleStrikeFollowUpTelegraphDuration) || !IsPositiveFinite(doubleStrikeRecoveryDuration)))
                throw new ArgumentException($"{context} needs positive, finite Double Strike follow-up telegraph and recovery durations.");
        }
    }

    private static bool IsPositiveFinite(float value) => float.IsFinite(value) && value > 0f;
}
