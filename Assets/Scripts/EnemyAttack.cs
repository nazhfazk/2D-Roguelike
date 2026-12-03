using UnityEngine;
using UnityEngine.UI;

public class EnemyAttack : MonoBehaviour
{
    private enum Phase
    {
        Idle,
        Telegraph,
        Attack,
        Recovery
    }

    [SerializeField] private EnemyHealth enemy;
    [SerializeField] private PlayerCombat player;
    [SerializeField] private PlayerResources resources;
    [SerializeField] private EnemyMotion motion;
    [SerializeField] private GameObject leftWarning;
    [SerializeField] private GameObject rightWarning;
    [SerializeField] private Text phaseLabel;
    [SerializeField] private Text resultLabel;
    [SerializeField, Min(1f)] private float finalWarningScale = 1.28f;

    private Phase phase;
    private float idleStart;
    private float deadline;
    private float telegraphStart;
    private float impactTime;
    private bool watchForLateDodge;
    private int unsafeLane = -1;
    private EnemyDefinition definition;
    internal int EffectiveDamage => definition != null ? resources.GetEnemyCombatDamage(definition.AttackDamage) : 0;

    internal void Configure(EnemyDefinition enemyDefinition)
    {
        definition = enemyDefinition;
        motion.ResetPose();
    }

    internal void PrepareEncounter()
    {
        unsafeLane = -1;
        watchForLateDodge = false;
        telegraphStart = 0f;
        impactTime = 0f;
        EnterIdle();
    }

    // Resolve after player Updates so a lethal harpoon impact can stop a same-frame strike.
    private void LateUpdate()
    {
        if (definition == null || !enemy.isActiveAndEnabled || enemy.IsDefeated || resources.IsDefeated)
            return;

        switch (phase)
        {
            case Phase.Idle:
                if (Time.time >= deadline)
                    BeginTelegraph();
                else
                    motion.Breathe(Time.time - idleStart);
                break;
            case Phase.Telegraph:
                if (Time.time >= deadline)
                    ResolveAttack();
                else
                    PresentTelegraph();
                break;
            case Phase.Attack:
                phase = Phase.Recovery;
                phaseLabel.text = "Recovery - counterattack now";
                PresentRecovery();
                break;
            case Phase.Recovery:
                if (watchForLateDodge && player.LastDodgeStart > impactTime)
                {
                    resultLabel.text = "Too late - the strike already landed";
                    watchForLateDodge = false;
                }

                if (Time.time >= deadline)
                    EnterIdle();
                else
                    PresentRecovery();
                break;
        }
    }

    private void EnterIdle()
    {
        phase = Phase.Idle;
        idleStart = Time.time;
        deadline = idleStart + definition.IdleDuration;
        motion.ResetPose();
        phaseLabel.text = "";
        resultLabel.text = "";
        ShowWarning(0);
    }

    private void BeginTelegraph()
    {
        phase = Phase.Telegraph;
        telegraphStart = Time.time;
        deadline = telegraphStart + definition.TelegraphDuration;
        ShowWarning(unsafeLane);
        phaseLabel.text = unsafeLane < 0
            ? "Left sweep incoming - dodge right"
            : "Right sweep incoming - dodge left";
        PresentTelegraph();
    }

    private void PresentTelegraph()
    {
        float remaining = deadline - Time.time;
        float telegraphDuration = definition.TelegraphDuration;
        float finalDuration = Mathf.Min(player.DodgeWindow, telegraphDuration);
        if (remaining > finalDuration)
        {
            float preparationDuration = telegraphDuration - finalDuration;
            motion.Prepare(unsafeLane, Mathf.Clamp01((Time.time - telegraphStart) / preparationDuration));
        }
        else
        {
            float progress = Mathf.Clamp01(1f - remaining / finalDuration);
            motion.WindUp(unsafeLane, progress);
            GameObject warning = unsafeLane < 0 ? leftWarning : rightWarning;
            warning.transform.localScale = Vector3.one * Mathf.Lerp(finalWarningScale, 1f, progress);
        }
    }

    private void PresentRecovery()
    {
        // The next sweep's lane is already queued, so recover from the opposite side.
        motion.Recover(-unsafeLane, Mathf.Clamp01((Time.time - impactTime) / definition.RecoveryDuration));
    }

    private void ResolveAttack()
    {
        phase = Phase.Attack;
        impactTime = Time.time;
        deadline = impactTime + definition.RecoveryDuration;
        motion.Impact(unsafeLane);
        ShowWarning(0);
        phaseLabel.text = "Strike";

        int lane = player.DefensiveLane;
        if (lane == -unsafeLane)
        {
            resultLabel.text = "Dodged - safe lane at impact";
            watchForLateDodge = false;
        }
        else
        {
            watchForLateDodge = lane == 0;
            if (lane == unsafeLane)
                resultLabel.text = "Hit - dodged into the sweep";
            else if (player.DodgeEnd >= telegraphStart)
                resultLabel.text = "Hit - dodged too early";
            else
                resultLabel.text = "Hit - stayed in the center";

            resources.TakeEnemyCombatDamage(definition.AttackDamage);
        }
        unsafeLane = -unsafeLane;
    }

    public void StopCombat()
    {
        enabled = false;
        motion.ResetPose();
        ShowWarning(0);
        phaseLabel.text = "";
        resultLabel.text = "";
    }

    private void ShowWarning(int lane)
    {
        leftWarning.transform.localScale = Vector3.one;
        rightWarning.transform.localScale = Vector3.one;
        leftWarning.SetActive(lane < 0);
        rightWarning.SetActive(lane > 0);
    }
}
