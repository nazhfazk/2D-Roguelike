using System;
using System.Collections.Generic;
using System.Linq;

public static class RewardGenerator
{
    public static void ValidateCatalog(IReadOnlyList<EquipmentDefinition> catalog, int healthRecovery, int airRecovery)
    {
        if (catalog == null || catalog.Count == 0)
            throw new ArgumentException("Assign an equipment reward catalog.");
        if (healthRecovery <= 0 || airRecovery <= 0)
            throw new ArgumentException("Reward recovery amounts must be positive.");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in catalog)
        {
            if (!IsValidEquipment(item))
                throw new ArgumentException($"Invalid equipment reward definition: {(item == null ? "(missing)" : item.name)}.");
            if (!ids.Add(item.Id))
                throw new ArgumentException($"Duplicate equipment reward ID: {item.Id}.");
        }
    }

    internal static bool IsValidEquipment(EquipmentDefinition item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.DisplayName) ||
            item.Icon == null || item.AttackDamageBonus < 0 || !float.IsFinite(item.AttackIntervalAdjustment) ||
            item.MaxHealthBonus < 0 || !float.IsFinite(item.EnemyDamageReduction) ||
            item.EnemyDamageReduction is < 0f or > 1f || item.TravelAirDiscount < 0 ||
            !float.IsFinite(item.StaminaRegenBonus) || item.StaminaRegenBonus < 0f)
            return false;

        bool weapon = item.AttackDamageBonus != 0 || item.AttackIntervalAdjustment != 0f;
        bool gear = item.MaxHealthBonus != 0 || item.EnemyDamageReduction != 0f;
        bool charm = item.TravelAirDiscount != 0 || item.StaminaRegenBonus != 0f;
        return item.Slot switch
        {
            EquipmentSlot.Weapon => weapon && !gear && !charm,
            EquipmentSlot.Gear => gear && !weapon && !charm,
            EquipmentSlot.Charm => charm && !weapon && !gear,
            _ => false
        };
    }

    public static IReadOnlyList<RewardOffer> Generate(RunState state, string encounterId,
        IReadOnlyList<EquipmentDefinition> catalog, int healthRecovery, int airRecovery, bool equipmentOnly = false)
    {
        var pool = catalog.OrderBy(item => item.Id, StringComparer.Ordinal)
            .Where(item => state.GetEquipment(item.Slot)?.Id != item.Id)
            .Select(item => new RewardOffer(item)).ToList();
        if (!equipmentOnly && state.Health > 0 && state.Health < state.MaxHealth)
            pool.Add(new RewardOffer(RewardType.Health, healthRecovery));
        if (!equipmentOnly && state.Air < state.MaxAir)
            pool.Add(new RewardOffer(RewardType.Air, airRecovery));

        var random = new Random(GetSeed(state.Seed, state.StageIndex, encounterId));
        var offers = new RewardOffer[Math.Min(3, pool.Count)];
        for (int i = 0; i < offers.Length; i++)
        {
            int index = random.Next(pool.Count);
            offers[i] = pool[index];
            pool.RemoveAt(index);
        }
        return Array.AsReadOnly(offers);
    }

    private static int GetSeed(int runSeed, int stage, string encounterId)
    {
        // Stable reward salt and encounter key, independent of the route generator.
        unchecked
        {
            uint hash = 0x52455744;
            hash = (hash ^ (uint)runSeed) * 16777619;
            hash = (hash ^ (uint)stage) * 16777619;
            foreach (char character in encounterId)
                hash = (hash ^ character) * 16777619;
            return (int)hash;
        }
    }
}
