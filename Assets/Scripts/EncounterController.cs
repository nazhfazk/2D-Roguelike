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
    [SerializeField] private RouteSelectionUI routeSelection;
    [SerializeField] private CorridorTraversal corridorTraversal;
    [SerializeField] private Sprite combatAndSupplyPlate;

    private bool awaitingTraversal;
    private int arrivalFrame = -1;

    private void Awake()
    {
        outcomePanel.SetActive(false);
        routeSelection.Hide();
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
        if (awaitingTraversal)
        {
            awaitingTraversal = false;
            arrivalFrame = Time.frameCount + 1;
            if (corridorTraversal != null)
                corridorTraversal.CancelTraversal();
        }
    }

    // Read both health values after attack resolution so simultaneous zero HP favors defeat.
    private void LateUpdate()
    {
        if (runController.Phase == RunController.RunPhase.Preparing)
        {
            if (arrivalFrame >= 0 && Time.frameCount >= arrivalFrame)
            {
                arrivalFrame = -1;
                ResumeEncounter();
            }
            else if (arrivalFrame < 0 && !awaitingTraversal)
                BeginTraversal();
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
                outcomePanel.SetActive(false);
                if (!routeSelection.TryShow(runController, SelectOption))
                    ShowPanel("Route choice configuration error. See the Console.", null);
                break;
            case RunController.RunPhase.ExpeditionComplete:
                ShowPanel("Expedition test complete\nBell-Warden stand-in cleared", "Retry");
                break;
            case RunController.RunPhase.Defeat:
                ShowPanel("Expedition Defeat", "Retry");
                break;
        }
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
        if (!isActiveAndEnabled || options.Count is < 1 or > 2 ||
            index < 0 || index >= options.Count || !runController.TrySelectNextOption(options[index]))
            return;

        BeginTraversal();
    }

    private void BeginTraversal()
    {
        routeSelection.Hide();
        outcomePanel.SetActive(false);
        SetCombatPresentation(false);
        stageLabel.text = $"Travelling to stage {runController.State.StageIndex}/{runController.Route.Stages.Count}";

        var type = runController.CurrentOption.Definition.Type;
        // Events and the boss use the authored closed-door plate.
        var plate = type is EncounterType.Combat or EncounterType.Supply ? combatAndSupplyPlate : null;
        awaitingTraversal = true;
        if (corridorTraversal != null && corridorTraversal.TryBeginTraversal(plate, FinishTraversal))
            return;

        Debug.LogError("Could not begin corridor traversal. Arriving at the selected encounter without animation.", this);
        if (corridorTraversal != null)
            corridorTraversal.CancelTraversal();
        awaitingTraversal = false;
        arrivalFrame = Time.frameCount + 1;
    }

    private void FinishTraversal(bool arrived)
    {
        if (!awaitingTraversal || !isActiveAndEnabled || !gameObject.scene.isLoaded)
            return;

        awaitingTraversal = false;
        if (!arrived)
            Debug.LogWarning("Corridor traversal was interrupted. Arriving at the selected encounter without animation.", this);

        // Keep inputs disabled through the frame that completes travel.
        arrivalFrame = Time.frameCount + 1;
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
