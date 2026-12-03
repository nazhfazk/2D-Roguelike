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
    [SerializeField] private ChoiceCardStyle cardStyle = new();
    [SerializeField] private RectTransform illustrationFrame;

    private RunController run;
    private IReadOnlyList<EventChoice> choices;
    private Action resolved;
    private int selectedIndex;
    private int openedFrame;
    private bool previousNavigationEvents;
    private Vector2 narrativePosition;
    private Vector2 narrativeSize;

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
        LayoutNarrative(illustration.enabled);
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

    private void LayoutNarrative(bool hasIllustration)
    {
        if (illustrationFrame == null)
            return;

        var rect = narrative.rectTransform;
        if (narrativeSize == Vector2.zero)
        {
            narrativePosition = rect.anchoredPosition;
            narrativeSize = rect.sizeDelta;
        }
        illustrationFrame.gameObject.SetActive(hasIllustration);
        float reclaimed = hasIllustration ? 0f : illustrationFrame.sizeDelta.x + 24f;
        rect.anchoredPosition = narrativePosition - Vector2.right * (reclaimed * .5f);
        rect.sizeDelta = narrativeSize + Vector2.right * reclaimed;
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
        if (keyboard == null || Time.frameCount == openedFrame || run?.BlocksGameplayInput == true)
            return;

        if (keyboard.aKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            MoveSelection(-1);
        else if (keyboard.dKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            MoveSelection(1);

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

    private void MoveSelection(int direction)
    {
        if (choices == null)
            return;

        int count = choices.Count;
        int index = selectedIndex < 0 && direction < 0 ? 0 : selectedIndex;
        for (int step = 0; step < count; step++)
        {
            index = (index + direction + count) % count;
            if (choiceButtons[index].interactable)
            {
                Select(index);
                return;
            }
        }
    }

    private void Select(int index)
    {
        if (run?.BlocksGameplayInput == true || (index >= 0 && !choiceButtons[index].interactable))
            return;

        selectedIndex = index;
        confirmButton.interactable = index >= 0;
        for (int i = 0; i < choiceButtons.Length; i++)
            cardStyle.Apply(choiceButtons[i], i == index, choiceButtons[i].interactable);
    }

    private void Confirm()
    {
        if (Time.frameCount == openedFrame || run == null || run.BlocksGameplayInput || selectedIndex < 0)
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
            var lines = new List<string> { $"<size=28><b>{i + 1}. {choice.Label}</b></size>" };
            if (choice.AirCost > 0)
                lines.Add($"Spend {choice.AirCost} Air");
            if (choice.HealthCost > 0)
                lines.Add($"Sacrifice {choice.HealthCost} HP");
            if (choice.Kind == EventChoiceKind.LockerRisk)
            {
                lines.Add($"{choice.SuccessChance * 100f:0.##}% equipment salvage if you survive");
                lines.Add($"{(1f - choice.SuccessChance) * 100f:0.##}% lose {choice.FailureDamage} HP");
            }
            if (choice.Kind == EventChoiceKind.EquipmentSalvage)
                lines.Add("Equipment salvage if you survive");
            if (choice.Kind == EventChoiceKind.Leave)
                lines.Add("No additional cost");
            if (reason != null)
            {
                if (choice.HealthRecovery > 0)
                    lines.Add($"Restore up to {choice.HealthRecovery} HP");
                if (choice.AirRecovery > 0)
                    lines.Add($"Restore up to {choice.AirRecovery} Air");
                if (choice.StaminaRecovery > 0)
                    lines.Add($"Restore up to {choice.StaminaRecovery} Stamina");
                lines.Add($"<color=#EF9D90>{reason}</color>");
            }
            else
            {
                int airAfterCost = state.Air - choice.AirCost;
                if (choice.HealthRecovery > 0)
                    lines.Add(Recovery("HP", state.Health - choice.HealthCost, state.MaxHealth, choice.HealthRecovery));
                if (choice.AirRecovery > 0)
                    lines.Add(Recovery("Air", airAfterCost, state.MaxAir, choice.AirRecovery));
                if (choice.StaminaRecovery > 0)
                    lines.Add(Recovery("Stamina", state.Stamina, state.MaxStamina, choice.StaminaRecovery));
                if (airAfterCost == 0 && choice.AirRecovery == 0)
                    lines.Add("<color=#EF9D90>0 Air · Drowning on completion</color>");
            }
            choiceLabels[i].text = string.Join("\n", lines);
            cardStyle.Apply(choiceButtons[i], i == selectedIndex, choiceButtons[i].interactable);
        }
    }

    private static string Recovery(string resource, float current, float maximum, int amount)
    {
        float recovered = Mathf.Min(amount, maximum - current);
        return $"{resource} {current:0.#} → {current + recovered:0.#} (+{recovered:0.#})";
    }
}
