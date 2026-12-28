using System.Collections.Generic;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: pokazuje w osadzie 3D te ulepszenia, które już stoją (GDD 4.2).
    /// Zmienia: tylko widoczność modeli. Używane przez: GameController (lista widoków).
    /// </summary>
    public class SettlementUpgradesModelsView : GameView
    {
        [SerializeField] private List<UpgradeModel> models = new List<UpgradeModel>();

        public override void Render(GameState state)
        {
            foreach (UpgradeModel model in models)
            {
                bool built = SettlementUpgradeRules.IsBuilt(state, model.UpgradeId);
                model.Built.SetActive(built);
                if (model.Replaced != null)
                    model.Replaced.SetActive(!built);
            }
        }
    }
}
