using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: ikony części, przedmiotów i ulepszeń osady (białe sprite'y w Resources/ItemIcons, nazwa pliku = id z treści gry).
    /// Nowa część albo przedmiot: dodaj plik o nazwie id; pilnuje tego test. Zmienia: nic poza własną pamięcią wczytanych ikon.
    /// Używane przez: WorkshopTileView, PartTokenView, WorkshopDetailsView, SettlementUpgradeRowView.
    /// </summary>
    public static class UiItemIcons
    {
        public const string Schematic = "schematic";
        private const string Folder = "ItemIcons/";

        private static readonly Dictionary<string, Sprite> Loaded = new Dictionary<string, Sprite>();

        public static Sprite Get(string id)
        {
            if (!Loaded.TryGetValue(id, out Sprite sprite) || sprite == null)
                Loaded[id] = sprite = Resources.Load<Sprite>(Folder + id);
            return sprite;
        }
    }
}
