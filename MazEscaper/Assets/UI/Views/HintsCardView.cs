using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: karta "Wskazowki" w prawej kolumnie: o każdym szukanym celu (Komora, Wyjście) zebrane wskazówki
    /// i sektory, które pasują do wszystkich (te same zaznacza mapa). Gdy nic już nie trzeba szukać, karta jest schowana.
    /// Zmienia: tylko własne UI.
    /// </summary>
    public class HintsCardView : GameView
    {
        [SerializeField] private GameObject card;
        [SerializeField] private TMP_Text text;

        public override void Render(GameState state)
        {
            List<Sector> goals = ClueRules.SearchedGoals(state);
            card.SetActive(goals.Count > 0 && !state.IsOver);
            text.text = UiClueText.Card(state, goals);
        }
    }
}
