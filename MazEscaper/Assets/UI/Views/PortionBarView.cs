using System;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: wybór porcji jedzenia na dole widoku osady, tylko w dzień. Przy niedoborze mówi, dla ilu osób starczy.
    /// Zmienia: tylko własne UI; wybór zgłasza zdarzeniem. Używane przez: GameController.
    /// </summary>
    public class PortionBarView : GameView
    {
        [SerializeField] private GameObject bar;
        [SerializeField] private PortionTileView[] portions;
        [SerializeField] private GameObject shortage;
        [SerializeField] private TMP_Text shortageText;

        public event Action<FoodPortion> PortionChosen;

        private void Awake()
        {
            foreach (PortionTileView portion in portions)
                portion.Clicked += OnPortionClicked;
        }

        private void OnDestroy()
        {
            foreach (PortionTileView portion in portions)
                portion.Clicked -= OnPortionClicked;
        }

        public override void Render(GameState state)
        {
            bool day = state.Phase == Phase.Day;
            bar.SetActive(day);
            foreach (PortionTileView portion in portions)
                portion.Render(state);
            string warning = day ? UiPortionText.Shortage(state) : "";
            shortage.SetActive(warning.Length > 0);
            shortageText.text = warning;
        }

        private void OnPortionClicked(FoodPortion portion)
        {
            PortionChosen?.Invoke(portion);
        }
    }
}
