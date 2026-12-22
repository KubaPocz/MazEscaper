using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: rzuty i wydawanie kości ekipy (prototyp 2.0, Etap 4). Każdego ranka w labiryncie pula powstaje od nowa:
    /// członek ekipy wnosi tyle kości co w osadzie (StatusRules.DiceToRoll), z karą oczek (Choroba, stres),
    /// Wypoczęty przerzut, a wyposażenie dodatkowe kości (Lina).
    /// Zmienia: Expedition.Dice, zużywa losowania. Używane przez: ExpeditionSystem, ExpeditionEventSystem, RerollPoolDieCommand.
    /// </summary>
    public static class ExpeditionDiceSystem
    {
        public static void Roll(GameState state, Expedition expedition)
        {
            var rolled = new List<PoolDie>();
            int rerolls = 0;
            foreach (int id in expedition.MemberIds)
            {
                Resident member = AssignmentRules.FindResident(state, id);
                if (member == null)
                    continue;
                int count = StatusRules.DiceToRoll(state.Config, member);
                for (int i = 0; i < count; i++)
                    rolled.Add(new PoolDie(id, RollFor(state, member)));
                rerolls += StatusRules.Rerolls(member);
            }
            int extra = EquipmentRules.ExtraDice(state.Content, expedition.EquipmentIds);
            for (int i = 0; i < extra; i++)
                rolled.Add(new PoolDie(null, RollFor(state, null)));
            expedition.Dice.Set(rolled, rerolls);
        }

        public static void Reroll(GameState state, Expedition expedition, int dieIndex)
        {
            if (!ExpeditionDiceRules.CanReroll(state, expedition, dieIndex))
                throw new InvalidOperationException("Tej kosci nie mozna teraz przerzucic.");
            PoolDie die = expedition.Dice.Dice[dieIndex];
            die.Value = RollFor(state, die.OwnerId.HasValue ? AssignmentRules.FindResident(state, die.OwnerId.Value) : null);
            expedition.Dice.RerollsLeft--;
        }

        public static void Spend(Expedition expedition, IReadOnlyList<int> indices)
        {
            if (indices == null)
                return;
            foreach (int index in indices)
                expedition.Dice.Dice[index].Spent = true;
        }

        private static int RollFor(GameState state, Resident owner)
        {
            int value = state.Random.NextInt(1, state.Config.DieFaces + 1);
            return owner == null ? value : DiceRules.Clamp(state.Config, value - DiceRules.PipPenalty(state.Config, owner));
        }
    }
}
