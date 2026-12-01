using UnityEngine;
using UnityEngine.UI;

public class PlayerResources : MonoBehaviour
{
    [SerializeField, Min(0f)] private float regenerationRate = 15f;
    [SerializeField, Min(0f)] private float regenerationDelay = 1f;
    [SerializeField] private Text healthLabel;
    [SerializeField] private RectTransform healthFill;
    [SerializeField] private Text staminaLabel;
    [SerializeField] private RectTransform staminaFill;
    [SerializeField] private Text airLabel;
    [SerializeField] private RectTransform airFill;

    private RunState run;
    private float regenerateAt;
    private int displayedStamina = -1;

    public int Health => run.Health;
    public float Stamina => run.Stamina;
    public bool IsDefeated => Health == 0;

    internal void Initialize(RunState state)
    {
        run = state;
        regenerateAt = 0f;
        displayedStamina = -1;
        RefreshHealth();
        RefreshStamina();
        airFill.anchorMax = new Vector2((float)run.Air / run.MaxAir, 1f);
        airLabel.text = $"Air  {run.Air} / {run.MaxAir}";
    }

    public void TakeDamage(int damage)
    {
        if (!isActiveAndEnabled || IsDefeated || damage <= 0)
            return;

        run.TakeDamage(damage);
        RefreshHealth();
    }

    public bool TrySpendStamina(int cost)
    {
        if (!isActiveAndEnabled || IsDefeated || !run.TrySpendStamina(cost))
            return false;

        regenerateAt = Time.time + regenerationDelay;
        RefreshStamina();
        return true;
    }

    private void Update()
    {
        if (IsDefeated || Stamina >= run.MaxStamina || Time.time <= regenerateAt)
            return;

        float elapsed = Mathf.Min(Time.deltaTime, Time.time - regenerateAt);
        run.RegenerateStamina(regenerationRate * elapsed);
        RefreshStamina();
    }

    private void RefreshHealth()
    {
        healthFill.anchorMax = new Vector2((float)Health / run.MaxHealth, 1f);
        healthLabel.text = $"HP  {Health} / {run.MaxHealth}";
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
