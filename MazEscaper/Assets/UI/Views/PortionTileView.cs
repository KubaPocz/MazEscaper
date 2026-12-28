using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jeden kafelek wyboru porcji jedzenia: ile żywności zje osada, a z klawiszem szczegółów także nazwa i co ze stresem.
    /// Zmienia: tylko własne UI; wybór zgłasza zdarzeniem. Używane przez: PortionBarView.
    /// </summary>
    public class PortionTileView : MonoBehaviour
    {
        [SerializeField] private FoodPortion portion;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text amount;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text details;
        [SerializeField] private Button button;

        public event Action<FoodPortion> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(portion));
        }

        public void Render(GameState state)
        {
            bool selected = PortionRules.On(state) == portion;
            bool affordable = portion != FoodPortion.Lavish || PortionRules.IsAffordable(state, portion);
            title.text = UiEveningReportText.PortionName(portion);
            amount.text = $"<b>{ConsumptionRules.FoodNeeded(state, portion)}</b>";
            title.color = amount.color = icon.color = affordable ? UiColors.Text : UiColors.Muted;
            details.text = UiPortionText.Details(state, portion);
            button.interactable = PortionRules.CanChoose(state, portion);
            UiSkin.PaintOutlined(border, fill, selected ? UiColors.Primary : UiColors.ControlBorder,
                selected ? UiColors.SelectedFill : UiColors.Row, UiSkin.RowScale);
        }
    }
}
