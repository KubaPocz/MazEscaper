using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: układa treść okna Magazyn: cztery surowce, przedmioty na wyprawę, leki i co już można zrobić z części.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: StorageView.
    /// </summary>
    public static class StorageBuilder
    {
        private static readonly ResourceType[] Stocked = { ResourceType.Food, ResourceType.Water, ResourceType.Wood, ResourceType.Stone };

        public static List<StockCard> Stocks(GameState state)
        {
            var cards = new List<StockCard>();
            foreach (ResourceType resource in Stocked)
            {
                ResourceEntry entry = ResourceEntry.Build(state, resource);
                ResourceStore store = state.Storehouse.Get(resource);
                cards.Add(new StockCard
                {
                    Entry = entry, Name = UiText.ResourceName(resource), Capacity = $"/ {store.Capacity}",
                    Filled = store.Capacity > 0 ? (float)store.CurrentAmount / store.Capacity : 0f,
                    Note = Note(state, resource)
                });
            }
            return cards;
        }

        // Na ile dni starczy, gdy to niewiele; inaczej ile osada zużywa. Materiały nie mają stałego zużycia.
        private static string Note(GameState state, ResourceType resource)
        {
            ResourceForecast forecast = UiTooltips.Forecast(state, resource);
            if (forecast == null)
                return "";
            if (forecast.Level != ForecastLevel.Green && forecast.DaysToEmpty.HasValue)
                return UiText.Colored(forecast.Level == ForecastLevel.Red ? UiColors.DangerHex : UiColors.WarningHex,
                    forecast.DaysToEmpty == 1 ? "Starczy na 1 dzień" : $"Starczy na {forecast.DaysToEmpty} dni");
            return resource == ResourceType.Food ? $"Osada je {ConsumptionRules.NeededFood(state)} dziennie" : $"Osada pije {ConsumptionRules.NeededWater(state)} dziennie";
        }

        public static List<DetailRow> Items(GameState state)
        {
            var rows = new List<DetailRow>();
            foreach (EquipmentItem item in state.Equipment.All)
            {
                rows.Add(new DetailRow
                {
                    IconId = item.Definition.Id, Title = UiWorkshopText.ItemName(item), Text = UiWorkshopText.Purpose(state.Content, item.Definition),
                    Side = $"<b>{item.UsesLeft}</b>\n<size={UiStyle.SecondarySize}>{(item.UsesLeft == 1 ? "użycie" : item.UsesLeft < 5 ? "użycia" : "użyć")}</size>"
                });
            }
            return rows;
        }

        // Zielona linijka pod częściami; bez niczego do zrobienia mówi, skąd brać części.
        public static string WorkshopNote(GameState state)
        {
            List<string> names = WorkshopCatalog.Ready(state).ConvertAll(entry => state.Content.FindEquipment(entry.Id).Name);
            return names.Count > 0 ? UiText.Colored(UiColors.PositiveStatusHex, $"{UiText.Listed(names)} do zrobienia")
                : UiText.Colored(UiColors.MutedHex, "Części przynoszą wyprawy");
        }

        public static DetailRow Medicine(GameState state)
        {
            return new DetailRow
            {
                IconId = ResourceEntry.Icon(ResourceType.Medicine), Title = $"Leki: {state.Storehouse.Get(ResourceType.Medicine).CurrentAmount}",
                Text = "Z opieką ciężka rana goi się dzień szybciej."
            };
        }
    }

    /// <summary>Rola: karta jednego surowca w Magazynie. Tylko dane. Używane przez: StockCardView.</summary>
    public class StockCard
    {
        public ResourceEntry Entry { get; set; }
        public string Name { get; set; }
        public string Capacity { get; set; }
        /// <summary>Zapełnienie magazynu od 0 do 1.</summary>
        public float Filled { get; set; }
        public string Note { get; set; }
    }
}
