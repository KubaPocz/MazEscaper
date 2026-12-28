using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: zielone kółko na przycisku Warsztat: ile przedmiotów można dziś zrobić. Znika, gdy nic albo gdy praca jest już zlecona.
    /// Zmienia: tylko własne UI. Używane przez: GameController (lista widoków).
    /// </summary>
    public class WorkshopCountView : GameView
    {
        [SerializeField] private GameObject badge;
        [SerializeField] private TMP_Text count;

        public override void Render(GameState state)
        {
            int ready = WorkshopCatalog.Ready(state).Count;
            badge.SetActive(ready > 0);
            count.text = ready.ToString();
        }
    }
}
