namespace Core
{
    /// <summary>
    /// Rola: nazwa przejścia w zdaniu (dziennik i UI). Przejścia, którego gracz nie widzi, nie zdradza.
    /// </summary>
    public static class PassageWords
    {
        public static string Name(Labyrinth labyrinth, SectorPair passage)
        {
            Sector first = labyrinth.Get(passage.First);
            Sector second = labyrinth.Get(passage.Second);
            if (!first.IsKnown && !second.IsKnown)
                return "w nieznanej części labiryntu";
            return first.IsBase ? $"z osady do {second.Label}" : $"między {first.Label} i {second.Label}";
        }
    }
}
