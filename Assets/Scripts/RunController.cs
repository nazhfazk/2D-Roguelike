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
        AwaitingRouteSelection,
        NonCombatInteraction,
        Preparing,
        ExpeditionComplete,
        Defeat
    }

    [SerializeField] private PlayerResources playerResources;
    [SerializeField] private EncounterDefinition[] routeCatalog;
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
    public int SupplyAirRecovery => supplyAirRecovery;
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
        }
    }

    public int GetTravelAirCost(RouteOption option) => option.Cost switch
    {
        TravelCost.None => 0,
        TravelCost.Risky => State.GetTravelAirCost(riskyTravelCost),
        _ => State.GetTravelAirCost(standardTravelCost)
    };

    public bool TryEquip(EquipmentDefinition item)
    {
        if (!isActiveAndEnabled || !playerResources.isActiveAndEnabled || playerResources.IsCombatActive ||
            Phase is not (RunPhase.AwaitingRouteSelection or RunPhase.NonCombatInteraction) || !State.TryEquip(item))
            return false;

        playerResources.RefreshHealth();
        EquipmentChanged?.Invoke();
        return true;
    }

    internal bool CompleteCombat(int encounterId)
    {
        return Phase == RunPhase.ActiveCombat && CompleteEncounter(encounterId);
    }

    internal bool CompleteInteraction(int encounterId)
    {
        if (Phase != RunPhase.NonCombatInteraction)
            return false;

        int airRecovery = CurrentOption.Definition.Type == EncounterType.Supply ? supplyAirRecovery : 0;
        return CompleteEncounter(encounterId, airRecovery);
    }

    private bool CompleteEncounter(int encounterId, int airRecovery = 0)
    {
        if (playerResources.IsCombatActive || encounterId != State.StageIndex ||
            !playerResources.ApplyEncounterCompletion(encounterId, drowningDamage, airRecovery))
            return false;

        if (playerResources.IsDefeated)
            EndRun(RunPhase.Defeat);
        else if (encounterId == Route.Stages.Count)
            EndRun(RunPhase.ExpeditionComplete);
        else
            Phase = RunPhase.AwaitingRouteSelection;

        return true;
    }

    internal void MarkDefeated()
    {
        if (Phase == RunPhase.ActiveCombat && playerResources.IsDefeated)
            EndRun(RunPhase.Defeat);
    }

    public bool TrySelectNextOption(RouteOption option)
    {
        if (option == null || option.DestinationStage != State.StageIndex + 1 ||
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

    private void EndRun(RunPhase outcome)
    {
        Phase = outcome;
        playerResources.enabled = false;
    }

#if UNITY_EDITOR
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
