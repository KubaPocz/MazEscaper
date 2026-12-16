using Core;

namespace UI
{
    /// <summary>
    /// Rola: morale osady na górnym pasku (GDD 5.9): spada po śmierci i brakach, przy MoraleRefusesExpeditions
    /// nikt nie idzie na wyprawę. Na czerwono, gdy do tej granicy zostaje 1 punkt albo mniej.
    /// </summary>
    public class MoraleLabelView : LabelView
    {
        public override void Render(GameState state)
        {
            string value = $"{state.Morale}/{state.Config.MaxMorale}";
            if (state.Morale <= state.Config.MoraleRefusesExpeditions + 1)
                value = UiText.Colored(UiColors.DangerHex, value);
            text.text = $"{UiStyle.Caption("Morale")} <b>{value}</b>";
        }
    }
}
