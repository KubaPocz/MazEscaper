using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: surowce na górnym pasku. Kliknięcie otwiera Magazyn (WindowToggleButton na tym samym obiekcie), a podpowiedź mówi, na ile dni starczy.
    /// Zmienia: tylko własne UI. Używane przez: GameController (lista widoków).
    /// </summary>
    public class ResourceBoxView : GameView
    {
        [SerializeField] private ResourceEntryView entryPrefab;
        [SerializeField] private RectTransform container;
        [SerializeField] private TooltipTrigger tooltip;

        private ViewPool<ResourceEntryView> entries;

        public override void Render(GameState state)
        {
            entries ??= new ViewPool<ResourceEntryView>(entryPrefab, container);
            entries.Show(ResourceEntry.All(state), (view, entry) => view.Show(entry));
            tooltip.Text = UiTooltips.ResourceDetails(state);
        }
    }
}
