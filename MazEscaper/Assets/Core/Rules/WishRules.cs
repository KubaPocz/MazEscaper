using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły pragnień (GDD 5.10): kto dziś wieczorem w osadzie zrobi krok do swojego i co daje spełnione.
    /// Zmienia: nic. Używane przez: WishSystem, DiceSystem, widoki.
    /// </summary>
    public static class WishRules
    {
        // Dodatkowe przerzuty wolnych kości dziennie, na stałe.
        public static int ExtraRerolls(GameConfig config, Resident resident)
        {
            return resident.Wish != null && resident.Wish.IsFulfilled ? config.WishRerolls : 0;
        }

        // Kroki, które widać w planie dnia: obfita porcja, dzień wolny i Rozmowa.
        public static bool AdvancesThisEvening(GameState state, Resident resident, EveningReport report)
        {
            if (resident.Wish == null || resident.Wish.IsFulfilled || ExpeditionRules.IsAwayToday(state, resident.Id))
                return false;
            switch (resident.Wish.Definition.Kind)
            {
                case WishKind.Feast: return report.Portion == FoodPortion.Lavish && !Contains(report.HungryResidentIds, resident.Id);
                case WishKind.DayOff: return ActivityRules.IsDayOff(state, resident.Id);
                case WishKind.LeadTalk: return HasDieOn(state, resident, ActionKind.Talk);
                default: return false;
            }
        }

        public static bool HasDieOn(GameState state, Resident resident, ActionKind kind)
        {
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == kind && state.Assignments.DiceCount(resident.Id, action.Id) > 0)
                    return true;
            }
            return false;
        }

        // Punkt orientacyjny z pragnienia, jeśli gracz już wie, gdzie leży.
        public static Sector KnownLandmark(GameState state, ResidentWish wish)
        {
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (wish.Landmark != Landmark.None && sector.Landmark == wish.Landmark && sector.IsKnown)
                    return sector;
            }
            return null;
        }

        private static bool Contains(IReadOnlyList<int> ids, int id)
        {
            foreach (int value in ids)
            {
                if (value == id)
                    return true;
            }
            return false;
        }
    }
}
