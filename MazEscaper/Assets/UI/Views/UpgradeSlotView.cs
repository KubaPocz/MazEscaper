using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedno miejsce na ulepszenie w oknie Warsztatu: puste przyjmuje część (PartDropZone), zajęte pokazuje jej działanie,
    /// a kliknięcie ją zdejmuje. Zmienia: tylko własne UI. Używane przez: WorkshopDetailsView.
    /// </summary>
    public class UpgradeSlotView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button button;
        [SerializeField] private PartDropZone dropZone;

        private int index;
        private bool filled;

        public event Action<PartTokenView> PartDropped;
        public event Action<int> RemoveClicked;

        private void Awake()
        {
            button.onClick.AddListener(OnClicked);
            dropZone.Dropped += OnDropped;
        }

        private void OnDestroy()
        {
            dropZone.Dropped -= OnDropped;
        }

        public void Show(int slotIndex, string text, bool isFilled)
        {
            index = slotIndex;
            filled = isFilled;
            label.text = text;
            button.interactable = isFilled;
            Paint(isFilled ? UiColors.Bonus : UiColors.ControlBorder, UiColors.Row);
        }

        // Podgląd przy przeciąganiu pasującej części: wolne miejsce świeci na niebiesko.
        public void ShowDropTarget()
        {
            if (!filled)
                Paint(UiColors.Primary, UiColors.SelectedFill);
        }

        private void Paint(Color border, Color inside)
        {
            UiSkin.PaintOutlined(background, fill, border, inside, UiSkin.RowScale);
        }

        private void OnClicked()
        {
            if (filled)
                RemoveClicked?.Invoke(index);
        }

        private void OnDropped(PartTokenView part)
        {
            PartDropped?.Invoke(part);
        }
    }
}
