using System.Collections.Generic;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: tabliczki nad budynkami osady: trzyma je nad właściwym miejscem świata i łączy budynek z jego tabliczką,
    /// żeby najechanie, kliknięcie i upuszczenie kości działało tak samo na jednym i drugim.
    /// Pod miejscem, które przyjmie trzymaną kość, rysuje krąg.
    /// Zmienia: tylko własne UI i krąg. Używane przez: GameController.
    /// </summary>
    public class SettlementPlacesView : PlacesView
    {
        [SerializeField] private new Camera camera;
        [SerializeField] private List<BuildingPlace> places = new List<BuildingPlace>();
        [SerializeField] private PlaceStackView stackPrefab;
        [SerializeField] private RectTransform container;
        [SerializeField] private GroundRing ring;
        // Panele na wierzchu, spod których tabliczki się odsuwają.
        [SerializeField] private RectTransform[] panels;
        [SerializeField] private float panelGap = 8;

        private readonly List<PlaceStackView> stacks = new List<PlaceStackView>();
        // Położenia paneli w tej klatce, wspólne dla wszystkich tabliczek.
        private Rect[] panelRects;

        private void Awake()
        {
            panelRects = new Rect[panels.Length];
        }

        public override void Render(GameState state)
        {
            CreateStacks();
            List<PlaceBadge> badges = PlaceBadges.Buildings(state);
            for (int i = 0; i < places.Count; i++)
                stacks[i].Show(state, BadgesOf(places[i], badges), Listen);
        }

        public override void Select(string placeId)
        {
            foreach (PlaceStackView stack in stacks)
                stack.Select(placeId);
        }

        public override Rect? AreaOf(string placeId)
        {
            int index = places.FindIndex(place => ((IList<string>)place.Ids).Contains(placeId));
            if (index < 0)
                return null;
            return UiRects.Union(places[index].ScreenArea(camera), UiRects.OnScreen((RectTransform)stacks[index].transform));
        }

        // Po ruchu kamery (Update), żeby tabliczki nie zostawały o klatkę z tyłu.
        private void LateUpdate()
        {
            for (int i = 0; i < panels.Length; i++)
                panelRects[i] = UiRects.OnScreen(panels[i]);
            BuildingPlace target = null;
            for (int i = 0; i < stacks.Count; i++)
            {
                PlaceLabel((RectTransform)stacks[i].transform, camera.WorldToScreenPoint(places[i].LabelPoint));
                if (stacks[i].IsDropTarget)
                    target = places[i];
            }
            if (target != null)
                ring.Show(target.transform.position, target.Radius);
            else
                ring.Hide();
        }

        // Płótno leży na ekranie (Overlay), więc jego współrzędne świata to piksele.
        private void PlaceLabel(RectTransform label, Vector2 anchor)
        {
            label.position = new Vector3(Mathf.Round(anchor.x), Mathf.Round(anchor.y), 0);
            label.position += (Vector3)LabelPlacement.PushOut(UiRects.OnScreen(label), anchor, panelRects, panelGap * label.lossyScale.x);
        }

        // Nad labiryntem tabliczki są ukryte, a budynki nie łapią myszy.
        private void OnEnable()
        {
            SetPlacesActive(true);
        }

        private void OnDisable()
        {
            if (ring != null)
                ring.Hide();
            SetPlacesActive(false);
        }

        private void SetPlacesActive(bool active)
        {
            foreach (BuildingPlace place in places)
            {
                // Przy zamykaniu sceny budynki mogą zniknąć pierwsze.
                if (place != null)
                    place.SetActive(active);
            }
        }

        private void CreateStacks()
        {
            while (stacks.Count < places.Count)
            {
                PlaceStackView stack = Instantiate(stackPrefab, container);
                BuildingPlace place = places[stacks.Count];
                stack.name = place.name;
                place.Hovered += stack.SetBuildingHovered;
                place.DieDropped += stack.DropDie;
                place.Clicked += stack.Click;
                stacks.Add(stack);
            }
        }

        // W kolejności identyfikatorów miejsca: główna tabliczka pierwsza.
        private static List<PlaceBadge> BadgesOf(BuildingPlace place, List<PlaceBadge> badges)
        {
            var result = new List<PlaceBadge>();
            foreach (string id in place.Ids)
            {
                PlaceBadge badge = badges.Find(candidate => candidate.PlaceId == id);
                if (badge != null)
                    result.Add(badge);
            }
            return result;
        }
    }
}
