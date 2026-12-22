namespace Core
{
    /// <summary>
    /// Rola: nazwy punktów orientacyjnych i celów oraz treść wskazówki jednym zdaniem (dziennik i UI, bez polskich znaków).
    /// </summary>
    public static class ClueWords
    {
        public static string Name(Landmark landmark)
        {
            switch (landmark)
            {
                case Landmark.Spring: return "Zrodlo";
                case Landmark.Collapse: return "Zawal";
                case Landmark.Statue: return "Posag";
                case Landmark.Obelisk: return "Obelisk";
                case Landmark.Camp: return "Stary oboz";
                default: return "";
            }
        }

        private static string Genitive(Landmark landmark)
        {
            switch (landmark)
            {
                case Landmark.Spring: return "Zrodla";
                case Landmark.Collapse: return "Zawalu";
                case Landmark.Statue: return "Posagu";
                case Landmark.Obelisk: return "Obelisku";
                case Landmark.Camp: return "Starego obozu";
                default: return "";
            }
        }

        public static string Goal(SectorLocation goal)
        {
            return goal == SectorLocation.Exit ? "Wyjscie" : "Komora mechanizmu";
        }

        // Np. "2 pola od Posagu (D2)", "na wschod od bazy", "w tej samej kolumnie co Zrodlo (B3)".
        public static string Text(Labyrinth labyrinth, Clue clue)
        {
            Sector reference = labyrinth.Get(clue.Reference);
            bool isBase = reference.Landmark == Landmark.None;
            string from = isBase ? "bazy" : $"{Genitive(reference.Landmark)} ({reference.Label})";
            string like = isBase ? "baza" : $"{Name(reference.Landmark)} ({reference.Label})";
            switch (clue.Kind)
            {
                case ClueKind.Distance:
                    return $"{Fields(clue.Value)} od {from}";
                case ClueKind.NorthSouth:
                    return clue.Value == 0 ? $"w tym samym rzedzie co {like}" : $"na {(clue.Value < 0 ? "polnoc" : "poludnie")} od {from}";
                case ClueKind.EastWest:
                    return clue.Value == 0 ? $"w tej samej kolumnie co {like}" : $"na {(clue.Value < 0 ? "zachod" : "wschod")} od {from}";
                default:
                    return clue.Value == 1 ? "przy brzegu mapy" : "nie przy brzegu mapy";
            }
        }

        // Zdanie do dziennika i historii wyprawy; null = nic nowego.
        public static string Sentence(Labyrinth labyrinth, Clue clue)
        {
            return clue != null ? $"Wskazowka: {Goal(clue.Goal)} lezy {Text(labyrinth, clue)}." : "Nic nowego o drodze.";
        }

        private static string Fields(int count)
        {
            return count == 1 ? "1 pole" : count >= 2 && count <= 4 ? $"{count} pola" : $"{count} pol";
        }
    }
}
