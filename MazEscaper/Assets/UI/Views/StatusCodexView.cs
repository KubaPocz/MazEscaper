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
    /// - Słownik statusów (okno z przycisku): poznane z opisem, reszta ukryta.
    /// Wiedza jest w profilu gracza (IStatusCodex), nie w zapisie gry. Zmienia: tylko wiedzę gracza i własne UI.
    /// </summary>
    public class StatusCodexView : GameView
    {
        [Header("Karta nowego statusu")]
        [SerializeField] private GameObject cardPanel;
        [SerializeField] private TMP_Text cardText;
        [SerializeField] private Button cardConfirmButton;
        [Header("Slownik")]
        [SerializeField] private GameObject glossaryPanel;
        [SerializeField] private TMP_Text glossaryText;
        [SerializeField] private Button glossaryOpenButton;
        [SerializeField] private Button glossaryCloseButton;

        private IStatusCodex codex;
        private GameState state;
        private StatusDefinition shownCard;

        private void Awake()
        {
            codex = new StatusCodex(new PlayerPrefsKnownIdsStore(PlayerPrefsKnownIdsStore.Statuses));
            cardPanel.SetActive(false);
            glossaryPanel.SetActive(false);
            cardConfirmButton.onClick.AddListener(OnCardConfirmed);
            glossaryOpenButton.onClick.AddListener(() => SetGlossaryVisible(!glossaryPanel.activeSelf));
            glossaryCloseButton.onClick.AddListener(() => SetGlossaryVisible(false));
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
            if (glossaryPanel.activeSelf)
                glossaryText.text = UiTooltips.StatusGlossary(state, codex);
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
            List<StatusDefinition> unknown = StatusDiscoveryRules.Unknown(state, codex);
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
                codex.MarkKnown(shownCard.Id);
            shownCard = null;
            cardPanel.SetActive(false);
            ShowNextCard();
            if (glossaryPanel.activeSelf)
                glossaryText.text = UiTooltips.StatusGlossary(state, codex);
        }

        private void SetGlossaryVisible(bool visible)
        {
            glossaryPanel.SetActive(visible);
            if (visible)
            {
                glossaryText.text = UiTooltips.StatusGlossary(state, codex);
                glossaryPanel.transform.SetAsLastSibling();
            }
        }
    }
}
