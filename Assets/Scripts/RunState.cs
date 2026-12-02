using System;

public sealed class RunState
{
    private int lastCompletedEncounter;

    public RunState(int seed, int maxHealth, int maxStamina, int maxAir, int startingAir)
    {
        Seed = seed;
        MaxHealth = Math.Max(1, maxHealth);
        MaxStamina = Math.Max(1, maxStamina);
        MaxAir = Math.Max(1, maxAir);
        Health = MaxHealth;
        Stamina = MaxStamina;
        Air = Math.Clamp(startingAir, 0, MaxAir);
    }

    public int Seed { get; }
    public int StageIndex { get; private set; } = 1;
    public int MaxHealth { get; }
    public int Health { get; private set; }
    public int MaxStamina { get; }
    public float Stamina { get; private set; }
    public int MaxAir { get; }
    public int Air { get; private set; }
    public bool IsDrowning => Air == 0;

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
