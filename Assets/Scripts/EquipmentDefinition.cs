using UnityEngine;

public enum EquipmentSlot
{
    Weapon,
    Gear,
    Charm
}

[CreateAssetMenu(menuName = "Below the Bell/Equipment Definition")]
public sealed class EquipmentDefinition : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private EquipmentSlot slot;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;

    [Header("Weapon")]
    [SerializeField] private int attackDamageBonus;
    [SerializeField] private float attackIntervalAdjustment;

    [Header("Gear")]
    [SerializeField, Min(0)] private int maxHealthBonus;
    [SerializeField, Range(0f, 1f)] private float enemyDamageReduction;

    [Header("Charm")]
    [SerializeField, Min(0)] private int travelAirDiscount;
    [SerializeField, Min(0f)] private float staminaRegenBonus;

    public string Id => id;
    public string DisplayName => displayName;
    public EquipmentSlot Slot => slot;
    public string Description => description;
    public Sprite Icon => icon;
    public int AttackDamageBonus => attackDamageBonus;
    public float AttackIntervalAdjustment => attackIntervalAdjustment;
    public int MaxHealthBonus => maxHealthBonus;
    public float EnemyDamageReduction => enemyDamageReduction;
    public int TravelAirDiscount => travelAirDiscount;
    public float StaminaRegenBonus => staminaRegenBonus;

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Assets/Development/Equip in Current Expedition", true)]
    private static bool CanEquipSelected()
    {
        return Application.isPlaying && UnityEditor.Selection.activeObject is EquipmentDefinition;
    }

    [UnityEditor.MenuItem("Assets/Development/Equip in Current Expedition")]
    private static void EquipSelected()
    {
        if (!CanEquipSelected())
            return;

        var item = (EquipmentDefinition)UnityEditor.Selection.activeObject;
        var run = FindFirstObjectByType<RunController>();
        if (run != null && run.TryEquipForDevelopment(item))
            Debug.Log($"Equipped {item.DisplayName} in {item.Slot}.", run);
        else
            Debug.LogWarning("Equipment can be changed at route selection or during a non-combat interaction.", item);
    }
#endif
}
