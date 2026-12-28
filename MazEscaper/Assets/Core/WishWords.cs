namespace Core
{
    /// <summary>
    /// Rola: nazwa i opis pragnienia z wstawionym punktem orientacyjnym ("Zobaczyc Posag", "Dojsc z ekipa do Posagu.").
    /// Zmienia: nic. Używane przez: WishSystem (dziennik), UI.
    /// </summary>
    public static class WishWords
    {
        public static string Name(ResidentWish wish)
        {
            return wish.Definition.Name.Replace(WishDefinition.LandmarkPlaceholder, ClueWords.Name(wish.Landmark));
        }

        public static string Description(ResidentWish wish)
        {
            return wish.Definition.Description.Replace(WishDefinition.LandmarkPlaceholder, ClueWords.Genitive(wish.Landmark));
        }
    }
}
