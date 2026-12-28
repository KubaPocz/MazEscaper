using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: zdjęcie osadnika po id, to samo w każdym miejscu ekranu, także dla poległych.
    /// Zmienia: nic poza własną pamięcią wczytanych wyglądów.
    /// Używane przez: lista osadników, tabliczki budynków, wybór ekipy, okno osadnika, ekran startu, Dziennik, ekran końca.
    /// </summary>
    public static class UiPortraits
    {
        private const string AssetPath = "SettlerLooks";

        private static SettlerLooksAsset asset;

        public static IReadOnlyList<SettlerLook> Looks
        {
            get
            {
                if (asset == null)
                    asset = Resources.Load<SettlerLooksAsset>(AssetPath);
                return asset.Looks;
            }
        }

        public static SettlerPortrait Of(GameState state, int residentId)
        {
            List<(int Id, string Name)> roster = Roster(state);
            int index = roster.FindIndex(person => person.Id == residentId);
            if (index < 0)
                return new SettlerPortrait(null, null);
            List<SettlerLook> looks = SettlerLooks.Assign(roster.ConvertAll(person => person.Name), Looks);
            bool repeated = looks.FindIndex(look => look == looks[index]) < index;
            return new SettlerPortrait(looks[index]?.Photo, roster[index].Name, repeated);
        }

        // Wygląd tej samej osoby, co na zdjęciu; null, gdy nie ma takiej osoby.
        public static SettlerLook LookOf(GameState state, int residentId)
        {
            List<(int Id, string Name)> roster = Roster(state);
            int index = roster.FindIndex(person => person.Id == residentId);
            return index < 0 ? null : SettlerLooks.Assign(roster.ConvertAll(person => person.Name), Looks)[index];
        }

        // Żywi i polegli w kolejności id, czyli zawsze ta sama lista przez całą grę.
        private static List<(int Id, string Name)> Roster(GameState state)
        {
            var roster = new List<(int Id, string Name)>();
            foreach (Resident resident in state.Residents)
                roster.Add((resident.Id, resident.Name));
            foreach (FallenResident fallen in state.Fallen)
                roster.Add((fallen.Id, fallen.Name));
            roster.Sort((a, b) => a.Id.CompareTo(b.Id));
            return roster;
        }
    }
}
