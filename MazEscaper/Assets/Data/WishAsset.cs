using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: pragnienie osadnika do edycji w Inspectorze. ToDefinition daje WishDefinition dla Core.
    /// Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Wish", menuName = "MazEscaper/Wish")]
    public class WishAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [Tooltip("{landmark} = nazwa wylosowanego punktu orientacyjnego.")]
        [TextArea] [SerializeField] private string description = "";
        [SerializeField] private WishKind kind;
        [Tooltip("Ile razy ma sie to stac.")]
        [SerializeField] private int count = 1;

        public string Id => id;

        public WishDefinition ToDefinition()
        {
            return new WishDefinition(id, displayName, description, kind, count);
        }
    }
}
