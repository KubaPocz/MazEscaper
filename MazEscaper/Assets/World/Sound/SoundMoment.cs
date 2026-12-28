using System.Collections.Generic;
using System.Linq;
using Core;

namespace World
{
    /// <summary>
    /// Rola: to, co w stanie gry słychać, zapamiętane w jednej chwili. Stan gry zmienia się w miejscu,
    /// więc dopiero porównanie dwóch chwil mówi, co się właśnie stało.
    /// Zmienia: nic. Używane przez: SoundDirector.
    /// </summary>
    public class SoundMoment
    {
        private readonly int day;
        private readonly Phase phase;
        private readonly GameOutcome outcome;
        private readonly int placedDice;
        private readonly int rerollsLeft;
        private readonly bool crafted;
        private readonly bool crewAway;
        private readonly int resolvedEvents;
        private readonly int wounds;
        private readonly int failures;
        private readonly int clues;
        private readonly int closedPassages;

        public SoundMoment(GameState state)
        {
            day = state.CurrentDay;
            phase = state.Phase;
            outcome = state.Outcome;
            placedDice = state.Assignments.Entries.Count;
            rerollsLeft = state.Dice.All.Sum(dice => dice.RerollsLeft);
            crafted = state.CraftedItem != null || state.CraftedPartId != null || state.RepairedItemId.HasValue || state.BuiltUpgradeId != null;
            crewAway = state.Expeditions.Any(expedition => !expedition.IsFinished && expedition.IsAwayOn(state.CurrentDay));
            List<ExpeditionEventInstance> resolved = state.Expeditions.SelectMany(expedition => expedition.Events).Where(instance => instance.IsResolved).ToList();
            resolvedEvents = resolved.Count;
            wounds = resolved.Count(instance => instance.WoundedId.HasValue);
            failures = state.Expeditions.Count(expedition => expedition.TurnedBack) + state.Fallen.Count;
            clues = state.Clues.Count;
            closedPassages = state.ClosedPassages.Count;
        }

        /// <summary>Dźwięki tego, co zmieniło się od poprzedniej chwili tej samej gry.</summary>
        public List<SoundCue> Since(SoundMoment before)
        {
            var cues = new List<SoundCue>();
            // Koniec gry ma własną melodię i nic jej nie zagłusza.
            if (outcome != before.outcome)
            {
                cues.Add(outcome == GameOutcome.Escaped ? SoundCue.Escaped : SoundCue.Lost);
                return cues;
            }
            bool newDay = day != before.day;
            if (newDay || rerollsLeft < before.rerollsLeft)
                cues.Add(SoundCue.DiceRolled);
            if (!newDay && placedDice > before.placedDice)
                cues.Add(SoundCue.DiePlaced);
            if (crafted && phase == Phase.Evening && before.phase != Phase.Evening)
                cues.Add(SoundCue.ItemReady);
            // Ekipa rusza dalej rano i przed wieczorem.
            if (crewAway && (newDay || phase != before.phase))
                cues.Add(SoundCue.CrewMarched);
            if (resolvedEvents > before.resolvedEvents)
                cues.Add(failures > before.failures ? SoundCue.EventFailed : wounds > before.wounds ? SoundCue.EventWounded : SoundCue.EventPassed);
            if (clues > before.clues)
                cues.Add(SoundCue.NewClue);
            if (closedPassages > before.closedPassages)
                cues.Add(SoundCue.PassageClosed);
            return cues;
        }
    }
}
