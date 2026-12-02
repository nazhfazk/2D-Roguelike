using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class RouteSelectionUI : MonoBehaviour
{
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Text leftLabel;
    [SerializeField] private Text rightLabel;
    [SerializeField] private Text confirmLabel;
    [SerializeField] private Text instructions;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private Color normalColor = new Color(0.08f, 0.18f, 0.22f);
    [SerializeField] private Color selectedColor = new Color(0.14f, 0.40f, 0.43f);

    private Action<int> confirmSelection;
    private int selectedIndex;
    private int openedFrame;
    private bool hasChoice;

    internal void Show(RunController run, Action<int> confirm)
    {
        var options = run.NextOptions;
        hasChoice = options.Count == 2;
        confirmSelection = confirm;
        openedFrame = Time.frameCount;
        leftLabel.text = Describe(run, options[0], hasChoice ? "Left (A)\n" : "");
        rightButton.gameObject.SetActive(hasChoice);
        if (hasChoice)
            rightLabel.text = Describe(run, options[1], "Right (D)\n");

        leftButton.interactable = hasChoice;
        confirmLabel.text = hasChoice ? "Confirm" : "Continue";
        instructions.text = hasChoice
            ? "Choose with A / D or click. Confirm with E / Enter or click Confirm."
            : "Press E / Enter or click Continue.";
        Select(hasChoice ? -1 : 0);
        eventSystem.SetSelectedGameObject(null);
        gameObject.SetActive(true);
    }

    internal void Hide()
    {
        confirmSelection = null;
        eventSystem.SetSelectedGameObject(null);
        gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        leftButton.onClick.AddListener(SelectLeft);
        rightButton.onClick.AddListener(SelectRight);
        confirmButton.onClick.AddListener(Confirm);
    }

    private void OnDisable()
    {
        leftButton.onClick.RemoveListener(SelectLeft);
        rightButton.onClick.RemoveListener(SelectRight);
        confirmButton.onClick.RemoveListener(Confirm);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || Time.frameCount == openedFrame)
            return;

        if (hasChoice && keyboard.aKey.wasPressedThisFrame)
            SelectLeft();
        if (hasChoice && keyboard.dKey.wasPressedThisFrame)
            SelectRight();
        if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame)
            Confirm();
    }

    private void SelectLeft() => Select(0);
    private void SelectRight() => Select(1);

    private void Select(int index)
    {
        selectedIndex = index;
        leftButton.image.color = hasChoice && index == 0 ? selectedColor : normalColor;
        rightButton.image.color = index == 1 ? selectedColor : normalColor;
        confirmButton.interactable = index >= 0;
    }

    private void Confirm()
    {
        if (selectedIndex >= 0 && Time.frameCount != openedFrame)
            confirmSelection?.Invoke(selectedIndex);
    }

    private static string Describe(RunController run, RouteOption option, string prefix)
    {
        var definition = option.Definition;
        string name = definition.Type == EncounterType.Boss
            ? $"{definition.DisplayName} (stand-in)" : definition.DisplayName;
        string details = $"{prefix}{name}\n{definition.Type} · {option.Cost} travel · {run.GetTravelAirCost(option)} Air";
        if (!string.IsNullOrWhiteSpace(definition.Description))
            details += $"\n\n{definition.Description}";
        if (definition.Type == EncounterType.Supply)
            details += $"\nRestore up to {run.SupplyAirRecovery} Air.";
        return details;
    }
}
