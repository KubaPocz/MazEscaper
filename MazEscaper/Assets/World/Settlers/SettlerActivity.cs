using Core;

namespace World
{
    /// <summary>
    /// Rola: gdzie w osadzie powinna być dana osoba i jak chodzi, odczytane ze stanu gry.
    /// Zmienia: nic (czyste funkcje). Używane przez: SettlersView.
    /// </summary>
    public static class SettlerActivity
    {
        /// <summary>Ognisko: tu są osoby bez zajęcia, a wieczorem cała osada.</summary>
        public const string CampId = "camp";
        /// <summary>Brama, którą ekipa wychodzi do labiryntu i wraca.</summary>
        public const string GateId = "gate";
        /// <summary>Brama, przy której wszyscy stają po ucieczce.</summary>
        public const string EscapeId = "escape";

        // Najpierw najcięższy stan: ranny kuleje także wtedy, gdy jest zmęczony.
        private static readonly (SettlerGait Gait, string[] Statuses)[] Gaits =
        {
            (SettlerGait.WalkHurt, new[] { StatusIds.SevereWound, StatusIds.Wounded }),
            (SettlerGait.WalkTired, new[] { StatusIds.Exhaustion, StatusIds.Fatigue, StatusIds.Sickness }),
            (SettlerGait.WalkLight, new[] { StatusIds.Rested })
        };

        public static string PlaceOf(GameState state, Resident resident)
        {
            if (state.Outcome == GameOutcome.Escaped)
                return EscapeId;
            // W dniu powrotu wyprawa jest już wieczorem skończona, więc ekipa wraca do ogniska.
            Expedition expedition = ExpeditionRules.ExpeditionOf(state, resident.Id, state.CurrentDay);
            if (expedition != null && !expedition.IsFinished)
                return GateId;
            return state.Phase == Phase.Day && !state.IsOver ? MainTarget(state.Assignments, resident.Id) ?? CampId : CampId;
        }

        public static SettlerGait GaitOf(Resident resident)
        {
            foreach ((SettlerGait gait, string[] statuses) in Gaits)
            {
                if (resident.Statuses.Exists(status => System.Array.IndexOf(statuses, status.Definition.Id) >= 0))
                    return gait;
            }
            return SettlerGait.WalkNormal;
        }

        // Kości mogą leżeć w kilku miejscach: postać idzie tam, gdzie jest ich najwięcej, przy remisie do pierwszego wybranego.
        private static string MainTarget(AssignmentPlan plan, int residentId)
        {
            string best = null;
            int bestDice = 0;
            foreach (Assignment entry in plan.Entries)
            {
                if (entry.ResidentId != residentId)
                    continue;
                int dice = plan.DiceCount(residentId, entry.TargetId);
                if (dice <= bestDice)
                    continue;
                best = entry.TargetId;
                bestDice = dice;
            }
            return best;
        }
    }
}
