using UnityEngine;
using UnityEngine.UI;

public class EnemyAttack : MonoBehaviour
{
    private enum Phase
    {
        Idle,
        Telegraph,
        Attack,
        Recovery,
        Stopped
    }

    [SerializeField] private EnemyHealth enemy;
    [SerializeField] private PlayerCombat player;
    [SerializeField] private PlayerResources resources;
    [SerializeField, Min(1)] private int damage = 20;
    [SerializeField, Min(0.01f)] private float idleDuration = 1.5f;
    [SerializeField, Min(0.01f)] private float telegraphDuration = 1f;
    [SerializeField, Min(0.01f)] private float recoveryDuration = 1.2f;
    [SerializeField] private GameObject leftWarning;
    [SerializeField] private GameObject rightWarning;
    [SerializeField] private Text phaseLabel;
    [SerializeField] private Text resultLabel;

    private Phase phase;
    private float deadline;
    private float telegraphStart;
    private float impactTime;
    private bool watchForLateDodge;
    private int unsafeLane = -1;

    private void Start()
    {
        EnterIdle();
    }

    // Resolve after player Updates so a lethal harpoon impact can stop a same-frame strike.
    private void LateUpdate()
    {
        if (phase == Phase.Stopped)
            return;

        if (!enemy.isActiveAndEnabled || enemy.IsDefeated || resources.IsDefeated)
        {
            StopCombat();
            return;
        }

        switch (phase)
        {
            case Phase.Idle when Time.time >= deadline:
                BeginTelegraph();
                break;
            case Phase.Telegraph when Time.time >= deadline:
                ResolveAttack();
                break;
            case Phase.Attack:
                phase = Phase.Recovery;
                phaseLabel.text = "Recovery - counterattack now";
                break;
            case Phase.Recovery:
                if (watchForLateDodge && player.LastDodgeStart > impactTime)
                {
                    resultLabel.text = "Too late - the strike already landed";
                    watchForLateDodge = false;
                }

                if (Time.time >= deadline)
                    EnterIdle();
                break;
        }
    }

    private void EnterIdle()
    {
        phase = Phase.Idle;
        deadline = Time.time + idleDuration;
        phaseLabel.text = "";
        resultLabel.text = "";
        ShowWarning(0);
    }

    private void BeginTelegraph()
    {
        phase = Phase.Telegraph;
        telegraphStart = Time.time;
        deadline = telegraphStart + telegraphDuration;
        ShowWarning(unsafeLane);
        phaseLabel.text = unsafeLane < 0
            ? "Left sweep incoming - dodge right"
            : "Right sweep incoming - dodge left";
    }

    private void ResolveAttack()
    {
        phase = Phase.Attack;
        impactTime = Time.time;
        deadline = impactTime + recoveryDuration;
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

            resources.TakeDamage(damage);
            if (resources.IsDefeated)
                StopCombat();
        }
        unsafeLane = -unsafeLane;
    }

    private void StopCombat()
    {
        phase = Phase.Stopped;
        ShowWarning(0);
        phaseLabel.text = resources.IsDefeated ? "Defeat - diver down" : "Encounter cleared";
        resultLabel.text = "";
    }

    private void ShowWarning(int lane)
    {
        leftWarning.SetActive(lane < 0);
        rightWarning.SetActive(lane > 0);
    }
}
