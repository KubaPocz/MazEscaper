using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: jeden surowiec na górnym pasku: ile jest teraz i ile będzie jutro przy dzisiejszym planie.
    /// Tylko dane; składa je Build. Używane przez: ResourceBoxView, StorageBuilder.
    /// </summary>
    public class ResourceEntry
    {
        // Kolejność na pasku.
        public static readonly IReadOnlyList<ResourceType> Order = new[]
        {
            ResourceType.Food, ResourceType.Water, ResourceType.Wood, ResourceType.Stone, ResourceType.Medicine, ResourceType.Parts
        };

        public ResourceType Resource { get; private set; }
        public string IconId { get; private set; }
        /// <summary>Kolor mówi, na jak długo starczy.</summary>
        public string Amount { get; private set; }
        /// <summary>Null: surowca nic nie zużywa ani nie przybywa go z dnia na dzień (leki, części).</summary>
        public int? Tomorrow { get; private set; }

        public static List<ResourceEntry> All(GameState state)
        {
            var entries = new List<ResourceEntry>();
            foreach (ResourceType resource in Order)
                entries.Add(Build(state, resource));
            return entries;
        }

        public static ResourceEntry Build(GameState state, ResourceType resource)
        {
            return new ResourceEntry
            {
                Resource = resource,
                IconId = Icon(resource),
                Amount = resource == ResourceType.Parts ? $"<b>{state.Parts.Total}</b>" : UiTooltips.StockAmount(state, resource),
                Tomorrow = TomorrowOf(state, resource)
            };
        }

        public static string Icon(ResourceType resource)
        {
            return resource.ToString().ToLowerInvariant();
        }

        private static int? TomorrowOf(GameState state, ResourceType resource)
        {
            if (UiTooltips.Forecast(state, resource) is ResourceForecast forecast)
                return forecast.TomorrowAmount;
            if (resource != ResourceType.Wood && resource != ResourceType.Stone)
                return null;
            ResourceStore store = state.Storehouse.Get(resource);
            return System.Math.Min(store.Capacity, store.CurrentAmount + ResourceForecastSystem.MaterialBalance(state, resource));
        }
    }
}
