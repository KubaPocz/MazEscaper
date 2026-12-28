using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: składnik przepisu w oknie Warsztatu: zielona ramka, gdy osada go ma, żółta przerywana, gdy brakuje.
    /// Przy naprawie klika się część, która na nią pójdzie (wybrana jest niebieska). Zmienia: tylko własne UI. Używane przez: WorkshopDetailsView.
    /// </summary>
    public class RecipeBoxView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text noteText;
        [SerializeField] private TMP_Text separator;
        [SerializeField] private Sprite dashedSprite;

        private string partId;

        public event Action<string> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(partId));
        }

        public void Show(RecipeBox box)
        {
            partId = box.PartId;
            separator.gameObject.SetActive(box.Separator.Length > 0);
            separator.text = box.Separator;
            icon.sprite = UiItemIcons.Get(box.IconId);
            icon.color = box.Owned ? UiColors.Text : UiColors.IconDimmed;
            nameText.text = box.Name;
            noteText.text = box.Note;
            Color state = box.Owned ? UiColors.Good : UiColors.Warning;
            noteText.color = state;
            if (box.Owned)
            {
                UiSkin.PaintFlat(border, box.Selected ? UiColors.ToggleOn : state, UiSkin.RowScale);
            }
            else
            {
                border.sprite = dashedSprite;
                border.type = Image.Type.Simple;
                border.color = state;
            }
            fill.gameObject.SetActive(box.Owned);
            fill.color = box.Selected ? UiColors.SelectedFill : UiColors.Row;
            button.interactable = box.Owned && box.PartId.Length > 0;
        }
    }
}
