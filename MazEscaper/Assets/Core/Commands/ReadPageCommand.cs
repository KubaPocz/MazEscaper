using System;

namespace Core
{
    /// <summary>
    /// Rola: gracz przeczytał kartkę: okno nie otworzy się z nią samo drugi raz. Bez cofania. Wysyła: okno kartki.
    /// </summary>
    public class ReadPageCommand : ICommand
    {
        private readonly Landmark landmark;

        public ReadPageCommand(Landmark landmark)
        {
            this.landmark = landmark;
        }

        public void Execute(GameState state)
        {
            FoundPage page = state.Pages.Find(found => found.Landmark == landmark)
                ?? throw new InvalidOperationException($"Tej kartki osada nie ma: {landmark}.");
            page.IsRead = true;
        }
    }
}
