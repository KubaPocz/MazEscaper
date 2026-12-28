using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: tabliczka nad postacią w labiryncie: żeton osoby, który można przeciągnąć na opcję decyzji. Sama tabliczka zostaje
    /// nad postacią, więc żeton ma dokąd wrócić. Zmienia: tylko własne UI. Używane przez: ExpeditionDecisionView.
    /// </summary>
    public class PersonTagView : MonoBehaviour
    {
        [SerializeField] private PersonTokenView person;
        [SerializeField] private TMP_Text traitText;

        public PersonTokenView Person => person;
        public RectTransform Rect => (RectTransform)transform;

        // Cecha pojawia się pod klawiszem szczegółów (DetailsOnly).
        public void ShowTrait(string trait)
        {
            traitText.text = trait;
        }
    }
}
