using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: morale osady na górnym pasku (GDD 5.9): spada po śmierci, brakach i Strachu, przy MoraleRefusesExpeditions
    /// nikt nie idzie na wyprawę. Na czerwono, gdy do tej granicy zostaje 1 punkt albo mniej.
    /// Podpowiedź (UiTooltips.Morale): co obniża i podnosi morale, jakie skutki ma teraz.
    /// </summary>
    public class MoraleLabelView : LabelView
    {
        [SerializeField] private TooltipTrigger tooltip;

        public override void Render(GameState state)
        {
            if (tooltip != null)
                tooltip.Text = UiTooltips.Morale(state);
            string value = $"{state.Morale}/{state.Config.MaxMorale}";
            if (state.Morale <= state.Config.MoraleRefusesExpeditions + 1)
                value = UiText.Colored(UiColors.DangerHex, value);
            text.text = $"{UiStyle.Caption("Morale")} <b>{value}</b>";
        }
    }
}
