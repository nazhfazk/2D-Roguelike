using System;

public sealed class RunState
{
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
    public int StageIndex { get; } = 1;
    public int MaxHealth { get; }
    public int Health { get; private set; }
    public int MaxStamina { get; }
    public float Stamina { get; private set; }
    public int MaxAir { get; }
    public int Air { get; }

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
