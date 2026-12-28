using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: prawa kolumna widoku osady: dzisiejsze wydarzenia (z miejscem na kość odpowiedzi), zapowiedzi na jutro i ryzyka.
    /// Zmienia: tylko własne UI. Używane przez: GameController.
    /// </summary>
    public class SettlementEventsView : PlacesView
    {
        [SerializeField] private PlaceBadgeView badgePrefab;
        [SerializeField] private RectTransform container;

        private ViewPool<PlaceBadgeView> badges;

        public override void Render(GameState state)
        {
            badges ??= new ViewPool<PlaceBadgeView>(badgePrefab, container, Listen);
            badges.Show(PlaceBadges.Events(state), (view, badge) => view.Show(state, badge));
        }
    }
}
