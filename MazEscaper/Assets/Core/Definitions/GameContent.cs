using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: treść gry (cechy, stanowiska, statusy, imiona), przekazywana do GameState.
    /// W grze budowana z assetu (Data/GameContentAsset), w testach z CreatePrototype.
    /// Statusy, których szukają systemy (np. Głód), mają stałe id w StatusIds.
    /// </summary>
    public class GameContent
    {
        public IReadOnlyList<TraitDefinition> Traits { get;}
        public IReadOnlyList<PositionDefinition> Positions { get;}
        public IReadOnlyList<string> ResidentNames { get;}
        public IReadOnlyList<StatusDefinition> Statuses { get; }

        // Sprawdza treść od razu przy tworzeniu: błąd w assecie (puste pole, powtórzone id)
        // ma wyjść na starcie gry, a nie jako dziwne zachowanie w środku rozgrywki.
        public GameContent(IReadOnlyList<TraitDefinition> traits,
            IReadOnlyList<PositionDefinition> positions,
            IReadOnlyList<string> residentNames,
            IReadOnlyList<StatusDefinition> statuses = null)
        {
            Traits = traits ?? throw new ArgumentNullException(nameof(traits));
            Positions = positions ?? throw new ArgumentNullException(nameof(positions));
            ResidentNames = residentNames ?? throw new ArgumentNullException(nameof(residentNames));
            Statuses = statuses ?? new StatusDefinition[0];

            var traitIds = new HashSet<string>();
            foreach (TraitDefinition trait in traits)
            {
                if (trait == null)
                    throw new ArgumentException("Pusta cecha w treści gry.", nameof(traits));
                RequireUniqueId(traitIds, trait.Id, "cechy");
            }

            var positionIds = new HashSet<string>();
            foreach (PositionDefinition position in positions)
            {
                if (position == null)
                    throw new ArgumentException("Puste stanowisko w treści gry.", nameof(positions));
                RequireUniqueId(positionIds, position.Id, "stanowiska");
                if (position.Id == AssignmentPlan.RestId)
                    throw new ArgumentException($"Id stanowiska '{position.Id}' jest zarezerwowane dla odpoczynku.");
            }

            var statusIds = new HashSet<string>();
            foreach (StatusDefinition status in Statuses)
            {
                if (status == null)
                    throw new ArgumentException("Pusty status w treści gry.", nameof(statuses));
                RequireUniqueId(statusIds, status.Id, "statusu");
            }

            // Odwołania między stanowiskami i statusami muszą trafiać w istniejące id.
            foreach (PositionDefinition position in positions)
            {
                if (position.RiskStatusId != null && !statusIds.Contains(position.RiskStatusId))
                    throw new ArgumentException($"Stanowisko '{position.Id}' ma nieznany status ryzyka '{position.RiskStatusId}'.");
            }
            foreach (StatusDefinition status in Statuses)
            {
                foreach (string blocked in status.BlockedPositionIds)
                {
                    if (!positionIds.Contains(blocked))
                        throw new ArgumentException($"Status '{status.Id}' blokuje nieznane stanowisko '{blocked}'.");
                }
            }

            foreach (string name in residentNames)
            {
                if (string.IsNullOrWhiteSpace(name))
                    throw new ArgumentException("Puste imię w treści gry.", nameof(residentNames));
            }
        }

        private static void RequireUniqueId(HashSet<string> ids, string id, string kind)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException($"Puste id {kind}.");
            if (!ids.Add(id))
                throw new ArgumentException($"Powtórzone id {kind}: '{id}'.");
        }

        public PositionDefinition FindPosition(string id)
        {
            foreach (PositionDefinition pos in Positions)
            {
                if(pos.Id == id)
                    return pos;
            }
            return null;
        }

        public TraitDefinition FindTrait(string id)
        {
            foreach (TraitDefinition trait in Traits)
            {
                if (trait.Id == id)
                    return trait;
            }
            return null;
        }

        // null, gdy treść nie ma takiego statusu (systemy wtedy go nie nadają).
        public StatusDefinition FindStatus(string id)
        {
            foreach (StatusDefinition status in Statuses)
            {
                if (status.Id == id)
                    return status;
            }
            return null;
        }

        public static GameContent CreatePrototype()
        {
            var traits = new TraitDefinition[]
            {
                new TraitDefinition("farmer", "Rolnik", TraitDomain.Production, foodProductionPercent: 25),
                new TraitDefinition("waterbearer", "Wodonosz", TraitDomain.Production, waterProductionPercent: 25),
                new TraitDefinition("handyman", "Majsterkowicz", TraitDomain.Construction),
                new TraitDefinition("frugal", "Skromny", TraitDomain.Survival, consumptionPercent: -25),
                new TraitDefinition("tough", "Twardziel", TraitDomain.Survival),
                new TraitDefinition("tracker", "Tropiciel", TraitDomain.Survival)
            };
            
            var positions = new PositionDefinition[]
            {
                new PositionDefinition("farm", "Uprawa", ResourceType.Food, 6, riskStatusId: "burn"),
                new PositionDefinition("well", "Studnia", ResourceType.Water, 6)
            };
            
            var names = new string[]
            {
                "Anna", "Marek", "Ola", "Piotr", "Kasia", "Tomek",
                "Zosia", "Janek", "Ewa", "Bartek", "Magda", "Staszek"
            };
            
            // GDD 5.8. Głód i Pragnienie: bez czasu trwania (znikają po posiłku), bez okresu ochronnego.
            var statuses = new StatusDefinition[]
            {
                new StatusDefinition(StatusIds.Hunger, "Glod", true, apPenalty: 1, durationDays: null, grantsProtection: false),
                new StatusDefinition(StatusIds.Thirst, "Pragnienie", true, apPenalty: 1, durationDays: null, grantsProtection: false),
                // Ryzyko uprawy (praca przy ogniu): 1-2 dni bez uprawy.
                new StatusDefinition("burn", "Oparzenie", true, durationDays: 1, durationMaxDays: 2, blockedPositionIds: new[] { "farm" }),
                new StatusDefinition(StatusIds.Fatigue, "Zmeczenie", true, apPenalty: 1, restDaysToRemove: 1),
                new StatusDefinition(StatusIds.Exhaustion, "Wyczerpanie", true, restDaysToRemove: 2, blocksAllWork: true),
                new StatusDefinition(StatusIds.Rested, "Wypoczety", false, durationDays: 1, negativeChancePercent: -50),
                new StatusDefinition(StatusIds.Skill, "Wprawa", false, durationDays: 1, productionBonusPercent: 25)
            };

            return new GameContent(traits, positions, names, statuses);
        }
    }
}