using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: treść gry (cechy, stanowiska, imiona), przekazywana do GameState.
    /// Na razie budowana w kodzie (CreatePrototype). Gdy treści będzie dużo, ta sama struktura
    /// zostanie wypełniana z ScriptableObjectów w Data/, bez zmian w systemach.
    /// </summary>
    public class GameContent
    {
        public IReadOnlyList<TraitDefinition> Traits { get;}
        public IReadOnlyList<PositionDefinition> Positions { get;}
        public IReadOnlyList<string> ResidentNames { get;}

        // Sprawdza treść od razu przy tworzeniu: błąd w assecie (puste pole, powtórzone id)
        // ma wyjść na starcie gry, a nie jako dziwne zachowanie w środku rozgrywki.
        public GameContent(IReadOnlyList<TraitDefinition> traits,
            IReadOnlyList<PositionDefinition> positions,
            IReadOnlyList<string> residentNames)
        {
            Traits = traits ?? throw new ArgumentNullException(nameof(traits));
            Positions = positions ?? throw new ArgumentNullException(nameof(positions));
            ResidentNames = residentNames ?? throw new ArgumentNullException(nameof(residentNames));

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
                new PositionDefinition("farm", "Uprawa", ResourceType.Food, 6),
                new PositionDefinition("well", "Studnia", ResourceType.Water, 6)
            };
            
            var names = new string[]
            {
                "Anna", "Marek", "Ola", "Piotr", "Kasia", "Tomek",
                "Zosia", "Janek", "Ewa", "Bartek", "Magda", "Staszek"
            };
            
            return new GameContent(traits, positions, names);
        }
    }
}