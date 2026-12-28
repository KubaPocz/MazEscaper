using System;

namespace Core
{
    /// <summary>
    /// Rola: rzuty kości (prototyp 2.0, Etap 2). Rano każdy mieszkaniec w osadzie rzuca tyloma kośćmi,
    /// ile zostawiają mu statusy (StatusRules.DiceToRoll), i dostaje przerzuty ze statusów (Wypoczęty) i spełnionego pragnienia.
    /// Ekipa w labiryncie nie rzuca. Kolejność rzutów: mieszkańcy po kolei (stała dla seeda).
    /// Zmienia: GameState.Dice, zużywa losowania. Używane przez: PhaseSystem (nowy dzień), GameState (dzień 1),
    /// RerollDieCommand.
    /// </summary>
    public static class DiceSystem
    {
        public static void RollMorning(GameState state)
        {
            state.Dice.Clear();
            foreach (Resident resident in state.Residents)
            {
                if (ExpeditionRules.IsAwayToday(state, resident.Id))
                    continue;
                int count = StatusRules.DiceToRoll(state.Config, resident);
                var values = new int[count];
                for (int i = 0; i < count; i++)
                    values[i] = RollDie(state);
                state.Dice.Set(resident.Id, values, StatusRules.Rerolls(resident) + WishRules.ExtraRerolls(state.Config, resident));
            }
        }

        public static void Reroll(GameState state, int residentId, int dieIndex)
        {
            if (!DiceRules.CanReroll(state, residentId, dieIndex))
                throw new InvalidOperationException("Tej kości nie można teraz przerzucić.");
            ResidentDice dice = state.Dice.Of(residentId);
            dice.SetValue(dieIndex, RollDie(state));
            dice.RerollsLeft--;
        }

        private static int RollDie(GameState state)
        {
            return state.Random.NextInt(1, state.Config.DieFaces + 1);
        }
    }
}
