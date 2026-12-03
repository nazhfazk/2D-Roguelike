using System;
using System.Collections.Generic;
using System.Text;

internal static class EventResolver
{
    internal static void Validate(EncounterDefinition encounter)
    {
        var choices = encounter.EventChoices;
        if (string.IsNullOrWhiteSpace(encounter.EventNarrative) || choices.Count != 3)
            throw new ArgumentException($"Event '{encounter.Id}' needs a narrative and three choices.");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < choices.Count; i++)
        {
            var choice = choices[i];
            if (!IsValid(choice) || !ids.Add(choice.Id) || (choice.Kind == EventChoiceKind.Leave) != (i == 2))
                throw new ArgumentException($"Event '{encounter.Id}' has an invalid or duplicate choice at position {i + 1}.");
        }
    }

    private static bool IsValid(EventChoice choice)
    {
        if (choice == null || string.IsNullOrWhiteSpace(choice.Id) || string.IsNullOrWhiteSpace(choice.Label) ||
            string.IsNullOrWhiteSpace(choice.SuccessMessage) || choice.AirCost < 0 || choice.HealthCost < 0 ||
            choice.HealthRecovery < 0 || choice.AirRecovery < 0 || choice.StaminaRecovery < 0 ||
            !float.IsFinite(choice.SuccessChance) || choice.SuccessChance is < 0f or > 1f || choice.FailureDamage < 0)
            return false;

        bool costs = choice.AirCost > 0 || choice.HealthCost > 0;
        bool recovery = choice.HealthRecovery > 0 || choice.AirRecovery > 0 || choice.StaminaRecovery > 0;
        bool noRisk = choice.SuccessChance == 0 && choice.FailureDamage == 0;
        return choice.Kind switch
        {
            EventChoiceKind.Exchange => costs && recovery && noRisk,
            EventChoiceKind.LockerRisk => !costs && !recovery && choice.FailureDamage > 0 &&
                !string.IsNullOrWhiteSpace(choice.FailureMessage),
            EventChoiceKind.EquipmentSalvage => costs && !recovery && noRisk,
            EventChoiceKind.Leave => !costs && !recovery && noRisk,
            _ => false
        };
    }

    internal static string GetUnavailableReason(RunState state, EventChoice choice)
    {
        if (state.Air < choice.AirCost)
            return $"Requires {choice.AirCost} Air.";
        if (state.Health <= choice.HealthCost)
            return $"Requires more than {choice.HealthCost} HP.";
        return null;
    }

    internal static (string Message, bool EquipmentSalvage) Apply(RunState state, PlayerResources resources,
        string encounterId, EventChoice choice)
    {
        bool failed = choice.Kind == EventChoiceKind.LockerRisk &&
            new Random(GetSeed(state.Seed, state.StageIndex, encounterId, choice.Id)).NextDouble() >= choice.SuccessChance;
        var message = new StringBuilder(failed ? choice.FailureMessage : choice.SuccessMessage);
        var effects = new List<string>(3);
        if (choice.AirCost > 0)
        {
            resources.ConsumeAir(choice.AirCost);
            effects.Add($"Spent {choice.AirCost} Air");
        }
        if (choice.HealthCost > 0)
        {
            resources.TakeDamage(choice.HealthCost);
            effects.Add($"Sacrificed {choice.HealthCost} HP");
        }
        if (failed)
        {
            int before = state.Health;
            resources.TakeDamage(choice.FailureDamage);
            effects.Add($"Lost {before - state.Health} HP");
        }
        if (choice.HealthRecovery > 0)
        {
            int before = state.Health;
            resources.RecoverHealth(choice.HealthRecovery);
            effects.Add($"Recovered {state.Health - before} HP");
        }
        if (choice.AirRecovery > 0)
        {
            int before = state.Air;
            resources.RecoverAir(choice.AirRecovery);
            effects.Add($"Recovered {state.Air - before} Air");
        }
        if (choice.StaminaRecovery > 0)
        {
            float before = state.Stamina;
            resources.RecoverStamina(choice.StaminaRecovery);
            effects.Add($"Recovered {state.Stamina - before:0.#} Stamina");
        }
        if (effects.Count > 0)
            message.AppendLine().Append(string.Join(" · ", effects));

        return (message.ToString(), !failed && choice.Kind is (EventChoiceKind.LockerRisk or EventChoiceKind.EquipmentSalvage));
    }

    private static int GetSeed(int seed, int stage, string encounterId, string choiceId)
    {
        unchecked
        {
            uint hash = 0x45564E54; // Separate stream from routes and reward sampling.
            hash = (hash ^ (uint)seed) * 16777619;
            hash = (hash ^ (uint)stage) * 16777619;
            foreach (char character in encounterId)
                hash = (hash ^ character) * 16777619;
            hash = (hash ^ 0xFFu) * 16777619;
            foreach (char character in choiceId)
                hash = (hash ^ character) * 16777619;
            return (int)hash;
        }
    }
}
