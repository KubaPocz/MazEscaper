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
