using System;
using System.Text;
using UnityEngine;

public class RunController : MonoBehaviour
{
    public enum RunPhase
    {
        Active,
        EncounterCleared,
        Preparing,
        SequenceComplete,
        Defeat
    }

    private const int FinalTestEncounter = 2;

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
    public RunPhase Phase { get; private set; }

    private void Awake()
    {
        int seed = useFixedSeed ? fixedSeed : Guid.NewGuid().GetHashCode();
        State = new RunState(seed, maxHealth, maxStamina, maxAir, startingAir);
        playerResources.Initialize(State);
        try
        {
            Route = RouteGenerator.Generate(State.Seed, routeCatalog);
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"Cannot generate expedition route: {exception.Message}", this);
        }
    }

    public void ConsumeTravelAir(bool risky)
    {
        playerResources.ConsumeAir(risky ? riskyTravelCost : standardTravelCost);
    }

    public void RecoverSupplyAir()
    {
        playerResources.RecoverAir(supplyAirRecovery);
    }

    // Call after encounter resource effects. True means this completion was accepted.
    public bool CompleteEncounter(int encounterId)
    {
        if (Phase != RunPhase.Active || playerResources.IsCombatActive || encounterId != State.StageIndex ||
            !playerResources.ApplyEncounterCompletion(encounterId, drowningDamage))
            return false;

        if (playerResources.IsDefeated)
            EndRun(RunPhase.Defeat);
        else if (encounterId == FinalTestEncounter)
            EndRun(RunPhase.SequenceComplete);
        else
            Phase = RunPhase.EncounterCleared;

        return true;
    }

    internal void MarkDefeated()
    {
        EndRun(RunPhase.Defeat);
    }

    internal bool TryAdvanceEncounter()
    {
        if (Phase != RunPhase.EncounterCleared)
            return false;

        Phase = RunPhase.Preparing;
        ConsumeTravelAir(false);
        State.AdvanceStage();
        return true;
    }

    internal void BeginPreparedEncounter()
    {
        playerResources.SetCombatActive(true);
        Phase = RunPhase.Active;
    }

    private void EndRun(RunPhase outcome)
    {
        Phase = outcome;
        playerResources.enabled = false;
    }

#if UNITY_EDITOR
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
                int airCost = option.Cost == TravelCost.None ? 0 :
                    option.Cost == TravelCost.Risky ? riskyTravelCost : standardTravelCost;
                report.AppendLine().Append($"  {definition.DisplayName} [{definition.Id}, {definition.Type}] " +
                    $"— {option.Cost} ({airCost} Air)");
                if (definition.Type == EncounterType.Supply)
                    report.Append($"; Air recovery opportunity (+{supplyAirRecovery} planned)");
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
            ConsumeTravelAir(false);
    }

    [ContextMenu("Development/Consume Risky Travel Air")]
    private void DebugConsumeRiskyAir()
    {
        if (Application.isPlaying)
            ConsumeTravelAir(true);
    }

    [ContextMenu("Development/Recover Supply Air")]
    private void DebugRecoverSupplyAir()
    {
        if (Application.isPlaying)
            RecoverSupplyAir();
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
