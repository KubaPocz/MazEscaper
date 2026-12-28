using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: kamera świata widziana od strony interfejsu: na co patrzy i prośba o przelot. Dzięki niej przyciski
    /// i GameController nie muszą znać warstwy 3D.
    /// Klasa pochodna: World.SettlementCamera. Używane przez: GameController, WorldPlaceButton, WorldPlaceOnly.
    /// </summary>
    public abstract class WorldCamera : MonoBehaviour
    {
        public event Action PlaceChanged;

        public abstract WorldPlace Place { get; }

        // Płynny przelot; kółko myszy go przerywa.
        public abstract void Show(WorldPlace place);

        protected void NotifyPlaceChanged()
        {
            PlaceChanged?.Invoke();
        }
    }
}
