using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public sealed class TerminalOutcomeUI : MonoBehaviour
{
    [SerializeField] private Text title;
    [SerializeField] private Text subtitle;
    [SerializeField] private Text description;
    [SerializeField] private Text expeditionDetails;
    [SerializeField] private Text resources;
    [SerializeField] private Text equipment;
    [SerializeField] private Text restartLabel;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Color victoryColor = new Color(.94f, .76f, .47f);
    [SerializeField] private Color defeatColor = new Color(.96f, .62f, .55f);

    internal Button RestartButton => restartButton;
    internal Button MainMenuButton => mainMenuButton;

    internal void Show(bool victory, RunState state, int stageCount, string defeatReason)
    {
        title.text = victory ? "THE BELL FALLS SILENT" : "CLAIMED BY THE DEEP";
        title.color = victory ? victoryColor : defeatColor;
        subtitle.text = victory ? "Expedition Complete" : "Expedition Failed";
        description.text = victory ? "The Bell-Warden has fallen. The Drowned Bell’s curse has been silenced."
            : string.IsNullOrEmpty(defeatReason) ? "Your journey ends beneath the drowned city." : defeatReason;
        expeditionDetails.text = $"Run seed  {state.Seed.ToString(CultureInfo.InvariantCulture)}    ·    Stage reached  {state.StageIndex} / {stageCount}";
        resources.text = $"HP  {state.Health} / {state.MaxHealth}\n" +
            $"Stamina  {state.Stamina.ToString("0.##", CultureInfo.InvariantCulture)} / {state.MaxStamina}\n" +
            $"Air  {state.Air} / {state.MaxAir}";
        equipment.text = $"Weapon  {Equipped(EquipmentSlot.Weapon)}\n" +
            $"Gear  {Equipped(EquipmentSlot.Gear)}\n" +
            $"Charm  {Equipped(EquipmentSlot.Charm)}";
        restartLabel.text = victory ? "New Expedition" : "Try Again";
        restartButton.interactable = true;
        mainMenuButton.interactable = true;
        gameObject.SetActive(true);

        string Equipped(EquipmentSlot slot) => EquipmentDisplayText.Name(slot, state.GetEquipment(slot));
    }
}
