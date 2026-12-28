namespace Core
{
    /// <summary>
    /// Rola: komenda, którą da się cofnąć. Cofanie wołamy w odwrotnej kolejności niż wykonanie (CommandHistory).
    /// Wybory (porcja, racja, zlecenie Warsztatu, budowa) nie są cofane: zmienia się je, wybierając coś innego.
    /// </summary>
    public interface IUndoableCommand : ICommand
    {
        // Fałsz, gdy późniejszy wybór spoza historii zmienił to samo (np. zlecenie Warsztatu wzięło tę kość).
        bool CanUndo(GameState state);
        void Undo(GameState state);
    }
}
