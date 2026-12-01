using System;
using UnityEngine;
using UnityEngine.UI;

public class PlayerResources : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField, Min(1)] private int maxStamina = 100;
    [SerializeField, Min(0f)] private float regenerationRate = 15f;
    [SerializeField, Min(0f)] private float regenerationDelay = 1f;
    [SerializeField] private Text healthLabel;
    [SerializeField] private RectTransform healthFill;
    [SerializeField] private Text staminaLabel;
    [SerializeField] private RectTransform staminaFill;

    private float regenerateAt;
    private int displayedStamina = -1;

    public int Health { get; private set; }
    public float Stamina { get; private set; }
    public bool IsDefeated => Health == 0;
    public event Action Defeated;

    private void Awake()
    {
        Health = maxHealth;
        Stamina = maxStamina;
        RefreshHealth();
        RefreshStamina();
    }

    public void TakeDamage(int damage)
    {
        if (IsDefeated || damage <= 0)
            return;

        Health = Mathf.Max(0, Health - damage);
        RefreshHealth();
        if (IsDefeated)
            Defeated?.Invoke();
    }

    public bool TrySpendStamina(int cost)
    {
        if (IsDefeated || cost <= 0 || cost > Stamina)
            return false;

        Stamina -= cost;
        regenerateAt = Time.time + regenerationDelay;
        RefreshStamina();
        return true;
    }

    private void Update()
    {
        if (IsDefeated || Stamina >= maxStamina || Time.time <= regenerateAt)
            return;

        float elapsed = Mathf.Min(Time.deltaTime, Time.time - regenerateAt);
        Stamina = Mathf.Min(maxStamina, Stamina + regenerationRate * elapsed);
        RefreshStamina();
    }

    private void RefreshHealth()
    {
        healthFill.anchorMax = new Vector2((float)Health / maxHealth, 1f);
        healthLabel.text = $"HP  {Health} / {maxHealth}";
    }

    private void RefreshStamina()
    {
        staminaFill.anchorMax = new Vector2(Stamina / maxStamina, 1f);
        int value = Mathf.FloorToInt(Stamina);
        if (displayedStamina == value)
            return;

        displayedStamina = value;
        staminaLabel.text = $"Stamina  {value} / {maxStamina}";
    }
}
