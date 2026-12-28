using System.Collections.Generic;
using System.Linq;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: ekipa wyprawy na makiecie labiryntu: idzie po swojej drodze od zdarzenia do zdarzenia, staje na decyzję,
    /// a wieczorem siada przy ognisku. Miejsca na drodze liczy ExpeditionStops, kształt drogi CrewRoute.
    /// Marsz to kilka ostatnich metrów przed miejscem postoju, a tabliczka nad całym labiryntem jedzie w tym czasie całą drogę.
    /// Zmienia: tylko własne postacie, ognisko i punkt, za którym jedzie kamera. Używane przez: GameController (lista widoków).
    /// </summary>
    public class ExpeditionCrewView : CrewStage
    {
        [SerializeField] private new Camera camera;
        [SerializeField] private SettlementCamera worldCamera;
        [SerializeField] private RuntimeAnimatorController controller;
        [SerializeField] private CampNight camp;
        [SerializeField] private Transform gate;
        // Większe niż w osadzie: korytarze są szersze od jej ścieżek.
        [SerializeField] private float figureScale = 3;
        [SerializeField] private float walkPace = 1.6f;
        [SerializeField] private float marchSeconds = 2.5f;
        [SerializeField] private float headHeight = 2.1f;

        private readonly Dictionary<int, CrewFigure> figures = new Dictionary<int, CrewFigure>();
        private GameState state;
        private Expedition expedition;
        private CrewRoute route;
        private float fromPart;
        private float part;
        private bool camping;
        private float marched;

        public override bool IsOut => expedition != null;
        public override bool HasArrived => marched >= marchSeconds;
        public override float ShownPart => Mathf.Lerp(fromPart, part, Mathf.SmoothStep(0, 1, marched / marchSeconds));
        public override Vector2 CrewPoint => Screen(route.At(part), headHeight * figureScale / 2);

        public override Vector2 GatePoint => Screen(gate.position, 0);

        public override Vector2? HeadPoint(int residentId)
        {
            return figures.TryGetValue(residentId, out CrewFigure figure)
                ? Screen(figure.transform.position, headHeight * figureScale) : (Vector2?)null;
        }

        public override Vector2 RoutePoint(float routePart)
        {
            return Screen(route.At(routePart), 0);
        }

        public override void Render(GameState gameState)
        {
            // Wczytany zapis: ekipa już tam stoi, nie idzie od bramy.
            bool atOnce = state != gameState;
            state = gameState;
            Expedition active = ExpeditionRules.FindActive(state);
            if (active == null || !active.IsAwayOn(state.CurrentDay))
            {
                Leave();
                return;
            }
            if (active != expedition)
                Enter(active);
            RemoveMissing();
            Move(atOnce);
        }

        private void Update()
        {
            if (marched < marchSeconds)
                marched += Time.deltaTime;
            camp.SetDark(camping && worldCamera.Place == WorldPlace.Crew);
        }

        private void Enter(Expedition active)
        {
            Leave();
            expedition = active;
            List<int> path = LabyrinthRules.KnownPath(state.Labyrinth, active.Target);
            // Pierwszy punkt leży w osadzie: ekipa pokazuje się dopiero za bramą.
            route = new CrewRoute(LabyrinthRoute.Points(state.Labyrinth, path).Skip(1).Select(point => LabyrinthSpace.ToWorld(point)));
            part = ExpeditionStops.Gate;
            foreach (Resident member in Crew())
            {
                var figure = new GameObject(member.Name).AddComponent<CrewFigure>();
                figure.transform.SetParent(transform, false);
                figure.transform.localScale = Vector3.one * figureScale;
                figure.Setup(UiPortraits.LookOf(state, member.Id).Model, controller);
                figures[member.Id] = figure;
            }
        }

        private void Leave()
        {
            expedition = null;
            camping = false;
            camp.HideFire();
            foreach (CrewFigure figure in figures.Values)
                Destroy(figure.gameObject);
            figures.Clear();
            worldCamera.ClearCrew(gate.position);
        }

        private void Move(bool atOnce)
        {
            float next = ExpeditionStops.CrewPart(state, expedition);
            bool night = state.Phase == Phase.Evening;
            if (next == part && night == camping && !atOnce)
                return;
            fromPart = atOnce ? next : part;
            marched = atOnce || next == part ? marchSeconds : 0;
            part = next;
            camping = night;
            Vector3 point = route.At(part);
            worldCamera.SetCrew(point);
            if (camping)
                camp.ShowFire(point);
            else
                camp.HideFire();
            List<Resident> crew = Crew();
            for (int i = 0; i < crew.Count; i++)
                Move(figures[crew[i].Id], SettlerActivity.GaitOf(crew[i]), i, crew.Count);
        }

        private void Move(CrewFigure figure, SettlerGait gait, int index, int count)
        {
            Vector3 point = route.At(part);
            Vector3 direction = route.DirectionAt(part);
            if (camping)
            {
                Vector3 seat = CrewFormation.AtCamp(index, count) * figureScale;
                figure.PlaceAt(point + seat, -seat, SettlerPose.Stand);
                return;
            }
            Vector3 offset = Quaternion.Euler(0, worldCamera.NearYaw, 0) * CrewFormation.InMarch(index, count) * figureScale;
            if (HasArrived)
            {
                figure.PlaceAt(point + offset, direction, SettlerPose.Stand);
                return;
            }
            // Każdy zaczyna w takiej odległości, żeby doszedł razem z innymi, także gdy kuleje.
            float meters = SettlerGaits.Speed(gait) * walkPace * figureScale * marchSeconds;
            figure.WalkIn(route.Approach(part, meters).Select(step => step + offset).ToList(), gait, walkPace, direction, SettlerPose.Stand);
        }

        private List<Resident> Crew()
        {
            return state.Residents.FindAll(resident => expedition.Includes(resident.Id));
        }

        // Kto nie przeżył zdarzenia, znika od razu.
        private void RemoveMissing()
        {
            foreach (int id in figures.Keys.Where(id => AssignmentRules.FindResident(state, id) == null).ToList())
            {
                Destroy(figures[id].gameObject);
                figures.Remove(id);
            }
        }

        private Vector2 Screen(Vector3 position, float height)
        {
            return camera.WorldToScreenPoint(position + Vector3.up * height);
        }
    }
}
