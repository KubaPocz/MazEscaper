using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedna osoba na panelu wyprawy w toku: zdjęcie, imię, stres i to, co niesie. W drodze stres to pasek,
    /// a na noclegu zmiana z tej nocy i ikonki statusów. Zmienia: tylko własne UI. Używane przez: ExpeditionRoadView.
    /// </summary>
    public class RoadMemberView : MonoBehaviour
    {
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private GameObject stressBlock;
        [SerializeField] private StressBarView stressBar;
        [SerializeField] private TMP_Text nightText;
        [SerializeField] private RectTransform itemsContainer;
        [SerializeField] private Image itemPrefab;
        [SerializeField] private TooltipTrigger tooltip;

        private ViewPool<Image> items;

        public void Show(GameState state, Resident resident, IReadOnlyList<EquipmentItem> carried, bool camping)
        {
            portrait.Show(UiPortraits.Of(state, resident.Id));
            nameText.text = resident.Name;
            tooltip.Text = UiTooltips.Resident(state, resident);
            stressBlock.SetActive(!camping);
            stressBar.Show((float)resident.Stress / state.Config.MaxStress, SettlerRowBuilder.StressMarks(state.Config));
            nightText.gameObject.SetActive(camping);
            nightText.text = $"{UiText.StressIcon} {UiExpeditionRoad.NightStress(state, resident)}  {SettlerRowBuilder.StatusIcons(resident)}";
            items ??= new ViewPool<Image>(itemPrefab, itemsContainer);
            items.Show(carried, (icon, item) => icon.sprite = UiItemIcons.Get(item.Definition.Id));
            // Pusty pojemnik ViewPool chowa, a paski stresu mają stać jeden pod drugim.
            itemsContainer.gameObject.SetActive(true);
        }
    }
}
