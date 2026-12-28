using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: wspólna baza widoków z tabliczkami miejsc: budynki w świecie 3D i wydarzenia w prawej kolumnie.
    /// Dzięki niej kość upuszcza się wszędzie tak samo, a GameController nie musi wiedzieć, co jest w 3D.
    /// Zmienia: nic; chęci gracza przekazuje zdarzeniami.
    /// Klasy pochodne: SettlementEventsView, World.SettlementPlacesView. Używane przez: GameController.
    /// </summary>
    public abstract class PlacesView : GameView
    {
        /// <summary>Osoba, kość i cel.</summary>
        public event Action<int, int, string> DieDropped;
        public event Action<int, int> TakeBackRequested;
        public event Action<PlaceBadgeView> PlaceClicked;

        // Miejsce, którego okienko jest otwarte (null: żadne), ma niebieską obwódkę.
        public virtual void Select(string placeId)
        {
        }

        /// <summary>Prostokąt ekranu z budynkiem i jego tabliczką; null, gdy takiego miejsca tu nie ma.</summary>
        public virtual Rect? AreaOf(string placeId)
        {
            return null;
        }

        protected void Listen(PlaceBadgeView view)
        {
            view.DieDropped += (residentId, die, target) => DieDropped?.Invoke(residentId, die, target);
            view.TakeBackRequested += (residentId, die) => TakeBackRequested?.Invoke(residentId, die);
            view.Clicked += clicked => PlaceClicked?.Invoke(clicked);
        }
    }
}
