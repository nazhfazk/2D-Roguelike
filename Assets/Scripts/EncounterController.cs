using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public class EncounterController : MonoBehaviour
{
    public enum Outcome
    {
        Active,
        Victory,
        Defeat
    }

    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private PlayerResources playerResources;
    [SerializeField] private EnemyAttack enemyAttack;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private GameObject outcomePanel;
    [SerializeField] private Text outcomeTitle;
    [SerializeField] private Button retryButton;
    [SerializeField] private EventSystem eventSystem;

    public Outcome State { get; private set; }

    private void Awake()
    {
        outcomePanel.SetActive(false);
    }

    private void OnEnable()
    {
        retryButton.onClick.AddListener(Retry);
    }

    private void OnDisable()
    {
        if (retryButton != null)
            retryButton.onClick.RemoveListener(Retry);
    }

    // Read both health values after attack resolution so simultaneous zero HP favors defeat.
    private void LateUpdate()
    {
        if (State != Outcome.Active)
            return;

        if (playerResources.IsDefeated)
            Resolve(Outcome.Defeat);
        else if (enemyHealth.IsDefeated)
            Resolve(Outcome.Victory);
    }

    private void Resolve(Outcome outcome)
    {
        State = outcome;
        playerCombat.enabled = false;
        playerResources.enabled = false;
        enemyAttack.StopCombat();

        outcomeTitle.text = outcome == Outcome.Victory ? "Victory" : "Defeat";
        outcomePanel.SetActive(true);
        eventSystem.SetSelectedGameObject(retryButton.gameObject);
    }

    private void Retry()
    {
        if (State == Outcome.Active || !retryButton.interactable)
            return;

        retryButton.interactable = false;
        SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
    }
}
