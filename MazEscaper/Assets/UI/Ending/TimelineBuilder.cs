using System;
using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: oś dni na ekranie końca gry (GDD 8.3): przełomowe momenty, na przemian nad i pod osią, bez nachodzących podpisów.
    /// Gdy brakuje miejsca, odpadają najmniej ważne. Zmienia: nic. Używane przez: EndingBuilder.
    /// </summary>
    public static class TimelineBuilder
    {
        // Podpis zajmuje mniej więcej taką część osi, więc sąsiedzi po tej samej stronie muszą stać dalej od siebie.
        private const float LabelWidth = 0.115f;

        private class Moment
        {
            public int Day;
            public string Text;
            public EndingTone Tone;
        }

        public static List<TimelineMark> Build(GameState state)
        {
            int lastDay = Math.Max(state.CurrentDay, SituationRules.ClosingDays(state));
            var marks = new List<TimelineMark>();
            foreach (Moment moment in ByImportance(state))
            {
                float position = lastDay > 1 ? (moment.Day - 1f) / (lastDay - 1f) : 0f;
                bool above = marks.Count % 2 == 0;
                if (!IsFree(marks, position, above))
                    above = !above;
                if (IsFree(marks, position, above))
                    marks.Add(new TimelineMark(moment.Day, moment.Text, moment.Tone, position, above));
            }
            marks.Sort((a, b) => a.Day.CompareTo(b.Day));
            return marks;
        }

        private static bool IsFree(List<TimelineMark> marks, float position, bool above)
        {
            return marks.TrueForAll(mark => mark.IsAbove != above || Math.Abs(mark.Position - position) >= LabelWidth);
        }

        // Najważniejsze pierwsze: one dostają miejsce na osi zawsze.
        private static List<Moment> ByImportance(GameState state)
        {
            var moments = new List<Moment> { End(state) };
            if (state.Situation != null)
                moments.Add(new Moment { Day = 1, Text = state.Situation.Name });
            AddFirst(state, moments, ChronicleKind.ElementFound, EndingTone.Goal, _ => "Element w osadzie");
            AddFirst(state, moments, ChronicleKind.ExitFound, EndingTone.Goal, _ => "Znalezione Wyjscie");
            foreach (FallenResident fallen in state.Fallen)
                moments.Add(new Moment { Day = fallen.Day, Text = $"Nie zyje {fallen.Name}", Tone = EndingTone.Danger });
            AddFirst(state, moments, ChronicleKind.PassageClosed, EndingTone.Warning, _ => "Kola ruszaja");
            AddFirst(state, moments, ChronicleKind.FoodShortage, EndingTone.Warning, _ => "Brak zywnosci");
            AddFirst(state, moments, ChronicleKind.WaterShortage, EndingTone.Warning, _ => "Brak wody");
            AddFirst(state, moments, ChronicleKind.Wounded, EndingTone.Warning, entry => $"Rana: {EndingBuilder.NameOf(state, entry.ResidentId)}");
            AddFirst(state, moments, ChronicleKind.ItemMade, EndingTone.Neutral, entry => $"Gotowe: {state.Content.FindEquipment(entry.Detail).Name}");
            return moments;
        }

        private static Moment End(GameState state)
        {
            bool escaped = state.Outcome == GameOutcome.Escaped;
            return new Moment { Day = state.CurrentDay, Text = escaped ? "Ucieczka" : "Koniec", Tone = escaped ? EndingTone.Good : EndingTone.Danger };
        }

        private static void AddFirst(GameState state, List<Moment> moments, ChronicleKind kind, EndingTone tone, Func<ChronicleEntry, string> text)
        {
            ChronicleEntry entry = state.Chronicle.Find(candidate => candidate.Kind == kind);
            if (entry != null)
                moments.Add(new Moment { Day = entry.Day, Text = text(entry), Tone = tone });
        }
    }
}
