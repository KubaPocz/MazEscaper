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
        // Chowa się miejsce, nie kość: trzymana przez gracza kość musi zostać włączona do końca przeciągania.
        [SerializeField] private GameObject freeBlock;
        [SerializeField] private Button placedButton;
        [SerializeField] private Image placedIcon;
        [SerializeField] private TooltipTrigger placedTooltip;

        private int dieIndex;

        public event Action<int> TakeBackRequested;

        private void Awake()
        {
            placedButton.onClick.AddListener(() => TakeBackRequested?.Invoke(dieIndex));
        }

        public void Show(int residentId, SettlerDie content)
        {
            dieIndex = content.Index;
            freeBlock.SetActive(!content.IsPlaced);
            placedButton.gameObject.SetActive(content.IsPlaced);
            if (!content.IsPlaced)
            {
                die.Bind(residentId, content.Index, content.Value, content.Delta, content.Draggable, content.Wasted);
                return;
            }
            placedIcon.sprite = UiItemIcons.Get(content.PlaceIconId);
            placedButton.interactable = content.CanTakeBack;
            placedTooltip.Text = content.CanTakeBack
                ? $"<b>{content.PlaceName}</b>: {content.Value}\n{UiText.Colored(UiColors.MutedHex, "Kliknij, żeby zabrać kość.")}"
                : $"<b>{content.PlaceName}</b>: {content.Value}";
        }
    }
}
