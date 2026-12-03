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
    [SerializeField] private RewardSelectionUI rewardSelection;
    [SerializeField] private EventSelectionUI eventSelection;
    [SerializeField] private CorridorTraversal corridorTraversal;
    [SerializeField] private Sprite combatAndSupplyPlate;
    [SerializeField] private GameObject corridorView;
    [SerializeField] private JunctionPresentation junction;

    private bool awaitingTraversal;
    private bool combatVisualPrepared;
    private int arrivalFrame = -1;
    private int eventOutcomeFrame;

    private void Awake()
    {
        outcomePanel.SetActive(false);
        routeSelection.Hide();
        rewardSelection.Hide();
        eventSelection.Hide();
        ShowCorridor();
    }

    private void Start()
    {
        StopCombat();
        if (runController.Phase == RunController.RunPhase.ConfigurationError)
        {
            SetCombatPresentation(false);
            stageLabel.text = "Expedition unavailable";
            ShowPanel("Expedition configuration error. See the Console.", null);
            return;
        }

        ResumeEncounter();
    }

    private void OnEnable()
    {
        retryButton.onClick.AddListener(OnOutcomeAction);
        if (runController.Phase is RunController.RunPhase.AwaitingRouteSelection or
            RunController.RunPhase.AwaitingRewardSelection or RunController.RunPhase.AwaitingEventOutcome)
            ShowOutcome();
        else if (runController.Phase == RunController.RunPhase.NonCombatInteraction &&
            runController.CurrentOption.Definition.Type == EncounterType.Event)
            eventSelection.Show(runController, ShowOutcome);
    }

    private void OnDisable()
    {
        if (retryButton != null)
            retryButton.onClick.RemoveListener(OnOutcomeAction);
        if (rewardSelection != null && rewardSelection.gameObject.activeSelf)
            rewardSelection.Hide();
        if (eventSelection != null && eventSelection.gameObject.activeSelf)
            eventSelection.Hide();
        if (awaitingTraversal)
        {
            awaitingTraversal = false;
            arrivalFrame = Time.frameCount + 1;
            if (corridorTraversal != null)
                corridorTraversal.CancelTraversal();
            RestoreAcceptedDestination();
        }
        else if (routeSelection != null && routeSelection.gameObject.activeSelf)
        {
            routeSelection.Hide();
            ShowCorridor();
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
        rewardSelection.Hide();
        eventSelection.Hide();
        switch (runController.Phase)
        {
            case RunController.RunPhase.AwaitingEventOutcome:
                eventOutcomeFrame = Time.frameCount;
                ShowPanel(runController.EventOutcome, "Continue");
                break;
            case RunController.RunPhase.AwaitingRewardSelection:
                outcomePanel.SetActive(false);
                routeSelection.Hide();
                ShowCorridor();
                SetCombatPresentation(false);
                rewardSelection.Show(runController, ShowOutcome);
                break;
            case RunController.RunPhase.AwaitingRouteSelection:
                SetCombatPresentation(false);
                outcomePanel.SetActive(false);
                if (!routeSelection.TryShow(runController, SelectOption, UpdatePassageHighlight))
                    ShowPanel("Route choice configuration error. See the Console.", null);
                else if (runController.NextOptions.Count == 2 && junction != null)
                {
                    junction.Show();
                    corridorView.SetActive(false);
                }
                break;
            case RunController.RunPhase.ExpeditionComplete:
                ShowPanel("Expedition test complete\nBell-Warden stand-in cleared", "Retry");
                break;
            case RunController.RunPhase.Defeat:
                if (runController.EventOutcome != null)
                    eventOutcomeFrame = Time.frameCount;
                ShowPanel(runController.EventOutcome == null
                    ? "Expedition Defeat" : $"Expedition Defeat\n{runController.EventOutcome}", "Retry");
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
        if (runController.EventOutcome != null && Time.frameCount == eventOutcomeFrame)
            return;

        switch (runController.Phase)
        {
            case RunController.RunPhase.NonCombatInteraction:
                if (runController.CompleteInteraction(runController.State.StageIndex))
                    ShowOutcome();
                break;
            case RunController.RunPhase.AwaitingEventOutcome:
                if (runController.TryAcknowledgeEventOutcome())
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
        combatVisualPrepared = false;
        stageLabel.text = $"Travelling to stage {runController.State.StageIndex}/{runController.Route.Stages.Count}";

        var options = runController.Route.Stages[runController.State.StageIndex - 1].Options;
        bool fromJunction = options.Count == 2 && junction != null && junction.gameObject.activeSelf;
        int direction = fromJunction ? (options[0] == runController.CurrentOption ? -1 : 1) : 0;
        if (fromJunction)
            junction.SetSelection(direction < 0 ? 0 : 1);

        awaitingTraversal = true;
        if (corridorTraversal != null && corridorTraversal.TryBeginTraversal(DestinationPlate(), FinishTraversal,
            fromJunction ? junction.transform : null, direction, PrepareMaskedArrival))
            return;

        Debug.LogError("Could not begin corridor traversal. Arriving at the selected encounter without animation.", this);
        awaitingTraversal = false;
        if (corridorTraversal != null)
            corridorTraversal.CancelTraversal();
        RestoreAcceptedDestination();
        arrivalFrame = Time.frameCount + 1;
    }

    private void FinishTraversal(bool arrived)
    {
        if (!awaitingTraversal || !isActiveAndEnabled || !gameObject.scene.isLoaded)
            return;

        awaitingTraversal = false;
        if (!arrived)
        {
            Debug.LogWarning("Corridor traversal was interrupted. Arriving at the selected encounter without animation.", this);
            RestoreAcceptedDestination();
        }

        // Keep inputs disabled through the frame that completes travel.
        arrivalFrame = Time.frameCount + 1;
    }

    private Sprite DestinationPlate()
    {
        var type = runController.CurrentOption.Definition.Type;
        return type is EncounterType.Combat or EncounterType.Supply ? combatAndSupplyPlate : null;
    }

    private void RestoreAcceptedDestination()
    {
        ShowCorridor();
        if (corridorTraversal == null || !corridorTraversal.TryApplyDestination(DestinationPlate()))
            Debug.LogError("The accepted corridor plate could not be applied. Check the traversal references.", this);
    }

    private void UpdatePassageHighlight(int index)
    {
        if (junction != null)
            junction.SetSelection(index);
    }

    private void ShowCorridor()
    {
        if (junction != null)
            junction.Hide();
        if (corridorView != null)
            corridorView.SetActive(true);
    }

    private void PrepareMaskedArrival()
    {
        ShowCorridor();
        if (runController.CurrentOption.Definition.Type is EncounterType.Combat or EncounterType.Boss)
            PrepareCombatVisual();
    }

    private void PrepareCombatVisual()
    {
        if (combatVisualPrepared)
            return;

        // Only the sprite and idle animation are prepared here. Attack timing starts on arrival.
        var enemy = runController.CurrentOption.Definition.Enemy;
        enemyHealth.gameObject.SetActive(true);
        enemyAttack.Configure(enemy);
        enemyHealth.PrepareEncounter(enemy);
        combatVisualPrepared = true;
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
            PrepareCombatVisual();
            SetCombatPresentation(true);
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
            {
                outcomePanel.SetActive(false);
                eventSelection.Show(runController, ShowOutcome);
            }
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
