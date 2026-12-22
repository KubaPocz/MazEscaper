using System;
using System.Collections.Generic;
using System.Text;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ekran końca gry (GDD 1.6, 10.2): wynik, dlaczego, krótkie podsumowanie i "Nowa gra".
    /// Zasłania resztę interfejsu (leży nad nim w hierarchii), więc po końcu gry nic innego nie da się kliknąć.
    /// Komponent siedzi na zawsze aktywnym obiekcie, a włączana jest tylko zasłona (overlay).
    /// </summary>
    public class GameOverView : GameView
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button newGameButton;

        public event Action NewGameRequested;

        private void Awake()
        {
            newGameButton.onClick.AddListener(() => NewGameRequested?.Invoke());
        }

        public override void Render(GameState state)
        {
            overlay.SetActive(state.IsOver);
            if (!state.IsOver)
                return;
            titleText.text = state.Outcome == GameOutcome.Escaped ? "Ucieczka!" : "Koniec";
            bodyText.text = Body(state);
        }

        // Czego zabrakło do ucieczki i gdzie to leżało (po końcu gry mapa nie jest już tajemnicą).
        private static string WhatWasMissing(GameState state)
        {
            Sector chamber = EscapeRules.Find(state.Labyrinth, SectorLocation.MechanismChamber);
            Sector exit = EscapeRules.Find(state.Labyrinth, SectorLocation.Exit);
            string exitPlace = exit != null ? $" w sektorze {exit.Label}" : "";
            if (!EscapeRules.IsExitOpen(state))
                return $"Element ucieczki czekal w Komorze mechanizmu{(chamber != null ? $" w sektorze {chamber.Label}" : "")}, a Wyjscie{exitPlace}.";
            if (!EscapeRules.CanPlanEscape(state))
                return $"Wyjscie bylo otwarte, ale nikt go nie znalazl. Lezalo{exitPlace}.";
            return $"Wyjscie{exitPlace} bylo otwarte i znane, ale osada nie zdazyla do niego dojsc.";
        }

        private static string FallenNames(GameState state)
        {
            var names = new List<string>();
            foreach (FallenResident fallen in state.Fallen)
                names.Add(fallen.Name);
            return string.Join(", ", names);
        }

        private static string Body(GameState state)
        {
            var b = new StringBuilder();
            switch (state.Outcome)
            {
                case GameOutcome.Escaped:
                    b.AppendLine($"Dnia {state.CurrentDay} osada przeszla przez Wyjscie i opuscila labirynt.");
                    b.AppendLine(UiStyle.Secondary(state.Fallen.Count == 0
                        ? "Nikt nie zostal w srodku."
                        : $"W labiryncie zostali: {FallenNames(state)}."));
                    break;
                case GameOutcome.AllDead:
                    b.AppendLine($"Dnia {state.CurrentDay} zmarl ostatni mieszkaniec.");
                    break;
                default:
                    b.AppendLine($"Labirynt zamknal sie dnia {state.CurrentDay}, zanim osada znalazla droge wyjscia.");
                    b.AppendLine(UiStyle.Secondary(WhatWasMissing(state)));
                    break;
            }
            b.AppendLine();
            b.AppendLine(UiStyle.Row("Przezyli", $"<b>{state.Residents.Count}</b>", 40));
            b.AppendLine(UiStyle.Row("Polegli", $"<b>{state.Fallen.Count}</b>", 40));
            int mapped = LabyrinthRules.CountInState(state.Labyrinth, SectorState.Mapped)
                + LabyrinthRules.CountInState(state.Labyrinth, SectorState.Explored) - 1;
            b.AppendLine(UiStyle.Row("Sektory", $"<b>{mapped}</b> {UiStyle.Secondary($"z {state.Labyrinth.Size * state.Labyrinth.Size - 1}")}", 40));
            int expeditions = 0;
            foreach (Expedition expedition in state.Expeditions)
            {
                if (expedition.IsFinished)
                    expeditions++;
            }
            b.Append(UiStyle.Row("Wyprawy", $"<b>{expeditions}</b>", 40));
            return b.ToString();
        }
    }
}
