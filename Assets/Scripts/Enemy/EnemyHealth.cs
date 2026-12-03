using UnityEngine;
using UnityEngine.UI;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Animator spriteAnimator;
    [SerializeField] private RectTransform healthFill;
    [SerializeField] private Text healthLabel;
    [SerializeField] private Text healthValue;
    [SerializeField, Min(0.01f)] private float flashDuration = 0.12f;
    [SerializeField] private Color hitColor = new Color(1f, 0.35f, 0.24f);

    private Color normalColor;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private float flashTimeLeft;
    private EnemyDefinition definition;

    public int CurrentHealth { get; private set; }
    public bool IsDefeated => CurrentHealth == 0;

    private void Awake()
    {
        normalColor = body.color;
        restPosition = body.transform.localPosition;
        restRotation = body.transform.localRotation;
    }

    internal void PrepareEncounter(EnemyDefinition enemyDefinition)
    {
        definition = enemyDefinition;
        CurrentHealth = definition.MaxHealth;
        flashTimeLeft = 0f;
        body.transform.SetLocalPositionAndRotation(restPosition, restRotation);
        body.transform.localScale = Vector3.one * definition.VisualScale;
        body.color = normalColor;
        body.sprite = definition.InitialSprite;

        if (spriteAnimator != null)
        {
            var controller = definition.IdleController;
            if (spriteAnimator.runtimeAnimatorController != controller)
                spriteAnimator.runtimeAnimatorController = controller;
            spriteAnimator.enabled = controller != null;
            if (spriteAnimator.enabled)
            {
                spriteAnimator.Rebind();
                spriteAnimator.Update(0f);
            }
        }

        UpdateHealthBar();
    }

    public void TakeDamage(int damage)
    {
        if (!isActiveAndEnabled || IsDefeated || damage <= 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        if (IsDefeated && spriteAnimator != null)
            spriteAnimator.enabled = false;

        UpdateHealthBar();
        body.color = hitColor;
        flashTimeLeft = flashDuration;
    }

    private void Update()
    {
        if (flashTimeLeft <= 0f)
            return;

        flashTimeLeft -= Time.deltaTime;
        if (flashTimeLeft > 0f)
            return;

        body.color = normalColor;
        if (IsDefeated)
        {
            body.transform.localPosition += Vector3.down * 0.55f;
            body.transform.localRotation *= Quaternion.Euler(0f, 0f, -70f);
            body.color = new Color(normalColor.r, normalColor.g, normalColor.b, 0.35f);
        }
    }

    private void UpdateHealthBar()
    {
        healthFill.anchorMax = new Vector2((float)CurrentHealth / definition.MaxHealth, 1f);
        if (healthValue != null)
        {
            healthLabel.text = definition.DisplayName;
            healthValue.text = $"{CurrentHealth} / {definition.MaxHealth}";
            return;
        }

        healthLabel.text = IsDefeated
            ? $"{definition.DisplayName} defeated"
            : $"{definition.DisplayName}  {CurrentHealth} / {definition.MaxHealth}";
    }
}
