using System;
using System.Collections.Generic;
using System.Linq;

public static class RouteGenerator
{
    public const int Version = 1;
    private const int ChoiceStageCount = 3;
    private const int FinalStage = 5;
    private const string BossId = "bell-warden";

    public static ExpeditionRoute Generate(int seed, IReadOnlyList<EncounterDefinition> definitions)
    {
        Validate(definitions);
        var ordered = definitions.OrderBy(definition => definition.Id, StringComparer.Ordinal).ToArray();
        var opening = ordered.Where(definition => definition.Type == EncounterType.Combat &&
            !definition.RiskyTravel).ToArray();
        var choices = ordered.Where(definition => definition.Type != EncounterType.Boss).ToArray();
        var supplies = choices.Where(definition => definition.Type == EncounterType.Supply).ToArray();
        var risky = choices.Where(definition => definition.RiskyTravel).ToArray();
        var boss = ordered.Single(definition => definition.Type == EncounterType.Boss);
        var random = new Random(seed);
        var stages = new RouteStage[FinalStage];
        stages[0] = new RouteStage(1, new RouteOption(1, Pick(opening, random), TravelCost.None));

        var slots = new EncounterDefinition[ChoiceStageCount * 2];
        var usedEvents = new HashSet<string>(StringComparer.Ordinal);
        int supplySlot = random.Next(slots.Length);
        slots[supplySlot] = Pick(supplies, random);

        // Reserve the constraints before filling optional slots so no redraws are needed.
        if (!slots[supplySlot].RiskyTravel && risky.Length > 0)
        {
            int riskySlot = random.Next(slots.Length - 1);
            if (riskySlot >= supplySlot)
                riskySlot++;

            slots[riskySlot] = Pick(risky, random);
            if (slots[riskySlot].Type == EncounterType.Event)
                usedEvents.Add(slots[riskySlot].Id);
        }

        for (int slot = 0; slot < slots.Length; slot++)
        {
            if (slots[slot] != null)
                continue;

            int partnerSlot = slot % 2 == 0 ? slot + 1 : slot - 1;
            var partner = slots[partnerSlot];
            var eligible = choices.Where(definition => definition != partner &&
                (definition.Type != EncounterType.Event || !usedEvents.Contains(definition.Id))).ToArray();
            slots[slot] = Pick(eligible, random);
            if (slots[slot].Type == EncounterType.Event)
                usedEvents.Add(slots[slot].Id);
        }

        for (int row = 0; row < ChoiceStageCount; row++)
        {
            int stage = row + 2;
            stages[stage - 1] = new RouteStage(stage,
                MakeOption(stage, slots[row * 2]), MakeOption(stage, slots[row * 2 + 1]));
        }

        stages[FinalStage - 1] = new RouteStage(FinalStage, new RouteOption(FinalStage, boss, TravelCost.Standard));
        return new ExpeditionRoute(seed, Version, stages);
    }

    private static RouteOption MakeOption(int stage, EncounterDefinition definition)
    {
        return new RouteOption(stage, definition, definition.RiskyTravel ? TravelCost.Risky : TravelCost.Standard);
    }

    private static EncounterDefinition Pick(EncounterDefinition[] options, Random random)
    {
        return options[random.Next(options.Length)];
    }

    private static void Validate(IReadOnlyList<EncounterDefinition> definitions)
    {
        if (definitions == null || definitions.Count == 0)
            throw new ArgumentException("Assign encounter definitions to the route catalog.", nameof(definitions));

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var definition in definitions)
        {
            if (definition == null)
                throw new ArgumentException("The route catalog contains a missing encounter definition.", nameof(definitions));

            if (string.IsNullOrWhiteSpace(definition.Id) || string.IsNullOrWhiteSpace(definition.DisplayName))
                throw new ArgumentException("Every encounter needs an ID and display name.", nameof(definitions));

            if (!ids.Add(definition.Id))
                throw new ArgumentException($"Duplicate encounter ID '{definition.Id}'.", nameof(definitions));

            if (!Enum.IsDefined(typeof(EncounterType), definition.Type))
                throw new ArgumentException($"Invalid encounter type for '{definition.Id}'.", nameof(definitions));

            if (definition.RiskyTravel && string.IsNullOrWhiteSpace(definition.Description))
                throw new ArgumentException($"Risky encounter '{definition.Id}' needs a trade-off description.", nameof(definitions));
        }

        if (!definitions.Any(definition => definition.Type == EncounterType.Combat && !definition.RiskyTravel))
            throw new ArgumentException("The route needs a standard combat definition for the opening.", nameof(definitions));

        if (!definitions.Any(definition => definition.Type == EncounterType.Supply))
            throw new ArgumentException("The route needs a supply definition offering Air recovery.", nameof(definitions));

        var bosses = definitions.Where(definition => definition.Type == EncounterType.Boss).ToArray();
        if (bosses.Length != 1 || bosses[0].Id != BossId || bosses[0].RiskyTravel)
            throw new ArgumentException($"The route needs exactly one standard boss with ID '{BossId}'.", nameof(definitions));
    }
}
