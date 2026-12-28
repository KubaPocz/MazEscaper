namespace Core
{
    /// <summary>
    /// Rola: treść kartki ze wskazówką napisaną słowami poprzedniej osady.
    /// Zmienia: nic. Używane przez: UI, testy.
    /// </summary>
    public static class DiaryWords
    {
        // Bez wskazówki akapit z jej miejscem znika.
        public static string Text(Labyrinth labyrinth, DiaryPageDefinition page, Clue clue)
        {
            if (clue != null)
                return page.Text.Replace(DiaryPageDefinition.CluePlaceholder, ClueLine(labyrinth, clue));
            return page.Text.Replace("\n" + DiaryPageDefinition.CluePlaceholder, "").Replace(DiaryPageDefinition.CluePlaceholder + "\n", "");
        }

        private static string ClueLine(Labyrinth labyrinth, Clue clue)
        {
            string goal = clue.Goal == SectorLocation.Exit ? "brama na zewnątrz" : "wielka sala z mechanizmem";
            switch (clue.Kind)
            {
                case ClueKind.Ring: return $"Jedno wiemy na pewno: {goal} leży {ClueWords.Text(labyrinth, clue)}.";
                case ClueKind.Distance: return $"Liczymy strefy, bo kompas wariuje. Wychodzi, że {goal} leży {ClueWords.Text(labyrinth, clue)}.";
                default: return $"Obeszliśmy krąg w obie strony. Bliżej jest {ClueWords.Text(labyrinth, clue)}: tam leży {goal}.";
            }
        }
    }
}
