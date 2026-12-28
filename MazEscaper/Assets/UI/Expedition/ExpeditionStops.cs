using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: gdzie na drodze stoi ekipa i gdzie czekają zdarzenia. Zasady gry znają tylko ich kolejność, a tu dostają miejsce:
    /// zdarzenia z dnia wymarszu leżą równo na drodze do celu, a z następnych dni na drodze powrotnej.
    /// Zmienia: nic (czyste funkcje). Używane przez: ExpeditionPinsView, World.ExpeditionCrewView.
    /// </summary>
    public static class ExpeditionStops
    {
        public const float Gate = 0;
        public const float Target = 1;
        public const float Home = 2;

        // Tylko zdarzenia losowe: te same, które liczą paski postępu.
        public static List<ExpeditionStop> Of(Expedition expedition)
        {
            var stops = new List<ExpeditionStop>();
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                if (instance.Definition.Kind != ExpeditionEventKind.Random)
                    continue;
                ExpeditionStopState stopState = instance.IsResolved ? ExpeditionStopState.Done
                    : instance == expedition.PendingEvent ? ExpeditionStopState.Waiting : ExpeditionStopState.Ahead;
                stops.Add(new ExpeditionStop(PartOf(expedition, instance), stopState));
            }
            return stops;
        }

        // Miejsce, w którym ekipa teraz stoi albo do którego właśnie idzie.
        public static float CrewPart(GameState state, Expedition expedition)
        {
            ExpeditionEventInstance pending = expedition.PendingEvent;
            float reached = LastReached(expedition, pending);
            if (pending != null)
            {
                switch (pending.Definition.Kind)
                {
                    case ExpeditionEventKind.Random: return PartOf(expedition, pending);
                    // Ranny zostaje tam, gdzie go zraniono.
                    case ExpeditionEventKind.WoundedMember: return reached;
                    default: return System.Math.Max(Target, reached);
                }
            }
            if (expedition.TurnedBack)
                return Halfway(reached <= Target ? Home - reached : reached);
            return state.CurrentDay > expedition.DepartureDay && state.CurrentDay == expedition.ReturnDay
                ? Halfway(System.Math.Max(Target, reached)) : System.Math.Max(Target, reached);
        }

        // Ostatnie zdarzenie losowe, które ekipa ma za sobą.
        private static float LastReached(Expedition expedition, ExpeditionEventInstance pending)
        {
            float part = Gate;
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                if (instance == pending)
                    break;
                if (instance.IsResolved && instance.Definition.Kind == ExpeditionEventKind.Random)
                    part = PartOf(expedition, instance);
            }
            return part;
        }

        private static float PartOf(Expedition expedition, ExpeditionEventInstance target)
        {
            List<ExpeditionEventInstance> leg = expedition.Events.FindAll(instance => instance.Definition.Kind == ExpeditionEventKind.Random
                && IsOutward(expedition, instance) == IsOutward(expedition, target));
            float part = (leg.IndexOf(target) + 1f) / (leg.Count + 1);
            return IsOutward(expedition, target) ? part : Target + part;
        }

        private static bool IsOutward(Expedition expedition, ExpeditionEventInstance instance)
        {
            return instance.Day == expedition.DepartureDay;
        }

        private static float Halfway(float part)
        {
            return (part + Home) / 2;
        }
    }
}
