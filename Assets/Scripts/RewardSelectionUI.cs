using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class RewardSelectionUI : MonoBehaviour
{
    [SerializeField] private Button[] cards;
    [SerializeField] private Image[] icons;
    [SerializeField] private Text[] badges;
    [SerializeField] private Text[] titles;
    [SerializeField] private Text[] details;
    [SerializeField] private Button claimButton;
    [SerializeField] private Button skipButton;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private Color normalColor = new Color(0.08f, 0.18f, 0.22f);
    [SerializeField] private Color selectedColor = new Color(0.17f, 0.35f, 0.36f);

    private RunController run;
    private Action resolved;
    private IReadOnlyList<RewardOffer> offers;
    private int selectedIndex;
    private int openedFrame;
    private bool previousNavigationEvents;

    internal void Show(RunController controller, Action onResolved)
    {
        run = controller;
        resolved = onResolved;
        offers = run.PendingRewards;
        openedFrame = Time.frameCount;
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].gameObject.SetActive(i < offers.Count);
            if (i < offers.Count)
                Present(i, offers[i]);
        }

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
        resolved = null;
        offers = null;
    }

    private void OnEnable()
    {
        previousNavigationEvents = eventSystem.sendNavigationEvents;
        eventSystem.sendNavigationEvents = false;
        cards[0].onClick.AddListener(SelectFirst);
        cards[1].onClick.AddListener(SelectSecond);
        cards[2].onClick.AddListener(SelectThird);
        claimButton.onClick.AddListener(Claim);
        skipButton.onClick.AddListener(Skip);
    }

    private void OnDisable()
    {
        if (eventSystem != null)
            eventSystem.sendNavigationEvents = previousNavigationEvents;
        cards[0].onClick.RemoveListener(SelectFirst);
        cards[1].onClick.RemoveListener(SelectSecond);
        cards[2].onClick.RemoveListener(SelectThird);
        claimButton.onClick.RemoveListener(Claim);
        skipButton.onClick.RemoveListener(Skip);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || Time.frameCount == openedFrame || run?.BlocksGameplayInput == true)
            return;

        if (keyboard.aKey.wasPressedThisFrame)
            MoveSelection(-1);
        else if (keyboard.dKey.wasPressedThisFrame)
            MoveSelection(1);

        if (keyboard.digit1Key.wasPressedThisFrame)
            SelectFirst();
        if (keyboard.digit2Key.wasPressedThisFrame)
            SelectSecond();
        if (keyboard.digit3Key.wasPressedThisFrame)
            SelectThird();
        if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame)
            Claim();
    }

    private void SelectFirst() => Select(0);
    private void SelectSecond() => Select(1);
    private void SelectThird() => Select(2);

    private void MoveSelection(int direction)
    {
        if (offers == null || offers.Count == 0)
            return;

        int count = offers.Count;
        int start = selectedIndex < 0 && direction < 0 ? 0 : selectedIndex;
        Select((start + direction + count) % count);
    }

    private void Select(int index)
    {
        if (offers == null || index >= offers.Count || run?.BlocksGameplayInput == true)
            return;

        selectedIndex = index;
        claimButton.interactable = index >= 0;
        for (int i = 0; i < cards.Length; i++)
            cards[i].image.color = i == index ? selectedColor : normalColor;
    }

    private void Claim()
    {
        if (Time.frameCount != openedFrame && run != null && selectedIndex >= 0 &&
            run.TryClaimReward(offers[selectedIndex]))
            resolved?.Invoke();
    }

    private void Skip()
    {
        if (Time.frameCount != openedFrame && run != null && run.TrySkipReward())
            resolved?.Invoke();
    }

    private void Present(int index, RewardOffer offer)
    {
        titles[index].text = $"{index + 1}. {offer.DisplayName}";
        bool equipment = offer.Type == RewardType.Equipment;
        icons[index].enabled = equipment;
        badges[index].enabled = !equipment;

        if (equipment)
        {
            var item = offer.Equipment;
            var current = run.State.GetEquipment(item.Slot);
            icons[index].sprite = item.Icon;
            details[index].text = $"{item.Slot}\n{EquipmentDisplayText.Modifiers(item)}\n\n" +
                $"{(current == null ? "Current" : "Replaces")} {EquipmentDisplayText.Name(item.Slot, current)}\n" +
                (current == null ? "" : EquipmentDisplayText.Modifiers(current));
            return;
        }

        string resource = offer.Type == RewardType.Health ? "HP" : "Air";
        int currentValue = offer.Type == RewardType.Health ? run.State.Health : run.State.Air;
        int capacity = offer.Type == RewardType.Health ? run.State.MaxHealth : run.State.MaxAir;
        int recovered = offer.GetRecovery(run.State);
        badges[index].text = resource.ToUpperInvariant();
        details[index].text = $"Restore up to {offer.Amount} {resource}\n\n" +
            $"{resource} {currentValue}/{capacity} → {currentValue + recovered}/{capacity}\n" +
            $"Actual recovery  +{recovered} {resource}";
    }
}

internal static class EquipmentDisplayText
{
    internal static string Name(EquipmentSlot slot, EquipmentDefinition item) =>
        item != null ? item.DisplayName : slot == EquipmentSlot.Weapon ? "Base Harpoon" : "Empty";

    internal static string Modifiers(EquipmentDefinition item)
    {
        var lines = new List<string>(2);
        if (item.AttackDamageBonus != 0)
            lines.Add($"{item.AttackDamageBonus:+0;-0} attack damage");
        if (item.AttackIntervalAdjustment != 0)
            lines.Add($"{item.AttackIntervalAdjustment:+0.00;-0.00} s minimum attack interval");
        if (item.MaxHealthBonus != 0)
            lines.Add($"+{item.MaxHealthBonus} maximum HP");
        if (item.EnemyDamageReduction != 0)
            lines.Add($"{item.EnemyDamageReduction:P0} less enemy combat damage");
        if (item.TravelAirDiscount != 0)
            lines.Add($"−{item.TravelAirDiscount} Air per charged travel");
        if (item.StaminaRegenBonus != 0)
            lines.Add($"+{item.StaminaRegenBonus:P0} combat Stamina regeneration");
        return string.Join("\n", lines);
    }
}
