using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: karta osadnika na ekranie startu: zdjęcie, imię, cechy i pragnienie.
    /// Zmienia: tylko własne UI. Używane przez: StartScreenView.
    /// </summary>
    public class SettlerCardView : MonoBehaviour
    {
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text traitsText;
        [SerializeField] private GameObject wishBlock;
        [SerializeField] private TMP_Text wishName;
        [SerializeField] private TMP_Text wishText;

        public void Show(GameState state, Resident resident)
        {
            portrait.Show(UiPortraits.Of(state, resident.Id));
            nameText.text = resident.Name;
            var names = new System.Collections.Generic.List<string>();
            foreach (TraitDefinition trait in resident.Traits)
                names.Add(trait.Name);
            traitsText.text = string.Join("\n", names);
            wishBlock.SetActive(resident.Wish != null);
            if (resident.Wish == null)
                return;
            wishName.text = WishWords.Name(resident.Wish);
            wishText.text = WishWords.Description(resident.Wish);
        }
    }
}
