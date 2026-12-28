using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: kartka z dziennika poprzedniej osady do edycji w Inspectorze. ToDefinition daje DiaryPageDefinition dla Core.
    /// Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "DiaryPage", menuName = "MazEscaper/Diary Page")]
    public class DiaryPageAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [Tooltip("Przy tym punkcie orientacyjnym leży kartka.")]
        [SerializeField] private Landmark landmark;
        [Tooltip("Dzień poprzedniej osady, z którego pochodzi wpis.")]
        [SerializeField] private int writtenDay = 1;
        [Tooltip("Każdy akapit w osobnej linii. {clue} = wskazówka z tej gry.")]
        [TextArea(6, 14)] [SerializeField] private string text = "";
        [SerializeField] private string author = "";

        public string Id => id;

        public DiaryPageDefinition ToDefinition()
        {
            return new DiaryPageDefinition(landmark, writtenDay, text, author);
        }
    }
}
