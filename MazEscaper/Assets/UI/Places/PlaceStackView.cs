using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: tabliczki jednego miejsca w osadzie, obok siebie (nad placem są Ognisko i Rozmowa).
    /// Pierwsza jest główna: to jej dotyczy kliknięcie budynku i upuszczenie na niego kości.
    /// Zmienia: tylko własne UI. Używane przez: World.SettlementPlacesView (to on ustawia położenie na ekranie).
    /// </summary>
    public class PlaceStackView : MonoBehaviour
    {
        [SerializeField] private PlaceBadgeView badgePrefab;

        private readonly List<PlaceBadgeView> views = new List<PlaceBadgeView>();
        private ViewPool<PlaceBadgeView> badges;
        private int shown;

        private PlaceBadgeView Main => shown > 0 ? views[0] : null;

        /// <summary>Czy gracz trzyma nad tym miejscem kość, którą może tu położyć.</summary>
        public bool IsDropTarget
        {
            get
            {
                for (int i = 0; i < shown; i++)
                {
                    if (views[i].Hovered && views[i].AcceptsDraggedDie)
                        return true;
                }
                return false;
            }
        }

        public void Show(GameState state, IReadOnlyList<PlaceBadge> content, Action<PlaceBadgeView> onCreated)
        {
            badges ??= new ViewPool<PlaceBadgeView>(badgePrefab, (RectTransform)transform, view =>
            {
                views.Add(view);
                onCreated(view);
            });
            shown = content.Count;
            badges.Show(content, (view, badge) => view.Show(state, badge));
        }

        public void SetBuildingHovered(bool hovered)
        {
            if (Main != null)
                Main.SetBuildingHovered(hovered);
        }

        public void DropDie(DieView die)
        {
            if (Main != null)
                Main.DropDie(die);
        }

        public void Select(string placeId)
        {
            foreach (PlaceBadgeView view in views)
                view.Select(placeId);
        }

        public void Click()
        {
            if (Main != null)
                Main.Click();
        }
    }
}
