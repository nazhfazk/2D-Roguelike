using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class RunController : MonoBehaviour
{
    public enum RunPhase
    {
        ConfigurationError,
        ActiveCombat,
        AwaitingRewardSelection,
        AwaitingRouteSelection,
        NonCombatInteraction,
        AwaitingEventOutcome,
        Preparing,
        ExpeditionComplete,
        Defeat
    }

    [SerializeField] private PlayerResources playerResources;
    [SerializeField] private PauseController pause;
    [SerializeField] private EncounterDefinition[] routeCatalog;
    [SerializeField] private EquipmentDefinition[] equipmentCatalog;
    [SerializeField, Min(1)] private int medicalSalvageRecovery = 20;
    [SerializeField, Min(1)] private int airCanisterRecovery = 15;
    [SerializeField] private bool useFixedSeed;
    [SerializeField] private int fixedSeed = 12345;
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField, Min(1)] private int maxStamina = 100;
    [SerializeField, Min(1)] private int maxAir = 100;
    [SerializeField, Min(0)] private int startingAir = 70;
    [SerializeField, Min(0)] private int standardTravelCost = 15;
    [SerializeField, Min(0)] private int riskyTravelCost = 25;
    [SerializeField, Min(0)] private int supplyAirRecovery = 25;
    [SerializeField, Min(0)] private int drowningDamage = 15;

    public RunState State { get; private set; }
    public ExpeditionRoute Route { get; private set; }
    public RouteOption CurrentOption { get; private set; }
    public RunPhase Phase { get; private set; }
    internal bool BlocksGameplay => pause != null && pause.BlocksGameplay;
    internal bool BlocksGameplayInput => pause != null && pause.BlocksGameplayInput;
    public int SupplyAirRecovery => supplyAirRecovery;
    internal int GetSupplyAirRecovery(int arrivalAir) => Math.Min(supplyAirRecovery, State.MaxAir - arrivalAir);
    public string EventOutcome { get; private set; }
    public string DefeatReason { get; private set; }
    public IReadOnlyList<RewardOffer> PendingRewards { get; private set; } = Array.Empty<RewardOffer>();
    internal event Action EquipmentChanged;
    public IReadOnlyList<RouteOption> NextOptions => Phase == RunPhase.AwaitingRouteSelection
        ? Route.Stages[State.StageIndex].Options
        : Array.Empty<RouteOption>();

    private void Awake()
    {
        int seed = useFixedSeed ? fixedSeed : Guid.NewGuid().GetHashCode();
        State = new RunState(seed, maxHealth, maxStamina, maxAir, startingAir);
        playerResources.Initialize(State);
        playerResources.SetCombatActive(false);
        try
        {
            Route = RouteGenerator.Generate(State.Seed, routeCatalog);
            CurrentOption = Route.Stages[0].Options[0];
            Phase = RunPhase.Preparing;
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"Cannot generate expedition route: {exception.Message}", this);
            EndRun(RunPhase.ConfigurationError);
            return;
        }

        try
        {
            RewardGenerator.ValidateCatalog(equipmentCatalog, medicalSalvageRecovery, airCanisterRecovery);
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"Invalid expedition reward configuration: {exception.Message}", this);
            EndRun(RunPhase.ConfigurationError);
            return;
        }

        try
        {
            foreach (var definition in routeCatalog)
            {
                if (definition.Type == EncounterType.Event)
                    EventResolver.Validate(definition);
                else if (definition.Type is EncounterType.Combat or EncounterType.Boss)
                {
                    if (definition.Enemy == null)
                        throw new ArgumentException($"Encounter '{definition.Id}' needs an enemy definition.");
                    definition.Enemy.Validate(definition.Id);
                }
            }
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"Invalid expedition encounter configuration: {exception.Message}", this);
            EndRun(RunPhase.ConfigurationError);
        }
    }

    public int GetTravelAirCost(RouteOption option) => option.Cost switch
    {
        TravelCost.None => 0,
        TravelCost.Risky => State.GetTravelAirCost(riskyTravelCost),
        _ => State.GetTravelAirCost(standardTravelCost)
    };

    private bool TryApplyEquipment(EquipmentDefinition item)
    {
        if (!State.TryEquip(item))
            return false;

        playerResources.RefreshHealth();
        EquipmentChanged?.Invoke();
        return true;
    }

    public bool TryClaimReward(RewardOffer offer)
    {
        if (!CanResolveReward() || offer == null || !PendingRewards.Contains(offer))
            return false;

        // Remove this opportunity before applying effects or notifying equipment listeners.
        var offers = PendingRewards;
        PendingRewards = Array.Empty<RewardOffer>();
        switch (offer.Type)
        {
            case RewardType.Equipment:
                if (!RewardGenerator.IsValidEquipment(offer.Equipment) || !TryApplyEquipment(offer.Equipment))
                {
                    PendingRewards = offers;
                    return false;
                }
                break;
            case RewardType.Health:
                playerResources.RecoverHealth(offer.GetRecovery(State));
                break;
            case RewardType.Air:
                playerResources.RecoverAir(offer.GetRecovery(State));
                break;
        }
        Phase = RunPhase.AwaitingRouteSelection;
        return true;
    }

    public bool TrySkipReward()
    {
        if (!CanResolveReward())
            return false;

        PendingRewards = Array.Empty<RewardOffer>();
        Phase = RunPhase.AwaitingRouteSelection;
        return true;
    }

    private bool CanResolveReward() => !BlocksGameplayInput && isActiveAndEnabled && playerResources.isActiveAndEnabled &&
        Phase == RunPhase.AwaitingRewardSelection && PendingRewards.Count > 0 && !playerResources.IsDefeated;

    internal bool CompleteCombat(int encounterId)
    {
        return Phase == RunPhase.ActiveCombat && CompleteEncounter(encounterId);
    }

    internal bool CompleteInteraction(int encounterId)
    {
        if (BlocksGameplayInput || Phase != RunPhase.NonCombatInteraction || CurrentOption.Definition.Type != EncounterType.Supply)
            return false;

        return CompleteEncounter(encounterId, supplyAirRecovery);
    }

    public bool TryResolveEvent(EventChoice choice)
    {
        if (BlocksGameplayInput || !isActiveAndEnabled || Phase != RunPhase.NonCombatInteraction || choice == null ||
            CurrentOption.Definition.Type != EncounterType.Event || CurrentOption.DestinationStage != State.StageIndex ||
            playerResources.IsCombatActive || !CurrentOption.Definition.EventChoices.Contains(choice) ||
            EventResolver.GetUnavailableReason(State, choice) != null ||
            !playerResources.TryLockEncounterCompletion(State.StageIndex))
            return false;

        Phase = RunPhase.AwaitingEventOutcome;
        var result = EventResolver.Apply(State, playerResources, CurrentOption.Definition.Id, choice);
        EventOutcome = result.Message;
        if (!playerResources.IsDefeated)
        {
            int healthBeforeDrowning = State.Health;
            playerResources.ApplyDrowningDamage(drowningDamage);
            if (State.Health < healthBeforeDrowning)
                EventOutcome += $"\nDrowning cost {healthBeforeDrowning - State.Health} HP.";
        }

        if (playerResources.IsDefeated)
            EndRun(RunPhase.Defeat, EventOutcome);
        else if (result.EquipmentSalvage)
        {
            PendingRewards = GenerateRewards(equipmentOnly: true);
            if (PendingRewards.Count == 0)
                EventOutcome += "\nThere is no useful equipment left inside.";
        }

        return true;
    }

    public bool TryAcknowledgeEventOutcome()
    {
        if (BlocksGameplayInput || !isActiveAndEnabled || !playerResources.isActiveAndEnabled || playerResources.IsDefeated ||
            Phase != RunPhase.AwaitingEventOutcome || EventOutcome == null)
            return false;

        EventOutcome = null;
        Phase = PendingRewards.Count > 0 ? RunPhase.AwaitingRewardSelection : RunPhase.AwaitingRouteSelection;
        return true;
    }

    private bool CompleteEncounter(int encounterId, int airRecovery = 0)
    {
        if (playerResources.IsCombatActive || encounterId != State.StageIndex ||
            !playerResources.ApplyEncounterCompletion(encounterId, drowningDamage, airRecovery))
            return false;

        if (playerResources.IsDefeated)
            EndRun(RunPhase.Defeat, "Drowning proved fatal after the encounter.");
        else if (encounterId == Route.Stages.Count)
            EndRun(RunPhase.ExpeditionComplete);
        else if (CurrentOption.Definition.Type == EncounterType.Combat)
            BeginRewardSelection();
        else
            Phase = RunPhase.AwaitingRouteSelection;

        return true;
    }

    private void BeginRewardSelection()
    {
        PendingRewards = GenerateRewards(equipmentOnly: false);
        Phase = PendingRewards.Count > 0 ? RunPhase.AwaitingRewardSelection : RunPhase.AwaitingRouteSelection;
    }

    private IReadOnlyList<RewardOffer> GenerateRewards(bool equipmentOnly) =>
        RewardGenerator.Generate(State, CurrentOption.Definition.Id, equipmentCatalog,
            medicalSalvageRecovery, airCanisterRecovery, equipmentOnly);

    internal void MarkDefeated()
    {
        if (Phase == RunPhase.ActiveCombat && playerResources.IsDefeated)
            EndRun(RunPhase.Defeat, $"You fell in combat against {CurrentOption.Definition.Enemy.DisplayName}.");
    }

    public bool TrySelectNextOption(RouteOption option)
    {
        if (BlocksGameplayInput || option == null || option.DestinationStage != State.StageIndex + 1 ||
            !NextOptions.Contains(option))
            return false;

        Phase = RunPhase.Preparing;
        CurrentOption = option;
        playerResources.ConsumeAir(GetTravelAirCost(option));
        State.AdvanceStage();
        return true;
    }

    internal bool BeginPreparedEncounter()
    {
        if (Phase != RunPhase.Preparing || CurrentOption.DestinationStage != State.StageIndex)
            return false;

        bool combat = CurrentOption.Definition.Type is EncounterType.Combat or EncounterType.Boss;
        playerResources.SetCombatActive(combat);
        Phase = combat ? RunPhase.ActiveCombat : RunPhase.NonCombatInteraction;
        return true;
    }

    private void EndRun(RunPhase outcome, string defeatReason = null)
    {
        PendingRewards = Array.Empty<RewardOffer>();
        DefeatReason = defeatReason;
        Phase = outcome;
        playerResources.enabled = false;
    }

