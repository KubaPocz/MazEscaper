using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: karta osadnika (GDD 5.7, 5.10): cechy, pragnienie, stres, statusy i historia. Otwiera się obok listy osadników po kliknięciu osoby; drugie kliknięcie ją zamyka.
    /// Zmienia: tylko własne UI.
    /// </summary>
    public class SettlerView : GameView
    {
        private const int HistoryLines = 4;

        [SerializeField] private WindowView window;
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text traitsText;
        [SerializeField] private GameObject wishCard;
        [SerializeField] private TMP_Text wishTitle;
        [SerializeField] private TMP_Text wishText;
        [SerializeField] private TMP_Text wishReward;
        [SerializeField] private TMP_Text stressText;
        [SerializeField] private TMP_Text stressHint;
        [SerializeField] private StressBarView stressBar;
        [SerializeField] private RectTransform statusesContainer;
        [SerializeField] private DetailRowView statusPrefab;
        [SerializeField] private RectTransform historyContainer;
        [SerializeField] private DetailRowView historyPrefab;
        [SerializeField] private GameObject noHistoryText;

        /// <summary>Osoba, której karta jest otwarta; null po zamknięciu.</summary>
        public event Action<int?> PersonShown;

        private ViewPool<DetailRowView> statuses;
        private ViewPool<DetailRowView> history;
        private GameState state;
        private int residentId;

        private void Awake()
        {
            statuses = new ViewPool<DetailRowView>(statusPrefab, statusesContainer);
            history = new ViewPool<DetailRowView>(historyPrefab, historyContainer);
            window.Closed += OnClosed;
        }

        private void OnDestroy()
        {
            window.Closed -= OnClosed;
        }

        private void OnClosed()
        {
            PersonShown?.Invoke(null);
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            if (window.IsOpen)
                Refresh();
        }

        public void Toggle(int id)
        {
            if (window.IsOpen && residentId == id)
            {
                window.Close();
                return;
            }
            residentId = id;
            window.Open();
            Refresh();
            PersonShown?.Invoke(id);
        }

        private void Refresh()
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            if (resident == null || state.IsOver)
            {
                window.Close();
                return;
            }
            portrait.Show(UiPortraits.Of(state, residentId), ExpeditionRules.IsAwayToday(state, residentId));
            nameText.text = resident.Name;
            traitsText.text = UiSettlerText.Traits(state, resident);
            ShowWish(resident.Wish);
            stressText.text = $"Stres {resident.Stress}%";
            stressHint.text = UiSettlerText.StressHint(state.Config, resident);
            stressBar.Show((float)resident.Stress / state.Config.MaxStress, SettlerRowBuilder.StressMarks(state.Config));
            statuses.Show(UiSettlerText.Statuses(state, resident), (view, row) => view.Show(row));
            List<DetailRow> days = UiSettlerText.History(state, resident, HistoryLines);
            history.Show(days, (view, row) => view.Show(row));
            noHistoryText.SetActive(days.Count == 0);
        }

        private void ShowWish(ResidentWish wish)
        {
            wishCard.SetActive(wish != null);
            if (wish == null)
                return;
            wishTitle.text = $"{WishWords.Name(wish)} <size=80%>{UiWishText.Progress(wish)}</size>";
            wishText.text = UiWishText.DescriptionWithPlace(state, wish);
            wishReward.text = wish.IsFulfilled ? $"Na stałe {UiWishText.RerollsText(state.Config)} dziennie" : $"Nagroda: {UiWishText.Reward(state.Config)}";
        }
    }
}
