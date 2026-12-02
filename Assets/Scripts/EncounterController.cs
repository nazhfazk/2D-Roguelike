using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public class EncounterController : MonoBehaviour
{
    [SerializeField] private RunController runController;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private PlayerResources playerResources;
    [SerializeField] private EnemyAttack enemyAttack;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private GameObject enemyHealthHud;
    [SerializeField] private GameObject combatFeedback;
    [SerializeField] private GameObject outcomePanel;
    [SerializeField] private Text outcomeTitle;
    [SerializeField] private Button retryButton;
    [SerializeField] private Text actionLabel;
    [SerializeField] private Text stageLabel;
    [SerializeField] private EventSystem eventSystem;

    private int resumeFrame;

    private void Awake()
    {
        outcomePanel.SetActive(false);
    }

    private void Start()
    {
        StopCombat();
        if (runController.Phase == RunController.RunPhase.ConfigurationError)
        {
            SetCombatPresentation(false);
            stageLabel.text = "Expedition unavailable";
            ShowPanel("Route configuration error. See the Console.", null);
            return;
        }

        ResumeEncounter();
    }

    private void OnEnable()
    {
        retryButton.onClick.AddListener(OnOutcomeAction);
    }

    private void OnDisable()
    {
        if (retryButton != null)
            retryButton.onClick.RemoveListener(OnOutcomeAction);
    }

    // Read both health values after attack resolution so simultaneous zero HP favors defeat.
    private void LateUpdate()
    {
        if (runController.Phase == RunController.RunPhase.Preparing)
        {
            if (Time.frameCount >= resumeFrame)
                ResumeEncounter();
            return;
        }

        if (runController.Phase != RunController.RunPhase.ActiveCombat)
            return;

        if (playerResources.IsDefeated)
        {
            StopCombat();
            runController.MarkDefeated();
            ShowOutcome();
        }
        else if (enemyHealth.IsDefeated)
        {
            StopCombat();
            if (runController.CompleteCombat(runController.State.StageIndex))
                ShowOutcome();
        }
    }

    private void StopCombat()
    {
        playerCombat.enabled = false;
        playerResources.SetCombatActive(false);
        enemyAttack.StopCombat();
    }

    private void ShowOutcome()
    {
        switch (runController.Phase)
        {
            case RunController.RunPhase.AwaitingRouteSelection:
                var options = runController.NextOptions;
                if (options.Count == 1)
                    ShowPanel($"Next destination\n{DescribeOption(options[0])}", "Continue");
                else
                    ShowPanel($"Awaiting route selection\nLeft   {DescribeOption(options[0])}\n" +
                        $"Right   {DescribeOption(options[1])}\nUse the Encounter component menu in the Editor.", null);
                break;
            case RunController.RunPhase.ExpeditionComplete:
                ShowPanel("Expedition test complete\nBell-Warden stand-in cleared", "Retry");
                break;
            case RunController.RunPhase.Defeat:
                ShowPanel("Expedition Defeat", "Retry");
                break;
        }
    }

    private string DescribeOption(RouteOption option)
    {
        return $"{option.Definition.DisplayName} ({option.Definition.Type}, " +
            $"{runController.GetTravelAirCost(option)} Air)";
    }

    private void ShowPanel(string message, string action)
    {
        outcomeTitle.text = message;
        retryButton.gameObject.SetActive(action != null);
        actionLabel.text = action ?? "";
        retryButton.interactable = action != null;
        outcomePanel.SetActive(true);
        eventSystem.SetSelectedGameObject(action == null ? null : retryButton.gameObject);
    }

    private void OnOutcomeAction()
    {
        if (!retryButton.interactable)
            return;

        switch (runController.Phase)
        {
            case RunController.RunPhase.AwaitingRouteSelection:
                if (runController.NextOptions.Count == 1)
                    SelectOption(0);
                break;
            case RunController.RunPhase.NonCombatInteraction:
                if (runController.CompleteInteraction(runController.State.StageIndex))
                    ShowOutcome();
                break;
            case RunController.RunPhase.ExpeditionComplete:
            case RunController.RunPhase.Defeat:
                retryButton.interactable = false;
                SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
                break;
        }
    }

    private void SelectOption(int index)
    {
        var options = runController.NextOptions;
        if (index >= options.Count || !runController.TrySelectNextOption(options[index]))
            return;

        retryButton.interactable = false;
        // Let the UI click or submit finish before enabling gameplay input.
        resumeFrame = Time.frameCount + 1;
    }

#if UNITY_EDITOR
    [ContextMenu("Development/Select Next Left")]
    private void SelectNextLeft()
    {
        if (Application.isPlaying)
            SelectOption(0);
    }

    [ContextMenu("Development/Select Next Right")]
    private void SelectNextRight()
    {
        if (Application.isPlaying)
            SelectOption(1);
    }
#endif

    private void ResumeEncounter()
    {
        if (runController.Phase != RunController.RunPhase.Preparing)
            return;

        var definition = runController.CurrentOption.Definition;
        bool combat = definition.Type is EncounterType.Combat or EncounterType.Boss;
        if (combat)
        {
            SetCombatPresentation(true);
            enemyHealth.ResetForEncounter();
            enemyAttack.PrepareEncounter();
            playerCombat.ResetForEncounter();
        }

        if (!runController.BeginPreparedEncounter())
            return;

        string encounterName = definition.Type == EncounterType.Boss
            ? $"{definition.DisplayName} (stand-in)" : definition.DisplayName;
        stageLabel.text = $"Stage {runController.State.StageIndex}/{runController.Route.Stages.Count} - {encounterName}";

        if (!combat)
        {
            SetCombatPresentation(false);
            if (definition.Type == EncounterType.Supply)
                ShowPanel($"{definition.DisplayName}\nRestore up to {runController.SupplyAirRecovery} Air.", "Claim Supply");
            else
                ShowPanel($"{definition.DisplayName} (temporary event)\n{definition.Description}\n" +
                    "Event effects are planned for Milestone 4.", "Complete Event");
            return;
        }

        eventSystem.SetSelectedGameObject(null);
        outcomePanel.SetActive(false);
        enemyAttack.enabled = true;
        playerCombat.enabled = true;
    }

    private void SetCombatPresentation(bool visible)
    {
        enemyHealth.gameObject.SetActive(visible);
        enemyHealthHud.SetActive(visible);
        combatFeedback.SetActive(visible);
    }
}
