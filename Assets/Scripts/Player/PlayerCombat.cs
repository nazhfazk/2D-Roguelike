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
    [SerializeField] private EnemyHealth enemy;
    [SerializeField, Min(1)] private int damage = 20;
    [SerializeField, Min(0.01f)] private float windUp = 0.12f;
    [SerializeField, Min(0.01f)] private float recovery = 0.25f;
    [SerializeField, Min(0f)] private float attackInterval = 0.6f;
    [SerializeField] private Vector3 thrustOffset = new Vector3(-1.45f, 0.85f, 0f);

    private InputAction attack;
    private AttackPhase phase;
    private Vector3 restPosition;
    private float phaseStart;
    private float nextAttackTime;

    private void Awake()
    {
        restPosition = transform.localPosition;
        attack = controls.FindAction("Gameplay/Attack", throwIfNotFound: true);
    }

    private void OnEnable()
    {
        attack.performed += OnAttack;
        attack.Enable();
    }

    private void OnDisable()
    {
        attack.performed -= OnAttack;
        attack.Disable();
        phase = AttackPhase.Ready;
        transform.localPosition = restPosition;
    }

    private void OnAttack(InputAction.CallbackContext context)
    {
        if (phase != AttackPhase.Ready || Time.time < nextAttackTime ||
            !enemy.isActiveAndEnabled || enemy.IsDefeated)
            return;

        phase = AttackPhase.WindUp;
        phaseStart = Time.time;
        nextAttackTime = phaseStart + attackInterval;
    }

    private void Update()
    {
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
                enemy.TakeDamage(damage);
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
}
