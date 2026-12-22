namespace Core
{
    /// <summary>
    /// Rola: przerzuca wolną kość mieszkańca (zużywa przerzut, np. z Wypoczętego).
    /// Nie da się jej cofnąć: cofnięcie pozwalałoby losować do skutku. Przydziały innych kości zostają.
    /// </summary>
    public class RerollDieCommand : ICommand
    {
        private readonly int residentId;
        private readonly int dieIndex;

        public RerollDieCommand(int residentId, int dieIndex)
        {
            this.residentId = residentId;
            this.dieIndex = dieIndex;
        }

        public void Execute(GameState state)
        {
            DiceSystem.Reroll(state, residentId, dieIndex);
        }
    }
}
