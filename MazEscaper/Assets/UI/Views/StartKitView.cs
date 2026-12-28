using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: karta kompletu części na ekranie startu: jaki przedmiot z niego powstanie, co daje i z czego się składa.
    /// Zmienia: tylko własne UI. Używane przez: StartScreenView.
    /// </summary>
    public class StartKitView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text effectText;
        [Tooltip("Ikony i nazwy obu części z przepisu, po kolei.")]
        [SerializeField] private Image[] partIcons;
        [SerializeField] private TMP_Text[] partNames;
        [SerializeField] private TMP_Text costText;

        private string equipmentId;

        public event Action<string> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(equipmentId));
        }

        public void Show(GameContent content, EquipmentDefinition item, bool selected)
        {
            equipmentId = item.Id;
            icon.sprite = UiItemIcons.Get(item.Id);
            nameText.text = item.Name;
            effectText.text = UiWorkshopText.ItemEffect(content, item);
            for (int i = 0; i < partIcons.Length; i++)
            {
                partIcons[i].sprite = UiItemIcons.Get(item.RecipePartIds[i]);
                partNames[i].text = UiWorkshopText.PartName(content, item.RecipePartIds[i]);
            }
            costText.text = $"+ {UiText.Amount(item.CostAmount, item.CostResource)}";
            border.color = selected ? UiColors.ToggleOn : UiColors.ToggleOff;
            fill.color = selected ? UiColors.SelectedFill : UiColors.Row;
        }
    }
}
