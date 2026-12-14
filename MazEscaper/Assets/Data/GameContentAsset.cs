using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: cała treść gry w jednym assecie (listy cech, stanowisk, imion).
    /// ToContent buduje czysty GameContent; jego konstruktor sprawdza puste pola i powtórzone id.
    /// Używane przez: GameController.
    /// </summary>
    [CreateAssetMenu(fileName = "GameContent", menuName = "MazEscaper/Game Content")]
    public class GameContentAsset : ScriptableObject
    {
        [SerializeField] private List<TraitAsset> traits = new List<TraitAsset>();
        [SerializeField] private List<PositionAsset> positions = new List<PositionAsset>();
        [SerializeField] private List<string> residentNames = new List<string>();

        public GameContent ToContent()
        {
            var traitDefinitions = new List<TraitDefinition>();
            foreach (TraitAsset trait in traits)
                traitDefinitions.Add(trait != null ? trait.ToDefinition() : null);

            var positionDefinitions = new List<PositionDefinition>();
            foreach (PositionAsset position in positions)
                positionDefinitions.Add(position != null ? position.ToDefinition() : null);

            return new GameContent(traitDefinitions, positionDefinitions, new List<string>(residentNames));
        }
    }
}
