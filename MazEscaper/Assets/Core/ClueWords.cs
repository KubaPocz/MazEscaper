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

        // Np. "w trzecim kregu", "2 strefy od Posagu (2H)", "zgodnie z ruchem zegara od Zrodla (1B)".
        public static string Text(Labyrinth labyrinth, Clue clue)
        {
            Sector reference = labyrinth.Get(clue.Reference);
            string from = reference.IsBase ? "osady" : $"{Genitive(reference.Landmark)} ({reference.Label})";
            switch (clue.Kind)
            {
                case ClueKind.Ring:
                    return $"w {RingName(clue.Value)} kregu";
                case ClueKind.Distance:
                    return $"{Sectors(clue.Value)} od {from}";
                default:
                    return $"{(clue.Value > 0 ? "zgodnie z ruchem zegara" : "przeciwnie do ruchu zegara")} od {from}";
            }
        }

        // Zdanie do dziennika i historii wyprawy; null = nic nowego.
        public static string Sentence(Labyrinth labyrinth, Clue clue)
        {
            return clue != null ? $"Wskazowka: {Goal(clue.Goal)} lezy {Text(labyrinth, clue)}." : "Nic nowego o drodze.";
        }

        private static string RingName(int ring)
        {
            return ring == 1 ? "pierwszym" : ring == 2 ? "drugim" : "trzecim";
        }

        private static string Sectors(int count)
        {
            return count == 1 ? "1 strefa" : count <= 4 ? $"{count} strefy" : $"{count} stref";
        }
    }
}
