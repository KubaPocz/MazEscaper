using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: tabliczki wyprawy wiszące nad światem: nad całym labiryntem ekipa i zdarzenia na jej drodze, przy obozie "Nocuja w 2C",
    /// a w osadzie łup nad bramą, którą ekipa wróciła. Które widać, zależy od tego, na co patrzy kamera.
    /// Zmienia: tylko własne UI. Używane przez: GameController (lista widoków).
    /// </summary>
    public class ExpeditionPinsView : GameView
    {
        [SerializeField] private WorldCamera worldCamera;
        [SerializeField] private CrewStage stage;
        [SerializeField] private CrewTokenView token;
        [SerializeField] private RectTransform stopsContainer;
        [SerializeField] private RouteStopView stopPrefab;
        [SerializeField] private RectTransform camp;
        [SerializeField] private TMP_Text campText;
        [SerializeField] private RectTransform loot;
        [SerializeField] private TMP_Text lootText;
        // Tabliczka ekipy wisi nad drogą, żeby nie zasłaniać zdarzenia, przy którym stoi.
        [SerializeField] private float tokenLift = 46;
        [SerializeField] private float campLift = 135;
        // Brama stoi na skraju mapy, więc wysoko na ekranie: tabliczka wyżej weszłaby pod górny pasek.
        [SerializeField] private float lootLift = 20;

        private readonly List<RouteStopView> stopViews = new List<RouteStopView>();
        private ViewPool<RouteStopView> stopPool;
        private List<ExpeditionStop> stops = new List<ExpeditionStop>();
        private bool camping;
        private bool returned;

        /// <summary>Gracz chce zobaczyć ekipę z bliska.</summary>
        public event Action CrewRequested;

        private void Awake()
        {
            token.Clicked += () => CrewRequested?.Invoke();
        }

        public override void Render(GameState state)
        {
            Expedition active = ExpeditionRules.FindActive(state);
            bool away = active != null && active.IsAwayOn(state.CurrentDay);
            camping = away && UiExpeditionRoad.IsCamping(state, active);
            stops = away ? ExpeditionStops.Of(active) : new List<ExpeditionStop>();
            stopPool ??= new ViewPool<RouteStopView>(stopPrefab, stopsContainer, stopViews.Add);
            stopPool.Show(stops, (view, stop) => view.Show(stop.State));
            if (away)
                token.Show(state, active);
            if (camping)
                campText.text = UiExpeditionRoad.Camp(state, active);
            Expedition back = state.Phase == Phase.Evening ? ExpeditionRules.ReturnedToday(state).Find(expedition => !expedition.Result.Lost) : null;
            returned = back != null;
            if (returned)
                lootText.text = UiExpeditionRoad.Loot(state, back);
        }

        // Po ruchu kamery (Update), żeby tabliczki nie zostawały o klatkę z tyłu.
        private void LateUpdate()
        {
            bool overview = stage.IsOut && worldCamera.Place == WorldPlace.Labyrinth;
            stopsContainer.gameObject.SetActive(overview && stops.Count > 0);
            token.gameObject.SetActive(overview);
            if (overview)
            {
                for (int i = 0; i < stops.Count; i++)
                    Place(stopViews[i].transform, stage.RoutePoint(stops[i].Part), 0);
                Place(token.transform, stage.RoutePoint(stage.ShownPart), tokenLift);
            }
            bool atCamp = camping && worldCamera.Place == WorldPlace.Crew;
            camp.gameObject.SetActive(atCamp);
            if (atCamp)
                Place(camp, stage.CrewPoint, campLift);
            bool atGate = returned && worldCamera.Place == WorldPlace.Settlement;
            loot.gameObject.SetActive(atGate);
            if (atGate)
                Place(loot, stage.GatePoint, lootLift);
        }

        // Płótno leży na ekranie (Overlay), więc jego współrzędne świata to piksele.
        private static void Place(Transform pin, Vector2 screenPoint, float lift)
        {
            pin.position = new Vector3(Mathf.Round(screenPoint.x), Mathf.Round(screenPoint.y + lift * pin.lossyScale.y), 0);
        }
    }
}
