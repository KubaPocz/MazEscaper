using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno osadnika (GDD 5.7, 5.10): cechy, pragnienie, stres, statusy i historia. Otwiera je kliknięcie osoby na liście osadników albo w tabeli przydziału.
    /// Zmienia: tylko własne UI.
    /// </summary>
    public class SettlerView : GameView
    {
        private const int HistoryLines = 7;

        [SerializeField] private WindowView window;
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text traitsText;
        [SerializeField] private GameObject wishCard;
        [SerializeField] private TMP_Text wishTitle;
        [SerializeField] private TMP_Text wishText;
        [SerializeField] private TMP_Text wishReward;
        [SerializeField] private TMP_Text stressText;
        [SerializeField] private RectTransform stressFill;
        [SerializeField] private TMP_Text statusesText;
        [SerializeField] private TMP_Text historyText;

        private GameState state;
        private int residentId;

        public override void Render(GameState gameState)
        {
            state = gameState;
            if (window.IsOpen)
                Refresh();
        }

        public void Open(int id)
        {
            residentId = id;
            Refresh();
            window.Open();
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
            stressText.text = UiSettlerText.Stress(state.Config, resident);
            stressFill.anchorMax = new Vector2((float)resident.Stress / state.Config.MaxStress, 1f);
            statusesText.text = UiSettlerText.Statuses(state, resident);
            historyText.text = UiSettlerText.History(state, resident, HistoryLines);
        }

        private void ShowWish(ResidentWish wish)
        {
            wishCard.SetActive(wish != null);
            if (wish == null)
                return;
            wishTitle.text = $"{WishWords.Name(wish)} <size=80%>{UiWishText.Progress(wish)}</size>";
            wishText.text = UiWishText.DescriptionWithPlace(state, wish);
            wishReward.text = wish.IsFulfilled ? $"Na stale {UiWishText.RerollsText(state.Config)} dziennie" : $"Nagroda: {UiWishText.Reward(state.Config)}";
        }
    }
}