#if UNITY_EDITOR
    internal bool TryEquipForDevelopment(EquipmentDefinition item)
    {
        return isActiveAndEnabled && playerResources.isActiveAndEnabled && !playerResources.IsCombatActive &&
            Phase is (RunPhase.AwaitingRouteSelection or RunPhase.NonCombatInteraction) && TryApplyEquipment(item);
    }

    [ContextMenu("Development/Log Equipment and Effective Stats")]
    private void LogEquipment()
    {
        if (State == null)
            return;

        var report = new StringBuilder("Equipment");
        foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            report.AppendLine().Append($"{slot} — {State.GetEquipment(slot)?.DisplayName ?? "Empty"}");

        var combat = FindFirstObjectByType<PlayerCombat>(FindObjectsInactive.Include);
        if (combat != null)
            report.AppendLine().Append($"Attack — {combat.EffectiveAttackDamage} damage, {combat.EffectiveAttackInterval:0.00} s interval");
        var enemy = FindFirstObjectByType<EnemyAttack>(FindObjectsInactive.Include);
        if (enemy != null)
            report.AppendLine().Append($"Enemy hit — {enemy.EffectiveDamage} damage");
        report.AppendLine().Append($"HP — {State.Health}/{State.MaxHealth} (base max {State.BaseMaxHealth})");
        report.AppendLine().Append($"Travel — {State.GetTravelAirCost(standardTravelCost)} standard, {State.GetTravelAirCost(riskyTravelCost)} risky Air");
        report.AppendLine().Append($"Stamina regeneration — {playerResources.EffectiveStaminaRegenRate:0.##}/s during combat");
        Debug.Log(report.ToString(), this);
    }

    [ContextMenu("Development/Log Generated Route")]
    private void LogGeneratedRoute()
    {
        if (Route == null)
            return;

        var report = new StringBuilder($"Seed {Route.Seed} | Route generator v{Route.GeneratorVersion}");
        foreach (var stage in Route.Stages)
        {
            report.AppendLine().Append($"Stage {stage.Index}:");
            foreach (var option in stage.Options)
            {
                var definition = option.Definition;
                int airCost = GetTravelAirCost(option);
                report.AppendLine().Append($"  {definition.DisplayName} [{definition.Id}, {definition.Type}] " +
                    $"— {option.Cost} ({airCost} Air)");
                if (definition.Type == EncounterType.Supply)
                    report.Append($"; Air recovery opportunity (+{supplyAirRecovery})");
                if (!string.IsNullOrWhiteSpace(definition.Description))
                    report.Append($" — {definition.Description}");
            }
        }
        Debug.Log(report.ToString(), this);
    }

    [ContextMenu("Development/Consume Standard Travel Air")]
    private void DebugConsumeStandardAir()
    {
        if (Application.isPlaying)
            playerResources.ConsumeAir(standardTravelCost);
    }

    [ContextMenu("Development/Consume Risky Travel Air")]
    private void DebugConsumeRiskyAir()
    {
        if (Application.isPlaying)
            playerResources.ConsumeAir(riskyTravelCost);
    }

    [ContextMenu("Development/Recover 25 HP")]
    private void DebugRecoverHealth()
    {
        if (Application.isPlaying)
            playerResources.RecoverHealth(25);
    }

#endif

    [ContextMenu("Log Active Run Seed")]
    private void LogActiveRunSeed()
    {
        if (State != null)
            Debug.Log($"Run seed {State.Seed}, stage {State.StageIndex}", this);
    }
}
