using System.Collections.Generic;
using Core;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: jaki nastrój ma osada w danym stanie gry.
    /// Zmienia: nic (czyste funkcje). Używane przez: SettlementAtmosphere.
    /// </summary>
    public static class MoodRules
    {
        /// <summary>Tyle dni przed zamknięciem labiryntu świat zaczyna gasnąć.</summary>
        public const int DreadDays = 10;

        public static Mood Of(GameState state)
        {
            // Po końcu gry liczy się tylko wynik: ucieczka o świcie albo noc w zamknięciu.
            if (state.IsOver)
                return new Mood(state.Outcome == GameOutcome.Escaped ? DayTime.Escaped : DayTime.Trapped, 0, new string[0]);
            var events = new List<string>();
            foreach (SettlementEvent settlementEvent in state.SettlementEvents)
            {
                if (settlementEvent.IsActiveOn(state.CurrentDay))
                    events.Add(settlementEvent.Definition.Id);
            }
            return new Mood(TimeOf(state), DreadOf(state.ClosingDaysLeft), events,
                ShadowOf(state.ClosingDaysLeft, SituationRules.ClosingDays(state)));
        }

        /// <summary>Pod menu głównym zawsze jest spokojna noc, bez wydarzeń i bez śladów końca.</summary>
        public static Mood InMenu()
        {
            return new Mood(DayTime.Evening, 0, new string[0]);
        }

        // Pierwsza położona kość zaczyna dzień pracy. Jej cofnięcie cofa też światło.
        private static DayTime TimeOf(GameState state)
        {
            if (state.Phase == Phase.Evening)
                return DayTime.Evening;
            return state.Assignments.Entries.Count == 0 ? DayTime.Morning : DayTime.Day;
        }

        /// <summary>0 pierwszego dnia, 1 w ostatnim; rośnie codziennie o tyle samo.</summary>
        public static float ShadowOf(int daysLeft, int allDays)
        {
            return allDays <= 1 ? 1 : Mathf.Clamp01((allDays - daysLeft) / (float)(allDays - 1));
        }

        /// <summary>0 na długo przed końcem, 1 w ostatnim dniu.</summary>
        public static float DreadOf(int daysLeft)
        {
            return Mathf.Clamp01((DreadDays + 1 - daysLeft) / (float)DreadDays);
        }
    }
}
