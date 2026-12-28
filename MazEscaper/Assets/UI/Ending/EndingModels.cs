using System.Collections.Generic;

namespace UI
{
    /// <summary>Rola: znaczenie koloru na ekranie końca: zwykłe zdarzenie, ostrzeżenie, krok do celu, strata, sukces.</summary>
    public enum EndingTone
    {
        Neutral,
        Warning,
        Goal,
        Danger,
        Good
    }

    /// <summary>Rola: punkt na osi dni. Position 0..1 to miejsce na osi, IsAbove mówi, z której strony stoi podpis.</summary>
    public class TimelineMark
    {
        public int Day { get; }
        public string Text { get; }
        public EndingTone Tone { get; }
        public float Position { get; }
        public bool IsAbove { get; }

        public TimelineMark(int day, string text, EndingTone tone, float position, bool isAbove)
        {
            Day = day;
            Text = text;
            Tone = tone;
            Position = position;
            IsAbove = isAbove;
        }
    }

    /// <summary>Rola: karta jednej osoby w części "Co sie z nimi stalo".</summary>
    public class EpilogueCard
    {
        public SettlerPortrait Portrait { get; set; }
        public string Name { get; set; }
        public string Badge { get; set; } = "";
        public bool WishFulfilled { get; set; }
        public EndingTone Tone { get; set; }
        public string Text { get; set; }
    }

    /// <summary>Rola: cała treść ekranu końca gry.</summary>
    public class EndingDetails
    {
        public string IconId { get; set; }
        public EndingTone Tone { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public List<TimelineMark> Timeline { get; set; }
        public List<EpilogueCard> People { get; set; }
        public List<(string Value, string Caption)> Numbers { get; } = new List<(string Value, string Caption)>();
        public string LessonsTitle { get; set; }
        public string Lessons { get; set; }
        public string AgainLabel { get; set; }
    }
}
