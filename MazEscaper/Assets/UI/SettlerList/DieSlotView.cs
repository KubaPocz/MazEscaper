using System;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: miejsce na jedną kość w wierszu osadnika. Wolna kość leży w nim, a po położonej zostaje ikona miejsca,
    /// na którym leży; kliknięcie ikony zabiera kość z powrotem.
    /// Zmienia: tylko własne UI; chęć zabrania kości zgłasza zdarzeniem. Używane przez: SettlerRowView.
    /// </summary>
    public class DieSlotView : MonoBehaviour
    {
        [SerializeField] private DieView die;
        [SerializeField] private Button placedButton;
        [SerializeField] private Image placedIcon;
        [SerializeField] private TooltipTrigger placedTooltip;

        private int dieIndex;

        public DieView Die => die;

        public event Action<int> TakeBackRequested;

        private void Awake()
        {
            placedButton.onClick.AddListener(() => TakeBackRequested?.Invoke(dieIndex));
        }

        public void Show(int residentId, SettlerDie content)
        {
            dieIndex = content.Index;
            die.gameObject.SetActive(!content.IsPlaced);
            placedButton.gameObject.SetActive(content.IsPlaced);
            if (!content.IsPlaced)
            {
                die.Bind(residentId, content.Index, content.Value, content.Delta, content.CanReroll, content.Wasted);
                return;
            }
            placedIcon.sprite = UiItemIcons.Get(content.PlaceIconId);
            placedButton.interactable = content.CanTakeBack;
            placedTooltip.Text = content.CanTakeBack
                ? $"<b>{content.PlaceName}</b>: {content.Value}\n{UiText.Colored(UiColors.MutedHex, "Kliknij, zeby zabrac kosc.")}"
                : $"<b>{content.PlaceName}</b>: {content.Value}";
        }
    }
}
