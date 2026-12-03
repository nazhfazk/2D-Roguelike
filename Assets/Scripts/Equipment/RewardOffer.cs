using System;

public enum RewardType
{
    Equipment,
    Health,
    Air
}

public sealed class RewardOffer
{
    internal RewardOffer(EquipmentDefinition equipment)
    {
        Type = RewardType.Equipment;
        Equipment = equipment;
    }

    internal RewardOffer(RewardType type, int amount)
    {
        Type = type;
        Amount = amount;
    }

    public RewardType Type { get; }
    public EquipmentDefinition Equipment { get; }
    public int Amount { get; }
    public string DisplayName => Type switch
    {
        RewardType.Equipment => Equipment.DisplayName,
        RewardType.Health => "Medical Salvage",
        _ => "Air Canister"
    };

    public int GetRecovery(RunState state) => Type switch
    {
        RewardType.Health when state.Health > 0 => Math.Min(Amount, state.MaxHealth - state.Health),
        RewardType.Air => Math.Min(Amount, state.MaxAir - state.Air),
        _ => 0
    };
}
