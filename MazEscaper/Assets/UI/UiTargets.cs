using Core;

namespace UI
{
    /// <summary>
    /// Rola: nazwa i ikona miejsca, na które kładzie się kość (stanowisko, dzień wolny, czynność).
    /// Czynność dostępna tylko w dniu zdarzenia ma jego ikonę, tak jak karta tego zdarzenia. Zmienia: nic.
    /// Używane przez: SettlerRowBuilder.
    /// </summary>
    public static class UiTargets
    {
        public static string Name(GameContent content, string targetId)
        {
            if (targetId == AssignmentPlan.RestId)
                return "Dzień wolny";
            PositionDefinition position = content.FindPosition(targetId);
            return position != null ? position.Name : content.FindAction(targetId)?.Name ?? targetId;
        }

        public static string IconId(GameContent content, string targetId)
        {
            return content.FindAction(targetId)?.AvailableDuringEventId ?? targetId;
        }
    }
}
