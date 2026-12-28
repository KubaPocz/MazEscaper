using System.Collections.Generic;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: postacie osadników w osadzie 3D: po jednej na osobę, każda tam, gdzie leżą jej kości.
    /// Gdzie ma stać, mówi SettlerActivity, a jak dojdzie, SettlerFigure.
    /// Zmienia: tylko własne postacie. Używane przez: GameController (lista widoków).
    /// </summary>
    public class SettlersView : GameView
    {
        [SerializeField] private RuntimeAnimatorController controller;
        [SerializeField] private List<SettlerTool> tools = new List<SettlerTool>();
        // W kolejności pierwszeństwa: pierwszy pasujący i wolny.
        [SerializeField] private SettlerSpot[] spots;
        // Większe od budynków, żeby z domyślnego oddalenia było widać, co robią.
        [SerializeField] private float figureScale = 1.6f;
        // Ile razy szybciej od zwykłego spaceru: osada jest duża.
        [SerializeField] private float walkPace = 1.6f;

        private readonly Dictionary<int, SettlerFigure> figures = new Dictionary<int, SettlerFigure>();
        private SpotAllocation allocation = new SpotAllocation();
        private GameState shown;

        public override void Render(GameState state)
        {
            bool newGame = shown != state;
            if (newGame)
                Clear();
            shown = state;
            RemoveMissing(state);
            foreach (Resident resident in state.Residents)
                ShowResident(state, resident);
        }

        private void ShowResident(GameState state, Resident resident)
        {
            int index = allocation.Take(resident.Id, SpotsFor(SettlerActivity.PlaceOf(state, resident)));
            if (index < 0)
                return;
            if (figures.TryGetValue(resident.Id, out SettlerFigure figure))
            {
                figure.GoTo(spots[index], SettlerActivity.GaitOf(resident));
                return;
            }
            figure = Create(state, resident);
            figures[resident.Id] = figure;
            figure.PlaceAt(spots[index]);
        }

        private SettlerFigure Create(GameState state, Resident resident)
        {
            var figure = new GameObject(resident.Name).AddComponent<SettlerFigure>();
            figure.transform.SetParent(transform, false);
            figure.transform.localScale = Vector3.one * figureScale;
            figure.Setup(UiPortraits.LookOf(state, resident.Id).Model, controller, tools, walkPace);
            return figure;
        }

        private List<int> SpotsFor(string placeId)
        {
            var fitting = new List<int>();
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].Serves(placeId))
                    fitting.Add(i);
            }
            return fitting;
        }

        private void RemoveMissing(GameState state)
        {
            foreach (int id in new List<int>(figures.Keys))
            {
                if (!state.Residents.Exists(resident => resident.Id == id))
                    Remove(id);
            }
        }

        private void Clear()
        {
            foreach (int id in new List<int>(figures.Keys))
                Remove(id);
            allocation = new SpotAllocation();
        }

        private void Remove(int residentId)
        {
            Destroy(figures[residentId].gameObject);
            figures.Remove(residentId);
            allocation.Release(residentId);
        }
    }
}
