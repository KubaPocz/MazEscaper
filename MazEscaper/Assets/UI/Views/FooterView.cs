using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: żółta kartka nad przyciskiem końca fazy: co jeszcze warto zrobić (PhaseReadiness) albo co nie pozwala iść dalej.
    /// Gdy nic nie zostało, znika. Zmienia: tylko własne UI.
    /// </summary>
    public class FooterView : GameView
    {
        [SerializeField] private GameObject note;
        [SerializeField] private TMP_Text text;

        public override void Render(GameState state)
        {
            var parts = new List<string>();
            if (PhaseRules.BlockReason(state) == PhaseBlockReason.ExpeditionDecisionPending)
                parts.Add("Ekipa czeka na decyzje");
            foreach (PhaseTodo item in PhaseReadiness.Pending(state))
                parts.Add(UiText.TodoShort(state, item));
            note.SetActive(parts.Count > 0);
            text.text = string.Join("\n", parts);
        }
    }
}
