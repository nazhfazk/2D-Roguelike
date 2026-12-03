using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-200)]
public sealed class PauseController : MonoBehaviour
{
    [SerializeField] private RunController run;
    [SerializeField] private SceneAudio sceneAudio;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private GameObject overlay;
    [SerializeField] private GameObject menu;
    [SerializeField] private GameObject instructions;
    [SerializeField] private GameObject confirmation;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button instructionsButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Text confirmationTitle;
    [SerializeField] private Text confirmationMessage;
    [SerializeField] private Text confirmLabel;

    private Button[] menuButtons;
    private Button[] instructionButtons;
    private Button[] confirmationButtons;
    private Button[] activeButtons;
    private Button defaultButton;
    private Button returnButton;
    private string destination;
    private GameObject previousSelection;
    private bool previousNavigation;
    private float previousTimeScale;
    private int changedFrame = -1;
    private int pointerReleasedFrame = -1;
    private bool awaitingPointerRelease;
    private bool loading;

    public bool IsPaused { get; private set; }
    internal bool BlocksGameplay => IsPaused || loading || Time.frameCount == changedFrame;
    internal bool BlocksGameplayInput => BlocksGameplay || awaitingPointerRelease || Time.frameCount == pointerReleasedFrame;
    private bool CanAct => IsPaused && !loading && Time.frameCount != changedFrame;

    private void Awake()
    {
        menuButtons = new[] { resumeButton, instructionsButton, restartButton, mainMenuButton };
        instructionButtons = new[] { backButton };
        confirmationButtons = new[] { confirmButton, cancelButton };
        overlay.SetActive(false);
    }

    private void OnEnable()
    {
        resumeButton.onClick.AddListener(Resume);
        instructionsButton.onClick.AddListener(OpenInstructions);
        restartButton.onClick.AddListener(AskRestart);
        mainMenuButton.onClick.AddListener(AskMainMenu);
        backButton.onClick.AddListener(ReturnToPause);
        cancelButton.onClick.AddListener(ReturnToPause);
        confirmButton.onClick.AddListener(LoadDestination);
    }

    private void OnDisable()
    {
        resumeButton.onClick.RemoveListener(Resume);
        instructionsButton.onClick.RemoveListener(OpenInstructions);
        restartButton.onClick.RemoveListener(AskRestart);
        mainMenuButton.onClick.RemoveListener(AskMainMenu);
        backButton.onClick.RemoveListener(ReturnToPause);
        cancelButton.onClick.RemoveListener(ReturnToPause);
        confirmButton.onClick.RemoveListener(LoadDestination);
        if (IsPaused)
            ReleasePause();
        awaitingPointerRelease = false;
    }

    private void Update()
    {
        if (awaitingPointerRelease && Mouse.current?.leftButton.isPressed != true)
        {
            awaitingPointerRelease = false;
            pointerReleasedFrame = Time.frameCount;
        }

        var keyboard = Keyboard.current;
        if (keyboard == null || loading || Time.frameCount == changedFrame)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (!IsPaused)
                TryPause();
            else if (menu.activeSelf)
                Resume();
            else
                ReturnToPause();
            return;
        }

        if (!IsPaused)
            return;

        int index = System.Array.FindIndex(activeButtons, button => button.gameObject == eventSystem.currentSelectedGameObject);
        if (index < 0)
            index = System.Array.IndexOf(activeButtons, defaultButton);

        if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
            index = (index + activeButtons.Length - 1) % activeButtons.Length;
        else if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            index = (index + 1) % activeButtons.Length;

        var selected = activeButtons[index];
        eventSystem.SetSelectedGameObject(selected.gameObject);
        if ((keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame) && selected.IsInteractable())
            selected.onClick.Invoke();
    }

    internal bool TryPause()
    {
        if (BlocksGameplay || !isActiveAndEnabled || run.Phase is RunController.RunPhase.ConfigurationError or
            RunController.RunPhase.Defeat or RunController.RunPhase.ExpeditionComplete)
            return false;

        previousSelection = eventSystem.currentSelectedGameObject;
        previousNavigation = eventSystem.sendNavigationEvents;
        previousTimeScale = Time.timeScale;
        IsPaused = true;
        Time.timeScale = 0f;
        if (sceneAudio != null)
            sceneAudio.SetGameplayPaused(true);
        eventSystem.sendNavigationEvents = false;
        overlay.SetActive(true);
        Show(menu, menuButtons, resumeButton);
        PlayClick();
        return true;
    }

    private void Resume()
    {
        if (CanAct && menu.activeSelf)
        {
            ReleasePause();
            PlayClick();
        }
    }

    private void ReleasePause()
    {
        changedFrame = Time.frameCount;
        // A pointer press can predate the modal and still have a pending release in uGUI.
        awaitingPointerRelease = !loading && Mouse.current?.leftButton.isPressed == true;
        IsPaused = false;
        Time.timeScale = loading ? 1f : previousTimeScale;
        if (!loading && sceneAudio != null)
            sceneAudio.SetGameplayPaused(false);
        if (overlay != null)
            overlay.SetActive(false);
        if (eventSystem != null)
        {
            eventSystem.sendNavigationEvents = previousNavigation;
            eventSystem.SetSelectedGameObject(!loading && previousSelection != null && previousSelection.activeInHierarchy
                ? previousSelection : null);
        }
        previousSelection = null;
    }

    private void OpenInstructions()
    {
        if (!CanAct || !menu.activeSelf)
            return;
        returnButton = instructionsButton;
        Show(instructions, instructionButtons, backButton);
        PlayClick();
    }

    private void AskRestart() => Ask(restartButton, gameObject.scene.path,
        "Restart expedition?", "Your current progress, equipment, and resources will be lost.", "Restart");

    private void AskMainMenu() => Ask(mainMenuButton, MainMenuController.MenuScenePath,
        "Return to main menu?", "Your current expedition will be lost.", "Return to Main Menu");

    private void Ask(Button source, string scenePath, string title, string message, string action)
    {
        if (!CanAct || !menu.activeSelf)
            return;
        returnButton = source;
        destination = scenePath;
        confirmationTitle.text = title;
        confirmationMessage.text = message;
        confirmLabel.text = action;
        Show(confirmation, confirmationButtons, cancelButton);
        PlayClick();
    }

    private void ReturnToPause()
    {
        if (CanAct && !menu.activeSelf)
        {
            Show(menu, menuButtons, returnButton);
            PlayClick();
        }
    }

    private void Show(GameObject panel, Button[] buttons, Button selected)
    {
        changedFrame = Time.frameCount;
        eventSystem.SetSelectedGameObject(null);
        menu.SetActive(panel == menu);
        instructions.SetActive(panel == instructions);
        confirmation.SetActive(panel == confirmation);
        activeButtons = buttons;
        defaultButton = selected;
        eventSystem.SetSelectedGameObject(selected.gameObject);
    }

    private void LoadDestination()
    {
        if (!CanAct || !confirmation.activeSelf)
            return;
        loading = true;
        PlayClick();
        confirmButton.interactable = false;
        cancelButton.interactable = false;
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync(destination);
    }

    private void PlayClick()
    {
        if (sceneAudio != null)
            sceneAudio.PlayClick();
    }
}
