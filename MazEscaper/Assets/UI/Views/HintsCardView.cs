using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: wskazówki po lewej stronie mapy o celu wybranym w zakładce (Komora albo Wyjście): co wiadomo i które strefy pasują
    /// (te same podświetla mapa). Zmienia: tylko własne UI. Używane przez: LabyrinthMapWindow, LabyrinthSearchView.
    /// </summary>
    public class HintsCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;

        public void Show(GameState state, SectorLocation goal)
        {
            text.text = UiClueText.About(state, goal);
            gameObject.SetActive(text.text.Length > 0);
        }
    }
}
