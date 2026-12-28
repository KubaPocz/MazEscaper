using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty pragnień osadników (GDD 5.10): postęp, nagroda, gdzie jest wymarzone miejsce. Nazwę i opis daje WishWords.
    /// Zmienia: nic. Używane przez: okna Osadnik i Dziennik, ekran startu, raport.
    /// </summary>
    public static class UiWishText
    {
        // "spelnione", "1 z 3" albo "jeszcze nie"
        public static string Progress(ResidentWish wish)
        {
            if (wish.IsFulfilled)
                return UiText.Colored(UiColors.PositiveStatusHex, "spelnione");
            return wish.Definition.Count > 1 && wish.Progress > 0 ? $"{wish.Progress} z {wish.Definition.Count}"
                : UiText.Colored(UiColors.MutedHex, "jeszcze nie");
        }

        public static string Reward(GameConfig config)
        {
            return $"-{config.StressReliefWish}% stresu i na stale {RerollsText(config)} dziennie";
        }

        public static string RerollsText(GameConfig config)
        {
            return config.WishRerolls == 1 ? "1 dodatkowy przerzut kosci" : $"{config.WishRerolls} dodatkowe przerzuty kosci";
        }

        // Opis z tym, co już wiadomo o miejscu.
        public static string DescriptionWithPlace(GameState state, ResidentWish wish)
        {
            Sector place = WishRules.KnownLandmark(state, wish);
            string description = WishWords.Description(wish);
            return place != null && !wish.IsFulfilled ? $"{description} {ClueWords.Name(wish.Landmark)} jest juz na mapie, w strefie {place.Label}." : description;
        }
    }
}
