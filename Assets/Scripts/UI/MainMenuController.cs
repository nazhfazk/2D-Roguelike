using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuController : MonoBehaviour
{
    internal const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string ExpeditionScenePath = "Assets/Scenes/CombatSlice.unity";

    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private SceneAudio sceneAudio;
    [SerializeField] private GameObject menu;
    [SerializeField] private GameObject instructions;
    [SerializeField] private Button startButton;
    [SerializeField] private Button instructionsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button backButton;
    [SerializeField] private RectTransform bell;
    [SerializeField] private RectTransform farSilt;
    [SerializeField] private RectTransform nearSilt;
    [SerializeField, Min(0f)] private float bellSwingDegrees = 1f;
    [SerializeField, Min(0.1f)] private float bellPeriod = 8f;
    [SerializeField] private Vector2 farSiltDrift = new Vector2(9f, 4f);
    [SerializeField] private Vector2 nearSiltDrift = new Vector2(17f, 7f);
    [SerializeField, Min(0.1f)] private float farSiltPeriod = 24f;
    [SerializeField, Min(0.1f)] private float nearSiltPeriod = 15f;

    private Button[] menuButtons;
    private int selectedIndex;
    private int panelOpenedFrame;
    private bool loading;
    private bool previousNavigation;
    private float openedAt;
    private Vector2 farRest;
    private Vector2 nearRest;
    private Quaternion bellRest;

    private void Awake()
    {
        Time.timeScale = 1f;
        menuButtons = new[] { startButton, instructionsButton, quitButton };
        farRest = farSilt.anchoredPosition;
        nearRest = nearSilt.anchoredPosition;
        bellRest = bell.localRotation;
        openedAt = Time.unscaledTime;
    }

    private void OnEnable()
    {
        previousNavigation = eventSystem.sendNavigationEvents;
        eventSystem.sendNavigationEvents = false;
        startButton.onClick.AddListener(StartExpedition);
        instructionsButton.onClick.AddListener(OpenInstructions);
        quitButton.onClick.AddListener(Quit);
        backButton.onClick.AddListener(CloseInstructions);
        ShowPanel(false, 0);
    }

    private void OnDisable()
    {
        if (eventSystem != null)
            eventSystem.sendNavigationEvents = previousNavigation;
        startButton.onClick.RemoveListener(StartExpedition);
        instructionsButton.onClick.RemoveListener(OpenInstructions);
        quitButton.onClick.RemoveListener(Quit);
        backButton.onClick.RemoveListener(CloseInstructions);
    }

    private void Update()
    {
        float elapsed = Time.unscaledTime - openedAt;
        bell.localRotation = bellRest * Quaternion.Euler(0f, 0f, bellSwingDegrees * Wave(elapsed, bellPeriod));
        farSilt.anchoredPosition = farRest + farSiltDrift * Wave(elapsed, farSiltPeriod);
        nearSilt.anchoredPosition = nearRest + nearSiltDrift * Wave(elapsed, nearSiltPeriod);

        var keyboard = Keyboard.current;
        if (keyboard == null || loading || Time.frameCount == panelOpenedFrame)
            return;

        if (instructions.activeSelf && keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseInstructions();
            return;
        }

        if (menu.activeSelf)
        {
            var current = eventSystem.currentSelectedGameObject;
            for (int i = 0; i < menuButtons.Length; i++)
                if (current == menuButtons[i].gameObject)
                    selectedIndex = i;

            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                SelectMenuButton(-1);
            else if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                SelectMenuButton(1);
        }

        if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            var button = instructions.activeSelf ? backButton : menuButtons[selectedIndex];
            if (button.IsInteractable())
            {
                eventSystem.SetSelectedGameObject(button.gameObject);
                button.onClick.Invoke();
            }
        }
    }

    private static float Wave(float elapsed, float period) => Mathf.Sin(elapsed * 2f * Mathf.PI / period);

    private void SelectMenuButton(int direction)
    {
        selectedIndex = (selectedIndex + direction + menuButtons.Length) % menuButtons.Length;
        eventSystem.SetSelectedGameObject(menuButtons[selectedIndex].gameObject);
    }

    private bool CanAct => !loading && Time.frameCount != panelOpenedFrame;

    private void ShowPanel(bool showInstructions, int menuIndex)
    {
        panelOpenedFrame = Time.frameCount;
        eventSystem.SetSelectedGameObject(null);
        menu.SetActive(!showInstructions);
        instructions.SetActive(showInstructions);
        selectedIndex = menuIndex;
        eventSystem.SetSelectedGameObject((showInstructions ? backButton : menuButtons[selectedIndex]).gameObject);
    }

    private void OpenInstructions()
    {
        if (CanAct && menu.activeSelf)
        {
            ShowPanel(true, 1);
            PlayClick();
        }
    }

    private void CloseInstructions()
    {
        if (CanAct && instructions.activeSelf)
        {
            ShowPanel(false, 1);
            PlayClick();
        }
    }

    private void StartExpedition()
    {
        if (!CanAct || !menu.activeSelf)
            return;

        loading = true;
        PlayClick();
        foreach (var button in menuButtons)
            button.interactable = false;
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync(ExpeditionScenePath);
    }

    private void Quit()
    {
        if (!CanAct || !menu.activeSelf)
            return;

        PlayClick();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void PlayClick()
    {
        if (sceneAudio != null)
            sceneAudio.PlayClick();
    }
}
