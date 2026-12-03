using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EnemyAttack : MonoBehaviour
{
    private const string CounterReadyText = "<color=#B6E4D4>COUNTER READY</color>";
    private const string CounterHitText = "<color=#B6E4D4>COUNTER!</color>";

    private enum Phase
    {
        Idle,
        Telegraph,
        Attack,
        Recovery
    }

    [SerializeField] private EnemyHealth enemy;
    [SerializeField] private PauseController pause;
    [SerializeField] private SceneAudio sceneAudio;
    [SerializeField] private PlayerCombat player;
    [SerializeField] private PlayerResources resources;
    [SerializeField] private EnemyMotion motion;
    [SerializeField] private GameObject leftWarning;
    [SerializeField] private GameObject rightWarning;
    [SerializeField] private GameObject centerWarning;
    [SerializeField] private Text phaseLabel;
    [SerializeField] private Text resultLabel;
    [SerializeField, Min(1f)] private float finalWarningScale = 1.28f;

    private Phase phase;
    private float idleStart;
    private float deadline;
    private float telegraphStart;
    private float impactTime;
    private bool watchForLateDodge;
    private bool counterReady;
    private bool doubleStrikeFollowUp;
    private bool firstStrikeDodged;
    private IReadOnlyList<EnemyAttackType> sequence;
    private int sequenceIndex;
    private EnemyAttackType currentAttack;
    private GameObject activeWarning;
    private EnemyDefinition definition;
    internal int EffectiveDamage => definition != null ? resources.GetEnemyCombatDamage(definition.AttackDamage) : 0;

    internal void Configure(EnemyDefinition enemyDefinition)
    {
        definition = enemyDefinition;
        sequence = definition.AttackSequence;
        motion.ResetPose();
    }

    internal void PrepareEncounter()
    {
        ClearCounter();
        ResetDoubleStrike();
        sequenceIndex = 0;
        currentAttack = sequence[0];
        watchForLateDodge = false;
        telegraphStart = 0f;
        impactTime = 0f;
        EnterIdle();
    }

    internal bool TryConsumeCounter()
    {
        // Player impacts resolve before LateUpdate updates the enemy phase.
        if (!counterReady || !isActiveAndEnabled || !player.isActiveAndEnabled ||
            !enemy.isActiveAndEnabled || enemy.IsDefeated || resources.IsDefeated || Time.time >= deadline)
            return false;

        counterReady = false;
        resultLabel.text = CounterHitText;
        return true;
    }

    internal void ClearCounter()
    {
        if (resultLabel != null && (counterReady || resultLabel.text == CounterHitText))
            resultLabel.text = "";
        counterReady = false;
    }

    private void OnDisable()
    {
        ClearCounter();
        ResetDoubleStrike();
        phase = Phase.Idle;
        deadline = float.PositiveInfinity;
    }

    private void ResetDoubleStrike()
    {
        doubleStrikeFollowUp = false;
        firstStrikeDodged = false;
    }

    // Resolve after player Updates so a lethal harpoon impact can stop a same-frame strike.
    private void LateUpdate()
    {
        if ((pause != null && pause.BlocksGameplay) || definition == null || !resources.IsCombatActive || !enemy.isActiveAndEnabled ||
            enemy.IsDefeated || resources.IsDefeated)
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
                phaseLabel.text = "Recovery";
                if (counterReady && Time.time >= deadline)
                    ClearCounter();
                PresentRecovery();
                break;
            case Phase.Recovery:
                if (watchForLateDodge && player.LastDodgeStart > impactTime)
                {
                    resultLabel.text = "Too late - the strike already landed";
                    watchForLateDodge = false;
                }

                if (Time.time >= deadline)
                {
                    sequenceIndex = (sequenceIndex + 1) % sequence.Count;
                    EnterIdle();
                }
                else
                    PresentRecovery();
                break;
        }
    }

    private void EnterIdle()
    {
        ResetDoubleStrike();
        counterReady = false;
        phase = Phase.Idle;
        idleStart = Time.time;
        deadline = idleStart + definition.IdleDuration;
        motion.ResetPose();
        phaseLabel.text = "";
        if (resultLabel.text != CounterHitText)
            resultLabel.text = "";
        ClearWarnings();
    }

    private void BeginTelegraph()
    {
        resultLabel.text = "";
        var attack = sequence[sequenceIndex];
        if (attack == EnemyAttackType.DoubleStrike)
            BeginTelegraph(EnemyAttackType.LeftSweep, definition.TelegraphDuration, "Double Strike (1/2) — dodge right");
        else
            BeginTelegraph(attack, definition.TelegraphDuration, attack switch
            {
                EnemyAttackType.LeftSweep => "Left sweep incoming - dodge right",
                EnemyAttackType.RightSweep => "Right sweep incoming - dodge left",
                _ => "Center slam incoming - dodge either side"
            });
        if (sceneAudio != null)
            sceneAudio.PlayTelegraph(definition);
    }

    private void BeginTelegraph(EnemyAttackType attack, float duration, string instruction)
    {
        phase = Phase.Telegraph;
        telegraphStart = Time.time;
        deadline = telegraphStart + duration;
        currentAttack = attack;
        activeWarning = currentAttack switch
        {
            EnemyAttackType.LeftSweep => leftWarning,
            EnemyAttackType.RightSweep => rightWarning,
            _ => centerWarning
        };
        activeWarning.SetActive(true);
        phaseLabel.text = instruction;
        PresentTelegraph();
    }

    private void PresentTelegraph()
    {
        float remaining = deadline - Time.time;
        float telegraphDuration = doubleStrikeFollowUp
            ? definition.DoubleStrikeFollowUpTelegraphDuration : definition.TelegraphDuration;
        float finalDuration = Mathf.Min(player.DodgeWindow, telegraphDuration);
        if (remaining > finalDuration)
        {
            float preparationDuration = telegraphDuration - finalDuration;
            float progress = Mathf.Clamp01((Time.time - telegraphStart) / preparationDuration);
            if (doubleStrikeFollowUp)
                motion.PrepareDoubleStrikeFollowUp(progress);
            else
                motion.Prepare(currentAttack, progress);
        }
        else
        {
            float progress = Mathf.Clamp01(1f - remaining / finalDuration);
            motion.WindUp(currentAttack, progress);
            activeWarning.transform.localScale = Vector3.one * Mathf.Lerp(finalWarningScale, 1f, progress);
        }
    }

    private void PresentRecovery()
    {
        motion.Recover(currentAttack, Mathf.Clamp01((Time.time - impactTime) / RecoveryDuration));
    }

    private float RecoveryDuration => doubleStrikeFollowUp ? definition.DoubleStrikeRecoveryDuration : definition.RecoveryDuration;

    private void ResolveAttack()
    {
        phase = Phase.Attack;
        impactTime = Time.time;
        bool firstStrike = sequence[sequenceIndex] == EnemyAttackType.DoubleStrike && !doubleStrikeFollowUp;
        deadline = impactTime + RecoveryDuration;
        motion.Impact(currentAttack);
        ClearWarnings();
        phaseLabel.text = currentAttack == EnemyAttackType.CenterSlam ? "Slam" : "Strike";

        int lane = player.DefensiveLane;
        bool dodged = currentAttack switch
        {
            EnemyAttackType.LeftSweep => lane == 1,
            EnemyAttackType.RightSweep => lane == -1,
            EnemyAttackType.CenterSlam => lane != 0,
            _ => false
        };
        counterReady = dodged && !firstStrike && (!doubleStrikeFollowUp || firstStrikeDodged) && player.isActiveAndEnabled;
        if (dodged)
        {
            resultLabel.text = counterReady ? CounterReadyText : "Dodged - safe lane at impact";
            watchForLateDodge = false;
        }
        else
        {
            watchForLateDodge = lane == 0;
            if (lane != 0)
                resultLabel.text = "Hit - dodged into the sweep";
            else if (player.DodgeEnd >= telegraphStart)
                resultLabel.text = "Hit - dodged too early";
            else
                resultLabel.text = "Hit - stayed in the center";

            resources.TakeEnemyCombatDamage(definition.AttackDamage);
        }

        if (firstStrike && isActiveAndEnabled && resources.IsCombatActive && !resources.IsDefeated &&
            enemy.isActiveAndEnabled && !enemy.IsDefeated)
        {
            firstStrikeDodged = dodged;
            doubleStrikeFollowUp = true;
            BeginTelegraph(EnemyAttackType.RightSweep, definition.DoubleStrikeFollowUpTelegraphDuration,
                "Double Strike (2/2) — dodge left");
        }
    }

    public void StopCombat()
    {
        enabled = false;
        motion.ResetPose();
        ClearWarnings();
        phaseLabel.text = "";
        resultLabel.text = "";
    }

    private void ClearWarnings()
    {
        ResetWarning(leftWarning);
        ResetWarning(rightWarning);
        ResetWarning(centerWarning);
        activeWarning = null;
    }

    private static void ResetWarning(GameObject warning)
    {
        warning.transform.localScale = Vector3.one;
        warning.SetActive(false);
    }
}
