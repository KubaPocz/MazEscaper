using System.Collections.Generic;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: plac budowy w osadzie: przerywany obrys tam, gdzie stanie budowane ulepszenie, a bez budowy na wolnym miejscu,
    /// w którym wybiera się następne. Gotowy budynek pokazuje SettlementUpgradesModelsView.
    /// Zmienia: tylko położenie placu i widoczność materiałów. Używane przez: GameController (lista widoków).
    /// </summary>
    public class ConstructionPlotView : GameView
    {
        [SerializeField] private Transform freeSpot;
        [SerializeField] private List<ConstructionSite> sites = new List<ConstructionSite>();
        // Drewno i kamień na placu: tylko w czasie budowy.
        [SerializeField] private GameObject materials;
        [Tooltip("Obrys placu; pod menu głównym go nie ma.")]
        [SerializeField] private GameObject outline;
        [SerializeField] private MainMenuView menu;

        public override void Render(GameState state)
        {
            SettlementUpgradeDefinition upgrade = SettlementUpgradeRules.InProgress(state);
            transform.position = upgrade == null ? freeSpot.position : SiteOf(upgrade.Id).position;
            materials.SetActive(upgrade != null);
            outline.SetActive(!menu.IsOpen);
        }

        private Transform SiteOf(string upgradeId)
        {
            foreach (ConstructionSite site in sites)
            {
                if (site.UpgradeId == upgradeId)
                    return site.Point;
            }
            return freeSpot;
        }
    }
}
