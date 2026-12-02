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
        RefreshStage();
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

        if (runController.Phase != RunController.RunPhase.Active)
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
            if (runController.CompleteEncounter(runController.State.StageIndex))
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
        outcomeTitle.text = runController.Phase switch
        {
            RunController.RunPhase.EncounterCleared => "Encounter Cleared",
            RunController.RunPhase.SequenceComplete => "Test Sequence Complete",
            _ => "Expedition Defeat"
        };
        actionLabel.text = runController.Phase == RunController.RunPhase.EncounterCleared
            ? "Continue" : "Retry";
        retryButton.interactable = true;
        outcomePanel.SetActive(true);
        eventSystem.SetSelectedGameObject(retryButton.gameObject);
    }

    private void OnOutcomeAction()
    {
        if (!retryButton.interactable)
            return;

        switch (runController.Phase)
        {
            case RunController.RunPhase.EncounterCleared:
                retryButton.interactable = false;
                if (runController.TryAdvanceEncounter())
                {
                    // Let the UI click or submit finish before enabling gameplay input.
                    resumeFrame = Time.frameCount + 1;
                }
                break;
            case RunController.RunPhase.SequenceComplete:
            case RunController.RunPhase.Defeat:
                retryButton.interactable = false;
                SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
                break;
        }
    }

    private void ResumeEncounter()
    {
        enemyHealth.ResetForEncounter();
        enemyAttack.PrepareEncounter();
        playerCombat.ResetForEncounter();
        RefreshStage();
        eventSystem.SetSelectedGameObject(null);
        outcomePanel.SetActive(false);
        runController.BeginPreparedEncounter();
        enemyAttack.enabled = true;
        playerCombat.enabled = true;
    }

    private void RefreshStage()
    {
        stageLabel.text = $"Stage {runController.State.StageIndex}";
    }
}
