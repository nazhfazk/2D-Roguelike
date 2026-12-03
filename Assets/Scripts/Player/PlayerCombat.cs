using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    private enum AttackPhase
    {
        Ready,
        WindUp,
        Recovery
    }

    [SerializeField] private InputActionAsset controls;
    [SerializeField] private PauseController pause;
    [SerializeField] private SceneAudio sceneAudio;
    [SerializeField] private CombatAtmosphere atmosphere;
    [SerializeField] private EnemyHealth enemy;
    [SerializeField] private PlayerResources resources;
    [SerializeField] private UnityEngine.UI.Text dodgeHint;
    [SerializeField, Min(1)] private int damage = 20;
    [SerializeField, Min(1f)] private float counterDamageMultiplier = 2f;
    [SerializeField, Min(0.01f)] private float windUp = 0.12f;
    [SerializeField, Min(0.01f)] private float recovery = 0.25f;
    [SerializeField, Min(0f)] private float attackInterval = 0.6f;
    [SerializeField] private Vector3 thrustOffset = new Vector3(-1.45f, 0.85f, 0f);
    [SerializeField, Min(0.01f)] private float dodgeWindow = 0.4f;
    [SerializeField, Min(1)] private int dodgeCost = 25;
    [SerializeField, Min(0f)] private float weaponDodgeDistance = 0.15f;
    [SerializeField, Min(0f)] private float weaponDodgeDip = 0.45f;
    [SerializeField] private Transform dodgeCamera;
    [SerializeField, Min(0f)] private float cameraDodgeDistance = 0.85f;

    private InputAction attack;
    private InputAction dodge;
    private InputAction dodgeDirection;
    private readonly List<(bool IsDodge, float Direction)> pendingInput = new(2);
    private EnemyAttack enemyAttack;
    private AttackPhase phase;
    private Vector3 restPosition;
    private Vector3 cameraRestPosition;
    private float phaseStart;
    private float nextAttackTime;
    private int dodgeLane;

    public float LastDodgeStart { get; private set; } = float.NegativeInfinity;
    public float DodgeWindow => dodgeWindow;
    internal int EffectiveAttackDamage => resources.GetAttackDamage(damage);
    internal float EffectiveAttackInterval => resources.GetAttackInterval(attackInterval);
    public float DodgeEnd => LastDodgeStart + dodgeWindow;
    public int DefensiveLane => Time.time < DodgeEnd ? dodgeLane : 0;

    private void Awake()
    {
        enemyAttack = enemy.GetComponent<EnemyAttack>();
        restPosition = transform.localPosition;
        cameraRestPosition = dodgeCamera.localPosition;
        attack = controls.FindAction("Gameplay/Attack", throwIfNotFound: true);
        dodge = controls.FindAction("Gameplay/Dodge", throwIfNotFound: true);
        dodgeDirection = controls.FindAction("Gameplay/Dodge Direction", throwIfNotFound: true);
    }

    private void OnEnable()
    {
        attack.performed += OnAttack;
        dodge.performed += OnDodge;
        attack.Enable();
        dodgeDirection.Enable();
        dodge.Enable();
    }

    private void OnDisable()
    {
        if (enemyAttack != null)
            enemyAttack.ClearCounter();
        attack.performed -= OnAttack;
        dodge.performed -= OnDodge;
        attack.Disable();
        dodge.Disable();
        dodgeDirection.Disable();
        ResetForEncounter();
    }

    internal void ResetForEncounter()
    {
        pendingInput.Clear();
        phase = AttackPhase.Ready;
        phaseStart = 0f;
        nextAttackTime = 0f;
        dodgeLane = 0;
        LastDodgeStart = float.NegativeInfinity;
        RestoreDodgePose();
    }

    private void RestoreDodgePose()
    {
        transform.localPosition = restPosition;
        if (dodgeCamera != null)
            dodgeCamera.localPosition = cameraRestPosition;
        if (dodgeHint != null)
            dodgeHint.text = "";
    }

    private bool CanAct()
    {
        return phase == AttackPhase.Ready && dodgeLane == 0 && !resources.IsDefeated &&
            enemy.isActiveAndEnabled && !enemy.IsDefeated;
    }

    private void OnAttack(InputAction.CallbackContext context)
    {
        if (pause == null || !pause.BlocksGameplayInput)
            pendingInput.Add((false, 0f));
    }

    private void StartAttack()
    {
        if (!CanAct() || Time.time < nextAttackTime)
            return;

        phase = AttackPhase.WindUp;
        phaseStart = Time.time;
        nextAttackTime = phaseStart + EffectiveAttackInterval;
        resources.DelayStaminaRegeneration();
        if (sceneAudio != null)
            sceneAudio.PlayThrust();
    }

    private void OnDodge(InputAction.CallbackContext context)
    {
        if (pause == null || !pause.BlocksGameplay)
            pendingInput.Add((true, dodgeDirection.ReadValue<float>()));
    }

    private void StartDodge(float direction)
    {
        if (!CanAct())
            return;

        if (Mathf.Approximately(direction, 0f))
        {
            dodgeHint.text = "Hold A or D, then press Space";
            return;
        }

        if (!resources.TrySpendStamina(dodgeCost))
        {
            dodgeHint.text = "Not enough Stamina to dodge";
            return;
        }

        dodgeHint.text = direction < 0f ? "Dodging left" : "Dodging right";
        dodgeLane = direction < 0f ? -1 : 1;
        LastDodgeStart = Time.time;
        if (sceneAudio != null)
            sceneAudio.PlayDodge();
    }

    private void Update()
    {
        // The Input System invokes callbacks before PauseController can process Escape.
        if (pause != null && pause.BlocksGameplay)
        {
            pendingInput.Clear();
            return;
        }

        foreach (var input in pendingInput)
        {
            if (input.IsDodge)
                StartDodge(input.Direction);
            else
                StartAttack();
        }
        pendingInput.Clear();

        if (dodgeLane != 0)
        {
            float progress = Mathf.Clamp01((Time.time - LastDodgeStart) / dodgeWindow);
            if (progress >= 1f)
            {
                dodgeLane = 0;
                RestoreDodgePose();
            }
            else
            {
                float amount = Mathf.Sin(progress * Mathf.PI);
                Vector3 direction = Vector3.right * (dodgeLane * amount);
                Vector3 cameraOffset = direction * cameraDodgeDistance;
                dodgeCamera.localPosition = cameraRestPosition + cameraOffset;
                // The harpoon and camera have separate, world-aligned parents in CombatSlice.
                transform.localPosition = restPosition + cameraOffset + direction * weaponDodgeDistance
                    + Vector3.down * (amount * weaponDodgeDip);
            }
            return;
        }

        float elapsed = Time.time - phaseStart;
        if (phase == AttackPhase.WindUp)
        {
            float progress = Mathf.Clamp01(elapsed / windUp);
            float reach = Mathf.SmoothStep(0f, 1f, progress);
            transform.localPosition = restPosition + thrustOffset * reach;
            if (progress >= 1f)
            {
                phase = AttackPhase.Recovery;
                phaseStart = Time.time;
                ResolveHit();
            }
        }
        else if (phase == AttackPhase.Recovery)
        {
            float progress = Mathf.Clamp01(elapsed / recovery);
            transform.localPosition = restPosition + thrustOffset * (1f - progress);
            if (progress >= 1f)
                phase = AttackPhase.Ready;
        }
    }

    private void ResolveHit()
    {
        if (!enemy.isActiveAndEnabled || enemy.IsDefeated || resources.IsDefeated)
            return;

        int hitDamage = EffectiveAttackDamage;
        bool counter = enemyAttack != null && enemyAttack.TryConsumeCounter();
        if (counter)
        {
            float multiplier = counterDamageMultiplier;
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier))
                multiplier = 1f;

            double scaled = hitDamage * (double)Mathf.Max(1f, multiplier);
            hitDamage = (int)Math.Min(int.MaxValue, Math.Round(scaled, MidpointRounding.AwayFromZero));
        }

        int previousHealth = enemy.CurrentHealth;
        enemy.TakeDamage(hitDamage);
        if (enemy.CurrentHealth < previousHealth)
        {
            if (sceneAudio != null)
                sceneAudio.PlayHit(counter);
            if (atmosphere != null)
                atmosphere.PlayImpact(counter);
        }
    }
}
