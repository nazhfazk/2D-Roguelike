using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class EquipmentHUD : MonoBehaviour
{
    [SerializeField] private RunController run;
    [SerializeField] private Image[] icons;
    [SerializeField] private Text[] emptyLabels;
    [SerializeField] private EventTrigger[] hoverTargets;
    [SerializeField] private GameObject tooltip;
    [SerializeField] private Text tooltipText;

    private int hovered = -1;

    private void Awake()
    {
        for (int i = 0; i < hoverTargets.Length; i++)
        {
            int index = i;
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => ShowTooltip(index));
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => { if (hovered == index) HideTooltip(); });
            hoverTargets[i].triggers = new List<EventTrigger.Entry> { enter, exit };
        }
        HideTooltip();
    }

    private void OnEnable()
    {
        run.EquipmentChanged += Refresh;
        Refresh();
    }

    private void Start() => Refresh();

    private void OnDisable()
    {
        if (run != null)
            run.EquipmentChanged -= Refresh;
        HideTooltip();
    }

    private void Refresh()
    {
        if (run.State == null)
            return;

        for (int i = 0; i < icons.Length; i++)
        {
            var slot = (EquipmentSlot)i;
            var item = run.State.GetEquipment(slot);
            icons[i].sprite = item != null ? item.Icon : null;
            icons[i].enabled = item != null;
            emptyLabels[i].enabled = item == null;
            emptyLabels[i].text = EquipmentDisplayText.Name(slot, null);
        }
        if (hovered >= 0)
            ShowTooltip(hovered);
    }

    private void ShowTooltip(int index)
    {
        if (!isActiveAndEnabled || run.State == null)
            return;

        hovered = index;
        var slot = (EquipmentSlot)index;
        var item = run.State.GetEquipment(slot);
        string effects = item != null ? EquipmentDisplayText.Modifiers(item) :
            slot == EquipmentSlot.Weapon ? "Standard harpoon with no attachment." : "No modifiers equipped.";
        tooltipText.text = $"<color=#B39A68><size=28><b>{EquipmentDisplayText.Name(slot, item)}</b></size></color>\n" +
            $"<color=#9CB6B0>{slot}</color>\n{effects}";
        tooltip.SetActive(true);
    }

    private void HideTooltip()
    {
        hovered = -1;
        tooltip.SetActive(false);
    }
}
