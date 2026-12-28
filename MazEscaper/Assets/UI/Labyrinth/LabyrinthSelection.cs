using System;
using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: co gracz ogląda w labiryncie: wybrana strefa i szukany cel (Komora albo Wyjście). Wspólne dla makiety 3D
    /// i okna z mapą, więc wybór zrobiony w jednym widać w drugim. To stan widoku, nie gry.
    /// Na liście widoków stoi przed nimi, żeby nowa gra wyczyściła wybór, zanim go narysują.
    /// Zmienia: tylko własny wybór. Używane przez: LabyrinthMapWindow, LabyrinthSearchView, ExpeditionDraft, ZoneCardView, World.
    /// </summary>
    public class LabyrinthSelection : GameView
    {
        // Kolejność zakładek.
        private static readonly SectorLocation[] Goals = { SectorLocation.MechanismChamber, SectorLocation.Exit };

        private GameState state;

        public event Action Changed;

        public int GoalTab { get; private set; }
        public int? SectorId { get; private set; }
        public SectorLocation Goal => Goals[GoalTab];

        /// <summary>Strefa do zaznaczenia razem z drogą: wybrana, a bez wyboru cel trwającej wyprawy.</summary>
        public int? Target => SectorId ?? ExpeditionRules.FindActive(state)?.Target;

        // Nowa gra albo wczytany zapis: wybór dotyczył innego labiryntu.
        public override void Render(GameState gameState)
        {
            if (state == gameState)
                return;
            state = gameState;
            SectorId = null;
            GoalTab = DefaultGoal();
        }

        public void ShowGoal(int tab)
        {
            GoalTab = tab;
            Changed?.Invoke();
        }

        // Osady nie da się wybrać jako celu.
        public void Select(int? sectorId)
        {
            SectorId = sectorId == Sector.BaseId ? null : sectorId;
            Changed?.Invoke();
        }

        // Drugie kliknięcie tej samej strefy zdejmuje wybór.
        public void Toggle(int sectorId)
        {
            Select(sectorId == SectorId ? (int?)null : sectorId);
        }

        // Po znalezieniu Komory szuka się już tylko Wyjścia.
        private int DefaultGoal()
        {
            List<Sector> searched = ClueRules.SearchedGoals(state);
            return searched.Count == 1 ? Array.IndexOf(Goals, searched[0].Location) : 0;
        }
    }
}
