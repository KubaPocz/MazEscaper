using Core;

namespace UI
{
    /// <summary>
    /// Rola: tekst sytuacji startowej (GDD 4.11): co utrudnia, a co ułatwia. Zmienia: nic.
    /// Używane przez: ekran nowej gry, panel "Dzis w osadzie".
    /// </summary>
    public static class UiSituationText
    {
        public static string Effects(StartingSituationDefinition situation)
        {
            return $"{UiText.Colored(UiColors.WarningHex, $"<b>Trudniej:</b> {situation.HarderText}")}\n"
                + UiText.Colored(UiColors.PositiveStatusHex, $"<b>Latwiej:</b> {situation.EasierText}");
        }

        public static string Tooltip(StartingSituationDefinition situation)
        {
            return $"<b>{situation.Name}</b>\n{situation.Description}\n{Effects(situation)}";
        }
    }
}
