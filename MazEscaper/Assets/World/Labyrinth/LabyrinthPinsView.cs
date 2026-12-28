using System.Collections.Generic;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: tabliczki nad makietą labiryntu: po jednej na strefę i kłódka przy zamykanym przejściu.
    /// Treść układa UiZonePins; ten widok trzyma je nad właściwym miejscem świata.
    /// Zmienia: tylko własne UI i wspólny wybór celu. Używane przez: GameController (lista widoków).
    /// </summary>
    public class LabyrinthPinsView : GameView
    {
        // Tabliczka wisi nad dachem albo murem, a nie na podłodze.
        private const float PinHeight = LabyrinthWalls.Height;

        [SerializeField] private new Camera camera;
        [SerializeField] private SettlementCamera worldCamera;
        [SerializeField] private LabyrinthSelection selection;
        [SerializeField] private ZonePinView pinPrefab;
        [SerializeField] private ClosingPinView closingPin;
        [SerializeField] private RectTransform container;
        // Kłódka stoi obok przejścia, żeby nie zasłaniać żółtego muru.
        [SerializeField] private float closingPinOffset = 40;

        private readonly List<ZonePinView> pins = new List<ZonePinView>();
        private GameState state;
        private Vector2 closingPoint;

        public override void Render(GameState gameState)
        {
            state = gameState;
            Refresh();
        }

        // Tabliczki widać tylko nad labiryntem, a wybór może się zmienić, gdy są ukryte.
        private void OnEnable()
        {
            selection.Changed += Refresh;
            if (state != null)
                Refresh();
        }

        private void OnDisable()
        {
            selection.Changed -= Refresh;
        }

        // Po ruchu kamery (Update), żeby tabliczki nie zostawały o klatkę z tyłu.
        private void LateUpdate()
        {
            float height = PinHeight * LabyrinthReveal.At(worldCamera.Distance);
            for (int i = 0; i < state.Labyrinth.All.Count; i++)
                Place(pins[i].transform, MapGeometry.LabelPoint(state.Labyrinth.Get(i).Shape), height, 0);
            Place(closingPin.transform, closingPoint, height, closingPinOffset);
        }

        private void Refresh()
        {
            while (pins.Count < state.Labyrinth.All.Count)
            {
                ZonePinView pin = Instantiate(pinPrefab, container);
                pin.Clicked += OnPinClicked;
                pins.Add(pin);
            }
            for (int i = 0; i < pins.Count; i++)
            {
                bool used = i < state.Labyrinth.All.Count;
                pins[i].gameObject.SetActive(used);
                if (used)
                    pins[i].Show(UiZonePins.Of(state, state.Labyrinth.Get(i), selection.Goal, selection.Target));
            }
            RefreshClosing();
        }

        private void RefreshClosing()
        {
            PassageClosing closing = state.NextClosing;
            if (closing == null || !LabyrinthRules.IsPassageVisible(state.Labyrinth, closing.Passage))
            {
                closingPin.Hide();
                return;
            }
            closingPoint = MapLines.PassagePoint(state.Labyrinth, closing.Passage.First, closing.Passage.Second);
            closingPin.Show(UiZonePins.ClosingTime(state));
        }

        private void OnPinClicked(int sectorId)
        {
            if (sectorId == Sector.BaseId)
                worldCamera.Show(WorldPlace.Settlement);
            else
                selection.Toggle(sectorId);
        }

        // Płótno leży na ekranie (Overlay), więc jego współrzędne świata to piksele.
        private void Place(Transform pin, Vector2 mapPoint, float height, float offset)
        {
            Vector2 screen = camera.WorldToScreenPoint(LabyrinthSpace.ToWorld(mapPoint, height));
            pin.position = new Vector3(Mathf.Round(screen.x + offset * pin.lossyScale.x), Mathf.Round(screen.y), 0);
        }
    }
}
