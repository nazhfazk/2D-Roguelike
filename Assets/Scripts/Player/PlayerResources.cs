using UnityEngine;
using UnityEngine.UI;

public class PlayerResources : MonoBehaviour
{
    [SerializeField] private PauseController pause;
    [SerializeField] private SceneAudio sceneAudio;
    [SerializeField, Min(0f)] private float regenerationRate = 15f;
    [SerializeField, Min(0f)] private float regenerationDelay = 1f;
    [SerializeField] private Text healthLabel;
    [SerializeField] private RectTransform healthFill;
    [SerializeField] private Text staminaLabel;
    [SerializeField] private RectTransform staminaFill;
    [SerializeField] private Text airLabel;
    [SerializeField] private Text drowningLabel;
    [SerializeField] private RectTransform airFill;
    [SerializeField] private Color drowningColor = new Color(1f, 0.56f, 0.36f);

    private RunState run;
    private Color normalAirLabelColor;
    private float regenerateAt;
    private bool combatActive;
    private int displayedStamina = -1;

    public int Health => run.Health;
    public float Stamina => run.Stamina;
    public bool IsDefeated => Health == 0;
    public bool IsDrowning => run.IsDrowning;
    internal bool IsCombatActive => combatActive;
    internal float EffectiveStaminaRegenRate => run.GetStaminaRegenRate(regenerationRate);

    internal int GetAttackDamage(int baseDamage) => run.GetAttackDamage(baseDamage);
    internal float GetAttackInterval(float baseInterval) => run.GetAttackInterval(baseInterval);
    internal int GetEnemyCombatDamage(int baseDamage) => run.GetEnemyCombatDamage(baseDamage);

    internal void Initialize(RunState state)
    {
        if (run == null)
            normalAirLabelColor = airLabel.color;

        run = state;
        regenerateAt = 0f;
        combatActive = true;
        displayedStamina = -1;
        RefreshHealth();
        RefreshStamina();
        RefreshAir();
    }

    internal void SetCombatActive(bool active)
    {
        combatActive = active;
        if (active)
            regenerateAt = Time.time + regenerationDelay;
    }

    public void ConsumeAir(int amount)
    {
        if (!isActiveAndEnabled || IsDefeated || amount <= 0)
            return;

        run.ConsumeAir(amount);
        RefreshAir();
    }

    public void RecoverAir(int amount)
    {
        if (!isActiveAndEnabled || IsDefeated || amount <= 0)
            return;

        run.RecoverAir(amount);
        RefreshAir();
    }

    public void RecoverHealth(int amount)
    {
        if (!isActiveAndEnabled || IsDefeated || amount <= 0)
            return;

        run.RecoverHealth(amount);
        RefreshHealth();
    }

    internal bool ApplyEncounterCompletion(int encounterId, int drowningDamage, int airRecovery)
    {
        if (!TryLockEncounterCompletion(encounterId))
            return false;

        RecoverAir(airRecovery);
        ApplyDrowningDamage(drowningDamage);
        return true;
    }

    internal bool TryLockEncounterCompletion(int encounterId) =>
        isActiveAndEnabled && !IsDefeated && run.TryMarkEncounterCompleted(encounterId);

    internal void ApplyDrowningDamage(int drowningDamage)
    {
        if (IsDrowning)
            TakeDamage(drowningDamage);
    }

    internal void RecoverStamina(float amount)
    {
        if (!isActiveAndEnabled || IsDefeated || amount <= 0f)
            return;

        run.RecoverStamina(amount);
        RefreshStamina();
    }

    public void TakeDamage(int damage)
    {
        if (!isActiveAndEnabled || IsDefeated || damage <= 0)
            return;

        run.TakeDamage(damage);
        RefreshHealth();
    }

    internal void TakeEnemyCombatDamage(int baseDamage)
    {
        if (!combatActive)
            return;

        int previousHealth = Health;
        TakeDamage(GetEnemyCombatDamage(baseDamage));
        if (Health < previousHealth && sceneAudio != null)
            sceneAudio.PlayDamage();
    }

    internal void DelayStaminaRegeneration()
    {
        if (!isActiveAndEnabled || !combatActive || IsDefeated)
            return;

        regenerateAt = Time.time + regenerationDelay;
    }

    public bool TrySpendStamina(int cost)
    {
        if (!isActiveAndEnabled || !combatActive || IsDefeated || !run.TrySpendStamina(cost))
            return false;

        regenerateAt = Time.time + regenerationDelay;
        RefreshStamina();
        return true;
    }

    private void Update()
    {
        if ((pause != null && pause.BlocksGameplay) || !combatActive || IsDefeated ||
            Stamina >= run.MaxStamina || Time.time <= regenerateAt)
            return;

        float elapsed = Mathf.Min(Time.deltaTime, Time.time - regenerateAt);
        RecoverStamina(EffectiveStaminaRegenRate * elapsed);
    }

    internal void RefreshHealth()
    {
        healthFill.anchorMax = new Vector2((float)Health / run.MaxHealth, 1f);
        healthLabel.text = $"HP  {Health} / {run.MaxHealth}";
    }

    private void RefreshAir()
    {
        airFill.anchorMax = new Vector2((float)run.Air / run.MaxAir, 1f);
        airLabel.text = IsDrowning && drowningLabel == null
            ? $"Air  0 / {run.MaxAir}   Drowning: damage on encounter completion"
            : $"Air  {run.Air} / {run.MaxAir}";
        airLabel.color = IsDrowning ? drowningColor : normalAirLabelColor;
        if (drowningLabel != null)
            drowningLabel.enabled = IsDrowning;
    }

    private void RefreshStamina()
    {
        staminaFill.anchorMax = new Vector2(Stamina / run.MaxStamina, 1f);
        int value = Mathf.FloorToInt(Stamina);
        if (displayedStamina == value)
            return;

        displayedStamina = value;
        staminaLabel.text = $"Stamina  {value} / {run.MaxStamina}";
    }
}
