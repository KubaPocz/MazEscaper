using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: historia osadnika z kroniki gry, po jednej linii na zdarzenie. Bez czasowników w rodzaju męskim lub żeńskim,
    /// bo gra nie zna płci osadnika. Zmienia: nic. Używane przez: SettlerView.
    /// </summary>
    public static class UiHistoryText
    {
        // Od najstarszego; gdy wpisów jest więcej niż max, zostają ostatnie.
        public static List<(int day, string text)> Entries(GameState state, int residentId, int max)
        {
            var lines = new List<(int day, string text)>();
            foreach (ChronicleEntry entry in state.Chronicle)
            {
                string text = entry.ResidentId == residentId ? Text(state, entry) : null;
                if (text != null)
                    lines.Add((entry.Day, text));
            }
            return lines.Count > max ? lines.GetRange(lines.Count - max, max) : lines;
        }

        private static string Text(GameState state, ChronicleEntry entry)
        {
            switch (entry.Kind)
            {
                case ChronicleKind.Mapped: return $"zmapowana strefa {state.Labyrinth.Get(int.Parse(entry.Detail)).Label}";
                case ChronicleKind.SafeNight: return "nocleg w labiryncie, powrot bez rany";
                case ChronicleKind.HardNight: return "nocleg w labiryncie, powrot z rana";
                case ChronicleKind.DayOff: return "dzien wolny";
                case ChronicleKind.Wounded: return UiText.Status(state.Content, entry.Detail);
                case ChronicleKind.ItemMade: return $"gotowy przedmiot: {state.Content.FindEquipment(entry.Detail).Name}";
                case ChronicleKind.WishFulfilled: return UiText.Colored(UiColors.PositiveStatusHex, "spelnione pragnienie");
                default: return null;
            }
        }
    }
}
