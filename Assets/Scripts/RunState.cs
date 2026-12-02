using System;

public sealed class RunState
{
    private int lastCompletedEncounter;
    private EquipmentDefinition weapon;
    private EquipmentDefinition gear;
    private EquipmentDefinition charm;

    public RunState(int seed, int maxHealth, int maxStamina, int maxAir, int startingAir)
    {
        Seed = seed;
        BaseMaxHealth = Math.Max(1, maxHealth);
        MaxStamina = Math.Max(1, maxStamina);
        MaxAir = Math.Max(1, maxAir);
        Health = MaxHealth;
        Stamina = MaxStamina;
        Air = Math.Clamp(startingAir, 0, MaxAir);
    }

    public int Seed { get; }
    public int StageIndex { get; private set; } = 1;
    public int BaseMaxHealth { get; }
    public int MaxHealth => BaseMaxHealth + (gear?.MaxHealthBonus ?? 0);
    public int Health { get; private set; }
    public int MaxStamina { get; }
    public float Stamina { get; private set; }
    public int MaxAir { get; }
    public int Air { get; private set; }
    public bool IsDrowning => Air == 0;

    public EquipmentDefinition GetEquipment(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.Weapon => weapon,
        EquipmentSlot.Gear => gear,
        EquipmentSlot.Charm => charm,
        _ => null
    };

    internal bool TryEquip(EquipmentDefinition item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.Id) || Health == 0)
            return false;

        switch (item.Slot)
        {
            case EquipmentSlot.Weapon:
                weapon = item;
                break;
            case EquipmentSlot.Gear:
                gear = item;
                Health = Math.Min(Health, MaxHealth);
                break;
            case EquipmentSlot.Charm:
                charm = item;
                break;
            default:
                return false;
        }

        return true;
    }

    public int GetAttackDamage(int baseDamage) => Math.Max(1, baseDamage + (weapon?.AttackDamageBonus ?? 0));

    public float GetAttackInterval(float baseInterval) =>
        Math.Max(0.01f, baseInterval + (weapon?.AttackIntervalAdjustment ?? 0f));

    public int GetEnemyCombatDamage(int baseDamage)
    {
        if (baseDamage <= 0)
            return 0;

        float reduction = Math.Clamp(gear?.EnemyDamageReduction ?? 0f, 0f, 1f);
        return Math.Max(1, (int)Math.Round(baseDamage * (1d - reduction), MidpointRounding.AwayFromZero));
    }

    public int GetTravelAirCost(int baseCost) => Math.Max(0, baseCost - (charm?.TravelAirDiscount ?? 0));

    public float GetStaminaRegenRate(float baseRate) => baseRate * (1f + (charm?.StaminaRegenBonus ?? 0f));

    internal void AdvanceStage()
    {
        StageIndex++;
    }

    internal void ConsumeAir(int amount)
    {
        if (amount > 0)
            Air = Math.Max(0, Air - amount);
    }

    internal void RecoverAir(int amount)
    {
        if (amount > 0)
            Air += Math.Min(amount, MaxAir - Air);
    }

    internal void RecoverHealth(int amount)
    {
        if (amount > 0 && Health > 0)
            Health += Math.Min(amount, MaxHealth - Health);
    }

    // Completion IDs increase within a run, including encounters that incur no penalty.
    internal bool TryMarkEncounterCompleted(int encounterId)
    {
        if (encounterId <= lastCompletedEncounter)
            return false;

        lastCompletedEncounter = encounterId;
        return true;
    }

    internal void TakeDamage(int damage)
    {
        if (damage > 0)
            Health = Math.Max(0, Health - damage);
    }

    internal bool TrySpendStamina(int cost)
    {
        if (cost <= 0 || cost > Stamina)
            return false;

        Stamina -= cost;
        return true;
    }

    internal void RegenerateStamina(float amount)
    {
        if (amount > 0f)
            Stamina = Math.Min(MaxStamina, Stamina + amount);
    }
}
