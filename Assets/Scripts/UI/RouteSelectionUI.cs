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
    [SerializeField] private ChoiceCardStyle cardStyle = new();

    private Action<int> confirmSelection;
    private Action<int> selectionChanged;
    private int selectedIndex;
    private int openedFrame;
    private bool hasChoice;
    private bool previousNavigationEvents;
    private RunController displayedRun;

    internal bool TryShow(RunController run, Action<int> confirm, Action<int> onSelectionChanged)
    {
        var options = run.NextOptions;
        if (options.Count is < 1 or > 2)
        {
            Hide();
            Debug.LogError($"Route selection expected one or two destinations, but received {options.Count}.", this);
            return false;
        }

        hasChoice = options.Count == 2;
        confirmSelection = confirm;
        selectionChanged = onSelectionChanged;
        openedFrame = Time.frameCount;
        displayedRun = run;
        RefreshPrices();
        rightButton.gameObject.SetActive(hasChoice);

        leftButton.interactable = hasChoice;
        confirmLabel.text = hasChoice ? "Confirm" : "Continue";
        instructions.text = hasChoice
            ? "A/D or click to select · E/Enter to confirm"
            : "Press E / Enter or click Continue.";
        Select(hasChoice ? -1 : 0);
        eventSystem.SetSelectedGameObject(null);
        gameObject.SetActive(true);
        return true;
    }

    internal void Hide()
    {
        confirmSelection = null;
        selectionChanged = null;
        if (gameObject.activeSelf)
            eventSystem.SetSelectedGameObject(null);
        gameObject.SetActive(false);
        displayedRun = null;
    }

    private void OnEnable()
    {
        previousNavigationEvents = eventSystem.sendNavigationEvents;
        // This panel owns keyboard confirmation. Pointer events still use the EventSystem.
        eventSystem.sendNavigationEvents = false;
        leftButton.onClick.AddListener(SelectLeft);
        rightButton.onClick.AddListener(SelectRight);
        confirmButton.onClick.AddListener(Confirm);
        if (displayedRun != null)
            displayedRun.EquipmentChanged += RefreshPrices;
    }

    private void OnDisable()
    {
        if (eventSystem != null)
            eventSystem.sendNavigationEvents = previousNavigationEvents;
        leftButton.onClick.RemoveListener(SelectLeft);
        rightButton.onClick.RemoveListener(SelectRight);
        confirmButton.onClick.RemoveListener(Confirm);
        if (displayedRun != null)
            displayedRun.EquipmentChanged -= RefreshPrices;
    }

    private void RefreshPrices()
    {
        if (displayedRun == null)
            return;

        var options = displayedRun.NextOptions;
        if (options.Count != (hasChoice ? 2 : 1))
            return;

        leftLabel.text = Describe(displayedRun, options[0], hasChoice ? "Left (A)\n" : "");
        if (hasChoice)
            rightLabel.text = Describe(displayedRun, options[1], "Right (D)\n");
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || Time.frameCount == openedFrame || displayedRun?.BlocksGameplayInput == true)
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
        if (displayedRun?.BlocksGameplayInput == true)
            return;

        selectedIndex = index;
        cardStyle.Apply(leftButton, index == 0);
        cardStyle.Apply(rightButton, index == 1);
        confirmButton.interactable = index >= 0;
        selectionChanged?.Invoke(index);
    }

    private void Confirm()
    {
        if (selectedIndex >= 0 && Time.frameCount != openedFrame && displayedRun?.BlocksGameplayInput != true)
            confirmSelection?.Invoke(selectedIndex);
    }

    private static string Describe(RunController run, RouteOption option, string prefix)
    {
        var definition = option.Definition;
        int currentAir = run.State.Air;
        int cost = run.GetTravelAirCost(option);
        int arrivalAir = Mathf.Max(0, currentAir - cost);
        string travel = option.Cost == TravelCost.Risky ? "<color=#EF9D90>Risky travel</color>" : $"{option.Cost} travel";
        string details = $"<color=#9CB6B0>{prefix}</color><size=30><b>{definition.DisplayName}</b></size>\n" +
            $"{definition.Type} · {travel}\n<color=#9DCEE3>Cost {cost} Air · Arrival {arrivalAir} Air</color>";
        if (definition.Type == EncounterType.Supply)
        {
            int recovered = run.GetSupplyAirRecovery(arrivalAir);
            int afterClaim = arrivalAir + recovered;
            details += $"\n<color=#9DCEE3>Claim +{recovered} → {afterClaim} Air ({afterClaim - currentAir:+0;-0;0} net)</color>";
            if (afterClaim == 0)
                details += "\n<color=#EF9D90>Drowning on completion</color>";
            return details;
        }

        if (!string.IsNullOrWhiteSpace(definition.Description))
            details += $"\n{definition.Description}";
        if (arrivalAir == 0)
            details += definition.Type == EncounterType.Event
                ? "\n<color=#EF9D90>Drowning if Air stays at 0</color>"
                : "\n<color=#EF9D90>Drowning on completion</color>";
        return details;
    }
}
