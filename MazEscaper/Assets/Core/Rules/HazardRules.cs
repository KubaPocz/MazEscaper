using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: zagrożenia sektora, które gracz zna przed wymarszem: zdarzenia, które na pewno spotkają ekipę.
    /// Dzięki nim najlepszy skład zależy od celu, a nie jest zawsze ten sam.
    /// Zagrożeniem może być każde zdarzenie losowe bez warunku misji (Pułapka, Dzikie stworzenie...).
    /// Zmienia: nic. Używane przez: HazardSystem, ExpeditionEventSystem, widoki, bot.
    /// </summary>
    public static class HazardRules
    {
        public static bool IsHazard(ExpeditionEventDefinition definition)
        {
            return definition.Kind == ExpeditionEventKind.Random && definition.Condition == ExpeditionEventCondition.Any;
        }

        public static int Count(GameConfig config, Sector sector)
        {
            int count = CountFor(config, sector.Threat) + (sector.IsLarge ? config.LargeSectorExtraHazards : 0);
            return System.Math.Min(count, config.MaxHazardsPerSector);
        }

        private static int CountFor(GameConfig config, ThreatLevel threat)
        {
            switch (threat)
            {
                case ThreatLevel.Low: return config.HazardsLowThreat;
                case ThreatLevel.Medium: return config.HazardsMediumThreat;
                default: return config.HazardsHighThreat;
            }
        }

        public static List<ExpeditionEventDefinition> Of(GameContent content, Sector sector)
        {
            var hazards = new List<ExpeditionEventDefinition>();
            foreach (string id in sector.HazardIds)
            {
                ExpeditionEventDefinition definition = content.FindExpeditionEvent(id);
                if (definition != null)
                    hazards.Add(definition);
            }
            return hazards;
        }

        // Cechy, z którymi ktoś poradzi sobie ze zdarzeniem bez stresu albo lepiej niż inni.
        public static List<string> ExpertTraitIds(ExpeditionEventDefinition definition)
        {
            var ids = new List<string>();
            foreach (ExpeditionOptionDefinition option in definition.Options)
            {
                if (option.NeedsMember && option.TraitId != null && !ids.Contains(option.TraitId))
                    ids.Add(option.TraitId);
            }
            return ids;
        }
    }
}
