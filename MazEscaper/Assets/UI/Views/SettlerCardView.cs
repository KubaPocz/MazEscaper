using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: karta osadnika na ekranie startu: miejsce na zdjęcie (na razie inicjał), imię, cechy i pragnienie.
    /// Zmienia: tylko własne UI. Używane przez: StartScreenView.
    /// </summary>
    public class SettlerCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text traitsText;
        [SerializeField] private GameObject wishBlock;
        [SerializeField] private TMP_Text wishName;
        [SerializeField] private TMP_Text wishText;

        public void Show(Resident resident)
        {
            initialText.text = resident.Name.Substring(0, 1);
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
