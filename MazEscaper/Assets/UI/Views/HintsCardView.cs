using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: karta "Wskazowki" w prawej kolumnie: ślady prowadzące do obecnego celu etapu (Komora, potem Wyjście),
    /// żeby wskazówka nie ginęła w historii wyprawy. Bez wskazówek karta jest schowana.
    /// Zmienia: tylko własne UI.
    /// </summary>
    public class HintsCardView : GameView
    {
        [SerializeField] private GameObject card;
        [SerializeField] private TMP_Text text;

        public override void Render(GameState state)
        {
            List<TrailHint> hints = TrailRules.CurrentHints(state);
            card.SetActive(hints.Count > 0);
            var lines = new List<string>();
            foreach (TrailHint hint in hints)
                lines.Add(UiExpeditionText.HintText(state, hint));
            text.text = string.Join("\n", lines);
        }
    }
}
