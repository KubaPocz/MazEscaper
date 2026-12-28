namespace UI
{
    /// <summary>Rola: teksty podpowiedzi samouczka: co zrobić i jedno zdanie, po co. Zmienia: nic. Używane przez: TutorialView.</summary>
    public static class TutorialText
    {
        public static string Title(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Die: return "Przeciągnij kość na Uprawę";
                case TutorialStep.Details: return "Przytrzymaj Shift";
                case TutorialStep.Labyrinth: return "Wybierz strefę przy osadzie";
                case TutorialStep.EndDay: return "Zakończ dzień";
                default: return "Tu widać, co się zmieniło";
            }
        }

        public static string Body(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Die: return "Im więcej oczek, tym więcej żywności.";
                case TutorialStep.Details: return "Zobaczysz nazwy, premie i ryzyko.";
                case TutorialStep.Labyrinth: return "Najpierw znajdźcie Komorę z elementem ucieczki, potem Wyjście.";
                case TutorialStep.EndDay: return "Wieczorem osada zje i wypije zapasy. Na górze widać, ile zostanie jutro.";
                default: return "Zasady i statusy znajdziesz zawsze w Pomocy.";
            }
        }
    }
}
