using Core;

namespace UI
{
    /// <summary>
    /// Rola: morale osady na górnym pasku (GDD 5.9, wersja najprostsza: spada po śmierci towarzysza).
    /// Niskie morale (do 1) na czerwono: to zagrożenie, które w kolejnych częściach będzie miało skutki.
    /// </summary>
    public class MoraleLabelView : LabelView
    {
        public override void Render(GameState state)
        {
            string value = $"{state.Morale}/{state.Config.MaxMorale}";
            if (state.Morale <= state.Config.MinMorale + 1)
                value = UiText.Colored(UiColors.DangerHex, value);
            text.text = $"{UiStyle.Caption("Morale")} <b>{value}</b>";
        }
    }
}
