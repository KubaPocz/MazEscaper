using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: osoba pracująca w danym miejscu: zdjęcie i jej kości. Kość można stąd wziąć albo kliknąć, żeby ją zabrać.
    /// Zmienia: tylko własne UI; zabranie kości zgłasza zdarzeniem. Używane przez: PlaceBadgeView.
    /// </summary>
    public class PlaceCrewView : MonoBehaviour
    {
        [SerializeField] private PortraitView portrait;
        [SerializeField] private RectTransform diceContainer;
        [SerializeField] private PlaceDieView diePrefab;

        private ViewPool<PlaceDieView> dice;

        /// <summary>Osoba i kość, którą gracz zabiera.</summary>
        public event Action<int, int> TakeBackRequested;

        public void Show(PlaceCrew crew)
        {
            dice ??= new ViewPool<PlaceDieView>(diePrefab, diceContainer, OnDieCreated);
            portrait.Show(crew.Portrait);
            dice.Show(crew.Dice, (view, die) => view.Die.Bind(crew.ResidentId, die.Index, die.Value, die.Delta, die.Draggable));
        }

        private void OnDieCreated(PlaceDieView view)
        {
            view.Die.Clicked += die =>
            {
                if (die.Draggable)
                    TakeBackRequested?.Invoke(die.ResidentId, die.DieIndex);
            };
        }
    }
}
