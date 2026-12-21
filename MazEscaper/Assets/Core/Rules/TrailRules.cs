using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: ślad do celu etapu (GDD 6.3, 7.4 Notatka lub ślad): dokąd prowadzi prawdziwa droga przez labirynt.
    /// Cel: Komora z elementem, a po jego zdobyciu Wyjście. Path idzie po prawdziwych przejściach (wiedza śladu,
    /// nie gracza). Zmienia: nic. Używane przez: ExpeditionEventSystem, UI.
    /// </summary>
    public static class TrailRules
    {
        public static Sector Goal(GameState state)
        {
            Sector chamber = EscapeRules.Find(state.Labyrinth, SectorLocation.MechanismChamber);
            if (chamber != null && chamber.HasEscapeElement)
                return chamber;
            return EscapeRules.Find(state.Labyrinth, SectorLocation.Exit);
        }

        // Sektory od from (bez niego) do goal włącznie po prawdziwych przejściach; pusta lista, gdy brak drogi.
        public static List<Sector> Path(Labyrinth labyrinth, GridPosition from, GridPosition goal)
        {
            var previous = new Dictionary<GridPosition, GridPosition> { [from] = from };
            var queue = new Queue<Sector>();
            queue.Enqueue(labyrinth.Get(from));
            while (queue.Count > 0)
            {
                Sector current = queue.Dequeue();
                if (current.Position == goal)
                    break;
                foreach (Direction direction in Directions.All)
                {
                    Sector next = labyrinth.Neighbor(current, direction);
                    if (next == null || previous.ContainsKey(next.Position))
                        continue;
                    previous[next.Position] = current.Position;
                    queue.Enqueue(next);
                }
            }

            var path = new List<Sector>();
            if (!previous.ContainsKey(goal) || goal == from)
                return path;
            for (GridPosition at = goal; at != from; at = previous[at])
                path.Add(labyrinth.Get(at));
            path.Reverse();
            return path;
        }

        // Wskazówki o obecnym celu etapu (po zdobyciu elementu wskazówki o Komorze tracą znaczenie), najnowsze pierwsze.
        public static List<TrailHint> CurrentHints(GameState state)
        {
            var hints = new List<TrailHint>();
            Sector goal = Goal(state);
            if (goal == null)
                return hints;
            for (int i = state.TrailHints.Count - 1; i >= 0; i--)
            {
                if (state.TrailHints[i].Goal == goal.Location)
                    hints.Add(state.TrailHints[i]);
            }
            return hints;
        }

        // Sektory, które ślad rozpoznaje: pierwszy nieznany na drodze z bazy do celu, więc zawsze łączy się ze znaną
        // mapą (droga liczona od nieznanego jeszcze celu misji potrafiła rozpoznać sektor odcięty od mapy). Gdy
        // pierwszym nieznanym jest sam cel misji, rozpoznany zostaje on i sektor za nim, żeby nawet po zawróceniu
        // ekipy nic nie było odcięte. Sam cel etapu zostaje do odkrycia. Pusta lista, gdy nie ma czego rozpoznać.
        public static List<Sector> SectorsToReveal(Labyrinth labyrinth, GridPosition goal, GridPosition missionTarget)
        {
            var revealed = new List<Sector>();
            foreach (Sector sector in Path(labyrinth, labyrinth.BasePosition, goal))
            {
                if (sector.Position == goal)
                    break;
                if (sector.State != SectorState.Unknown)
                    continue;
                revealed.Add(sector);
                if (sector.Position != missionTarget)
                    break;
            }
            return revealed;
        }

        // Kierunek z from do to, np. "na polnocny wschod"; "tutaj", gdy to ten sam sektor.
        public static string DirectionText(GridPosition from, GridPosition to)
        {
            string ns = to.Y < from.Y ? "polnoc" : to.Y > from.Y ? "poludni" : "";
            string ew = to.X > from.X ? "wschod" : to.X < from.X ? "zachod" : "";
            if (ns.Length == 0 && ew.Length == 0)
                return "tutaj";
            if (ns.Length == 0)
                return "na " + ew;
            if (ew.Length == 0)
                return ns == "polnoc" ? "na polnoc" : "na poludnie";
            return (ns == "polnoc" ? "na polnocny " : "na poludniowy ") + ew;
        }
    }
}
