using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class EventSelectionUI : MonoBehaviour
{
    [SerializeField] private Text title;
    [SerializeField] private Text narrative;
    [SerializeField] private Image illustration;
    [SerializeField] private Button[] choiceButtons;
    [SerializeField] private Text[] choiceLabels;
    [SerializeField] private Button confirmButton;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private Color normalColor = new Color(0.08f, 0.18f, 0.22f);
    [SerializeField] private Color selectedColor = new Color(0.17f, 0.35f, 0.36f);

    private RunController run;
    private IReadOnlyList<EventChoice> choices;
    private Action resolved;
    private int selectedIndex;
    private int openedFrame;
    private bool previousNavigationEvents;

    internal void Show(RunController controller, Action onResolved)
    {
        run = controller;
        resolved = onResolved;
        var definition = run.CurrentOption.Definition;
        choices = definition.EventChoices;
        title.text = definition.DisplayName;
        narrative.text = definition.EventNarrative;
        illustration.sprite = definition.EventIllustration;
        illustration.enabled = illustration.sprite != null;
        openedFrame = Time.frameCount;
        RefreshChoices();
        Select(-1);
        eventSystem.SetSelectedGameObject(null);
        gameObject.SetActive(true);
    }

    internal void Hide()
    {
        if (gameObject.activeSelf)
            eventSystem.SetSelectedGameObject(null);
        gameObject.SetActive(false);
        run = null;
        choices = null;
        resolved = null;
    }

    private void OnEnable()
    {
        previousNavigationEvents = eventSystem.sendNavigationEvents;
        eventSystem.sendNavigationEvents = false;
        choiceButtons[0].onClick.AddListener(SelectFirst);
        choiceButtons[1].onClick.AddListener(SelectSecond);
        choiceButtons[2].onClick.AddListener(SelectThird);
        confirmButton.onClick.AddListener(Confirm);
    }

    private void OnDisable()
    {
        if (eventSystem != null)
            eventSystem.sendNavigationEvents = previousNavigationEvents;
        choiceButtons[0].onClick.RemoveListener(SelectFirst);
        choiceButtons[1].onClick.RemoveListener(SelectSecond);
        choiceButtons[2].onClick.RemoveListener(SelectThird);
        confirmButton.onClick.RemoveListener(Confirm);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || Time.frameCount == openedFrame)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame)
            SelectFirst();
        if (keyboard.digit2Key.wasPressedThisFrame)
            SelectSecond();
        if (keyboard.digit3Key.wasPressedThisFrame)
            SelectThird();
        if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame)
            Confirm();
    }

    private void SelectFirst() => Select(0);
    private void SelectSecond() => Select(1);
    private void SelectThird() => Select(2);

    private void Select(int index)
    {
        if (index >= 0 && !choiceButtons[index].interactable)
            return;

        selectedIndex = index;
        confirmButton.interactable = index >= 0;
        for (int i = 0; i < choiceButtons.Length; i++)
            choiceButtons[i].image.color = i == index ? selectedColor : normalColor;
    }

    private void Confirm()
    {
        if (Time.frameCount == openedFrame || run == null || selectedIndex < 0)
            return;

        if (run.TryResolveEvent(choices[selectedIndex]))
            resolved?.Invoke();
        else
        {
            RefreshChoices();
            if (!choiceButtons[selectedIndex].interactable)
                Select(-1);
        }
    }

    private void RefreshChoices()
    {
        var state = run.State;
        for (int i = 0; i < choices.Count; i++)
        {
            var choice = choices[i];
            var reason = EventResolver.GetUnavailableReason(state, choice);
            choiceButtons[i].interactable = reason == null;
            var lines = new List<string> { $"{i + 1}. {choice.Label}" };
            if (choice.AirCost > 0)
                lines.Add($"Spend {choice.AirCost} Air");
            if (choice.HealthCost > 0)
                lines.Add($"Sacrifice {choice.HealthCost} HP");
            if (choice.Kind == EventChoiceKind.LockerRisk)
            {
                lines.Add($"{choice.SuccessChance * 100f:0.##}% chance of equipment salvage");
                lines.Add($"{(1f - choice.SuccessChance) * 100f:0.##}% chance of losing {choice.FailureDamage} HP");
            }
            if (choice.Kind == EventChoiceKind.EquipmentSalvage)
                lines.Add("Equipment salvage if you survive");
            if (choice.Kind == EventChoiceKind.Leave)
                lines.Add("No additional cost");
            if (choice.HealthRecovery > 0)
                lines.Add(Recovery("HP", choice.HealthRecovery, state.MaxHealth - state.Health + choice.HealthCost));
            if (choice.AirRecovery > 0)
                lines.Add(Recovery("Air", choice.AirRecovery, state.MaxAir - state.Air + choice.AirCost));
            if (choice.StaminaRecovery > 0)
                lines.Add(Recovery("Stamina", choice.StaminaRecovery, state.MaxStamina - state.Stamina));
            if (reason != null)
                lines.Add(reason);
            choiceLabels[i].text = string.Join("\n", lines);
        }
    }

    private static string Recovery(string resource, int maximum, float capacity) =>
        $"Recover up to {maximum} {resource} (+{Mathf.Min(maximum, capacity):0.#} now)";
}
