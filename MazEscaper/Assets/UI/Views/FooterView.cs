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
        [SerializeField] private ExpeditionDraft draft;

        private GameState state;

        private void Awake()
        {
            draft.Changed += Refresh;
        }

        private void OnDestroy()
        {
            draft.Changed -= Refresh;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            Refresh();
        }

        private void Refresh()
        {
            if (state == null)
                return;
            var parts = new List<string>();
            if (PhaseRules.BlockReason(state) == PhaseBlockReason.ExpeditionDecisionPending)
                parts.Add("Ekipa czeka na decyzje");
            foreach (PhaseTodo item in PhaseReadiness.Pending(state))
            {
                // Gracz właśnie układa tę wyprawę: przypomnienie tylko zasłaniałoby panel planu.
                if (item == PhaseTodo.ExpeditionNotPlanned && draft.IsOpen)
                    continue;
                parts.Add(UiText.TodoShort(state, item));
            }
            note.SetActive(parts.Count > 0);
            text.text = string.Join("\n", parts);
        }
    }
}
