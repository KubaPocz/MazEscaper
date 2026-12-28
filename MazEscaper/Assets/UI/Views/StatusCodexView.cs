using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: wiedza gracza o statusach w UI.
    /// - Źródło podpowiedzi nad ikonkami statusów (LinkTooltips, prefiks "status:").
    /// - Karta "Nowy status" przy pierwszym spotkaniu statusu (kolejno, po jednej; "Rozumiem" zapisuje go jako poznany).
    /// - Codex: co gracz już zna (Pomoc pokazuje tylko poznane statusy).
    /// Wiedza jest w profilu gracza (IStatusCodex), nie w zapisie gry. Zmienia: tylko wiedzę gracza i własne UI.
    /// </summary>
    public class StatusCodexView : GameView
    {
        [Header("Karta nowego statusu")]
        [SerializeField] private GameObject cardPanel;
        [SerializeField] private TMP_Text cardText;
        [SerializeField] private Button cardConfirmButton;

        private GameState state;
        private StatusDefinition shownCard;

        private IStatusCodex codex;

        // Pomoc może zapytać wcześniej, niż obudzi się ten obiekt.
        public IStatusCodex Codex => codex ??= new StatusCodex(new PlayerPrefsKnownIdsStore(PlayerPrefsKnownIdsStore.Statuses));

        private void Awake()
        {
            cardPanel.SetActive(false);
            cardConfirmButton.onClick.AddListener(OnCardConfirmed);
        }

        private void OnEnable()
        {
            LinkTooltips.Register(UiText.StatusLinkPrefix, StatusTooltip);
            LinkTooltips.Register(UiText.StressLink, StressTooltip);
        }

        private void OnDisable()
        {
            LinkTooltips.Unregister(UiText.StatusLinkPrefix);
            LinkTooltips.Unregister(UiText.StressLink);
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            ShowNextCard();
        }

        private string StatusTooltip(string statusId)
        {
            StatusDefinition definition = state != null ? state.Content.FindStatus(statusId) : null;
            return definition != null ? UiTooltips.StatusCard(state, definition) : null;
        }

        private string StressTooltip(string unused)
        {
            return state != null ? UiTooltips.Stress(state) : null;
        }

        private void ShowNextCard()
        {
            if (shownCard != null)
                return;
            List<StatusDefinition> unknown = StatusDiscoveryRules.Unknown(state, Codex);
            if (unknown.Count == 0)
                return;
            shownCard = unknown[0];
            cardText.text = UiTooltips.StatusCard(state, shownCard);
            cardPanel.SetActive(true);
            cardPanel.transform.SetAsLastSibling();
        }

        private void OnCardConfirmed()
        {
            if (shownCard != null)
                Codex.MarkKnown(shownCard.Id);
            shownCard = null;
            cardPanel.SetActive(false);
            ShowNextCard();
        }
    }
}
