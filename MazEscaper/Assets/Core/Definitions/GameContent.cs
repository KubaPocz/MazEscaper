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
        public IReadOnlyList<ActionDefinition> Actions { get; }
        public IReadOnlyList<SettlementEventDefinition> Events { get; }
        public IReadOnlyList<ExpeditionEventDefinition> ExpeditionEvents { get; }
        public IReadOnlyList<EquipmentDefinition> Equipment { get; }
        public IReadOnlyList<PartDefinition> Parts { get; }
        public IReadOnlyList<SettlementUpgradeDefinition> SettlementUpgrades { get; }
        public IReadOnlyList<StartingSituationDefinition> Situations { get; }
        public IReadOnlyList<WishDefinition> Wishes { get; }
        public IReadOnlyList<DiaryPageDefinition> Pages { get; }

        // Sprawdza treść od razu przy tworzeniu: błąd w assecie (puste pole, powtórzone id)
        // ma wyjść na starcie gry, a nie jako dziwne zachowanie w środku rozgrywki.
        public GameContent(IReadOnlyList<TraitDefinition> traits,
            IReadOnlyList<PositionDefinition> positions,
            IReadOnlyList<string> residentNames,
            IReadOnlyList<StatusDefinition> statuses = null,
            IReadOnlyList<ActionDefinition> actions = null,
            IReadOnlyList<SettlementEventDefinition> events = null,
            IReadOnlyList<ExpeditionEventDefinition> expeditionEvents = null,
            IReadOnlyList<EquipmentDefinition> equipment = null,
            IReadOnlyList<PartDefinition> parts = null,
            IReadOnlyList<SettlementUpgradeDefinition> settlementUpgrades = null,
            IReadOnlyList<StartingSituationDefinition> situations = null,
            IReadOnlyList<WishDefinition> wishes = null,
            IReadOnlyList<DiaryPageDefinition> pages = null)
        {
            Traits = traits ?? throw new ArgumentNullException(nameof(traits));
            Positions = positions ?? throw new ArgumentNullException(nameof(positions));
            ResidentNames = residentNames ?? throw new ArgumentNullException(nameof(residentNames));
            Statuses = statuses ?? new StatusDefinition[0];
            Actions = actions ?? new ActionDefinition[0];
            Events = events ?? new SettlementEventDefinition[0];
            ExpeditionEvents = expeditionEvents ?? new ExpeditionEventDefinition[0];
            Equipment = equipment ?? new EquipmentDefinition[0];
            Parts = parts ?? new PartDefinition[0];
            SettlementUpgrades = settlementUpgrades ?? new SettlementUpgradeDefinition[0];
            Situations = situations ?? new StartingSituationDefinition[0];
            Wishes = wishes ?? new WishDefinition[0];
            Pages = pages ?? new DiaryPageDefinition[0];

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
                RequireReference(statusIds, status.LeadsToStatusId, status.Id, "status (przejście)");
                RequireReference(statusIds, status.CausesStatusId, status.Id, "status (wywołany)");
                RequireReference(statusIds, status.FamilyId, status.Id, "rodzinę statusu");
                StatusDefinition head = FindStatus(status.FamilyId);
                if (head != null && (head.FamilyId != head.Id || head.IsNegative != status.IsNegative))
                    throw new ArgumentException($"Status '{status.Id}': rodzina '{status.FamilyId}' musi być statusem stopnia 1 tego samego rodzaju.");
                foreach (string blocked in status.BlockedPositionIds)
                {
                    if (!positionIds.Contains(blocked))
                        throw new ArgumentException($"Status '{status.Id}' blokuje nieznane stanowisko '{blocked}'.");
                }
            }

            var settlementUpgradeIds = new HashSet<string>();
            foreach (SettlementUpgradeDefinition upgrade in SettlementUpgrades)
            {
                if (upgrade == null)
                    throw new ArgumentException("Puste ulepszenie osady w treści gry.", nameof(settlementUpgrades));
                RequireUniqueId(settlementUpgradeIds, upgrade.Id, "ulepszenia osady");
                RequireName(upgrade.Id, upgrade.Name);
                RequireReference(positionIds, upgrade.PositionId, upgrade.Id, "stanowisko");
                RequireReference(positionIds, upgrade.UpkeepPositionId, upgrade.Id, "stanowisko");
            }

            // Cele przydziału (stanowiska, czynności, odpoczynek) dzielą jedną przestrzeń id.
            var actionIds = new HashSet<string>();
            foreach (ActionDefinition action in Actions)
            {
                if (action == null)
                    throw new ArgumentException("Pusta czynność w treści gry.", nameof(actions));
                RequireUniqueId(actionIds, action.Id, "czynności");
                RequireName(action.Id, action.Name);
                if (action.Id == AssignmentPlan.RestId || positionIds.Contains(action.Id))
                    throw new ArgumentException($"Id czynności '{action.Id}' jest już zajęte przez odpoczynek albo stanowisko.");
            }

            var eventIds = new HashSet<string>();
            foreach (SettlementEventDefinition settlementEvent in Events)
            {
                if (settlementEvent == null)
                    throw new ArgumentException("Puste wydarzenie w treści gry.", nameof(events));
                RequireUniqueId(eventIds, settlementEvent.Id, "wydarzenia");
                RequireName(settlementEvent.Id, settlementEvent.Name);
                RequireReference(statusIds, settlementEvent.EveningStatusId, settlementEvent.Id, "status wieczorny");
                RequireReference(statusIds, settlementEvent.NightStatusId, settlementEvent.Id, "status nocny");
                RequireReference(actionIds, settlementEvent.CounterActionId, settlementEvent.Id, "czynność przeciwdziałająca");
            }
            var situationIds = new HashSet<string>();
            foreach (StartingSituationDefinition situation in Situations)
            {
                if (situation == null)
                    throw new ArgumentException("Pusta sytuacja startowa w treści gry.", nameof(situations));
                RequireUniqueId(situationIds, situation.Id, "sytuacji startowej");
                RequireName(situation.Id, situation.Name);
                RequireReference(positionIds, situation.PositionId, situation.Id, "stanowisko");
                RequireReference(eventIds, situation.FrequentEventId, situation.Id, "wydarzenie");
                RequireReference(settlementUpgradeIds, situation.CheaperUpgradeId, situation.Id, "ulepszenie osady");
            }
            var wishIds = new HashSet<string>();
            foreach (WishDefinition wish in Wishes)
            {
                if (wish == null)
                    throw new ArgumentException("Puste pragnienie w treści gry.", nameof(wishes));
                RequireUniqueId(wishIds, wish.Id, "pragnienia");
                RequireName(wish.Id, wish.Name);
            }
            var pageLandmarks = new HashSet<Landmark>();
            foreach (DiaryPageDefinition page in Pages)
            {
                if (page == null)
                    throw new ArgumentException("Pusta kartka w treści gry.", nameof(pages));
                if (page.Landmark == Landmark.None || !pageLandmarks.Add(page.Landmark))
                    throw new ArgumentException($"Kartka: punkt orientacyjny '{page.Landmark}' musi być podany i mieć jedną kartkę.");
                if (string.IsNullOrEmpty(page.Text) || !page.Text.Contains(DiaryPageDefinition.CluePlaceholder))
                    throw new ArgumentException($"Kartka '{page.Landmark}': brak miejsca na wskazówkę.");
            }

            foreach (ActionDefinition action in Actions)
                RequireReference(eventIds, action.AvailableDuringEventId, action.Id, "wydarzenie");
            foreach (SettlementUpgradeDefinition upgrade in SettlementUpgrades)
            {
                RequireReference(eventIds, upgrade.SoftenedEventId, upgrade.Id, "wydarzenie");
                foreach (string eventId in upgrade.ImmuneEventIds)
                    RequireReference(eventIds, eventId, upgrade.Id, "wydarzenie");
            }

            var traitIdsForEvents = traitIds;
            var expeditionEventIds = new HashSet<string>();
            var systemKinds = new HashSet<ExpeditionEventKind>();
            foreach (ExpeditionEventDefinition expeditionEvent in ExpeditionEvents)
            {
                if (expeditionEvent == null)
                    throw new ArgumentException("Puste zdarzenie wyprawy w treści gry.", nameof(expeditionEvents));
                RequireUniqueId(expeditionEventIds, expeditionEvent.Id, "zdarzenia wyprawy");
                RequireName(expeditionEvent.Id, expeditionEvent.Name);
                if (expeditionEvent.Kind != ExpeditionEventKind.Random && !systemKinds.Add(expeditionEvent.Kind))
                    throw new ArgumentException($"Drugie zdarzenie systemowe rodzaju {expeditionEvent.Kind}: '{expeditionEvent.Id}'.");
                foreach (ExpeditionOptionDefinition option in expeditionEvent.Options)
                    RequireReference(traitIdsForEvents, option.TraitId, $"{expeditionEvent.Id}/{option.Id}", "cecha");
            }

            var partIds = new HashSet<string>();
            foreach (PartDefinition part in Parts)
            {
                if (part == null)
                    throw new ArgumentException("Pusta część w treści gry.", nameof(parts));
                RequireUniqueId(partIds, part.Id, "części");
                RequireName(part.Id, part.Name);
            }

            var equipmentIds = new HashSet<string>();
            foreach (EquipmentDefinition item in Equipment)
            {
                if (item == null)
                    throw new ArgumentException("Puste wyposażenie w treści gry.", nameof(equipment));
                RequireUniqueId(equipmentIds, item.Id, "wyposażenia");
                RequireName(item.Id, item.Name);
                foreach (string partId in item.RecipePartIds)
                    RequireReference(partIds, partId, item.Id, "składnik przepisu");
                foreach (string partId in item.UpgradePartIds)
                {
                    RequireReference(partIds, partId, item.Id, "ulepszenie");
                    if (item.NeedsPart(partId))
                        throw new ArgumentException($"'{item.Id}': część '{partId}' jest w przepisie, więc nie może być ulepszeniem.");
                }
            }
            foreach (ExpeditionEventDefinition expeditionEvent in ExpeditionEvents)
            {
                foreach (ExpeditionOptionDefinition option in expeditionEvent.Options)
                {
                    foreach (string equipmentId in option.EquipmentIds)
                        RequireReference(equipmentIds, equipmentId, $"{expeditionEvent.Id}/{option.Id}", "przedmiot");
                    RequireReference(partIds, option.UpgradePartId, $"{expeditionEvent.Id}/{option.Id}", "część");
                }
            }

            foreach (string name in residentNames)
            {
                if (string.IsNullOrWhiteSpace(name))
                    throw new ArgumentException("Puste imię w treści gry.", nameof(residentNames));
            }
        }

        private static void RequireName(string id, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException($"'{id}' nie ma nazwy.");
        }

        private static void RequireReference(HashSet<string> ids, string reference, string ownerId, string what)
        {
            if (reference != null && !ids.Contains(reference))
                throw new ArgumentException($"'{ownerId}': nieznany {what} '{reference}'.");
        }

        public ActionDefinition FindAction(string id)
        {
            foreach (ActionDefinition action in Actions)
            {
                if (action.Id == id)
                    return action;
            }
            return null;
        }

        public EquipmentDefinition FindEquipment(string id)
        {
            foreach (EquipmentDefinition item in Equipment)
            {
                if (item.Id == id)
                    return item;
            }
            return null;
        }

        public PartDefinition FindPart(string id)
        {
            foreach (PartDefinition part in Parts)
            {
                if (part.Id == id)
                    return part;
            }
            return null;
        }

        public StartingSituationDefinition FindSituation(string id)
        {
            foreach (StartingSituationDefinition situation in Situations)
            {
                if (situation.Id == id)
                    return situation;
            }
            return null;
        }

        public WishDefinition FindWish(string id)
        {
            foreach (WishDefinition wish in Wishes)
            {
                if (wish.Id == id)
                    return wish;
            }
            return null;
        }

        public DiaryPageDefinition FindPage(Landmark landmark)
        {
            foreach (DiaryPageDefinition page in Pages)
            {
                if (page.Landmark == landmark)
                    return page;
            }
            return null;
        }

        public SettlementUpgradeDefinition FindSettlementUpgrade(string id)
        {
            foreach (SettlementUpgradeDefinition upgrade in SettlementUpgrades)
            {
                if (upgrade.Id == id)
                    return upgrade;
            }
            return null;
        }

        public ExpeditionEventDefinition FindExpeditionEvent(string id)
        {
            foreach (ExpeditionEventDefinition expeditionEvent in ExpeditionEvents)
            {
                if (expeditionEvent.Id == id)
                    return expeditionEvent;
            }
            return null;
        }

        // Zdarzenie systemowe danego rodzaju (Zapada noc, Ranny członek ekipy) albo null.
        public ExpeditionEventDefinition FindSystemEvent(ExpeditionEventKind kind)
        {
            foreach (ExpeditionEventDefinition expeditionEvent in ExpeditionEvents)
            {
                if (expeditionEvent.Kind == kind)
                    return expeditionEvent;
            }
            return null;
        }

        public SettlementEventDefinition FindEvent(string id)
        {
            foreach (SettlementEventDefinition settlementEvent in Events)
            {
                if (settlementEvent.Id == id)
                    return settlementEvent;
            }
            return null;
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
                // Osadowe: co osada traci, gdy ta osoba idzie do labiryntu.
                new TraitDefinition("farmer", "Rolnik", TraitKind.Settlement, foodPipBonus: 1),
                new TraitDefinition("waterbearer", "Wodonosz", TraitKind.Settlement, waterPipBonus: 1),
                new TraitDefinition("handyman", "Majsterkowicz", TraitKind.Settlement, workshopUpgradeSlots: 1),
                new TraitDefinition("caretaker", "Opiekun", TraitKind.Settlement, carePipBonus: 1),
                new TraitDefinition("frugal", "Skromny", TraitKind.Settlement, consumptionReduction: 1),
                // Labiryntowe: z którymi zdarzeniami poradzi sobie bez stresu (opcje zdarzeń).
                new TraitDefinition("tracker", "Tropiciel", TraitKind.Labyrinth),
                new TraitDefinition("tough", "Twardziel", TraitKind.Labyrinth),
                new TraitDefinition("sapper", "Saper", TraitKind.Labyrinth),
                new TraitDefinition("agile", "Zwinny", TraitKind.Labyrinth)
            };
            
            var positions = new PositionDefinition[]
            {
                new PositionDefinition("farm", "Uprawa", ResourceType.Food, 6, riskStatusId: "burn", unitsPerPip: 2,
                    upkeepResource: ResourceType.Wood, upkeepAmount: 2, unitsWithoutUpkeep: 1),
                new PositionDefinition("well", "Studnia", ResourceType.Water, 6, unitsPerPip: 2,
                    upkeepResource: ResourceType.Stone, upkeepAmount: 2, unitsWithoutUpkeep: 1),
                new PositionDefinition("lumber", "Wyrąb", ResourceType.Wood, 6, pairBonus: 4, hasDeposit: true),
                new PositionDefinition("quarry", "Kamieniołom", ResourceType.Stone, 6, highDieMin: 5, highDieBonus: 2, hasDeposit: true)
            };
            
            var names = new string[]
            {
                "Anna", "Marek", "Ola", "Piotr", "Kasia", "Tomek",
                "Zosia", "Janek", "Ewa", "Bartek", "Magda", "Staszek"
            };
            
            // GDD 5.8. Głód i Pragnienie: bez czasu trwania (znikają po posiłku), bez okresu ochronnego.
            var statuses = new StatusDefinition[]
            {
                // GDD 5.8: po 2 dniach głodu status Ranny.
                new StatusDefinition(StatusIds.Hunger, "Głód", true, dicePenalty: 1, durationDays: null, grantsProtection: false,
                    leadsToStatusId: StatusIds.Wounded, leadsAfterDays: 2,
                    description: "Za mało jedzenia wieczorem. Osłabia, a przeciągnięty wyniszcza organizm."),
                // GDD 5.8: Pragnienie, większa szansa na chorobę (25% za wieczór, ROBOCZE).
                new StatusDefinition(StatusIds.Thirst, "Pragnienie", true, dicePenalty: 1, durationDays: null, grantsProtection: false,
                    causesStatusId: "sickness", causesChancePercent: 25,
                    description: "Za mało wody wieczorem. Brudna i skąpa woda sprzyja chorobom."),
                // Ryzyko uprawy (praca przy ogniu): 1-2 dni bez uprawy.
                new StatusDefinition("burn", "Oparzenie", true, durationDays: 1, durationMaxDays: 2, blockedPositionIds: new[] { "farm" },
                    description: "Wypadek przy ogniu na uprawie. Poparzone dłonie muszą odpocząć od pola."),
                // GDD 5.8: Zmęczenie: -1 kość, także w puli ekipy na wyprawie.
                new StatusDefinition(StatusIds.Fatigue, "Zmęczenie", true, dicePenalty: 1, restDaysToRemove: 1,
                    description: "Kilka dni pełnej pracy bez przerwy. Zmęczony popełnia błędy, także w labiryncie."),
                new StatusDefinition(StatusIds.Exhaustion, "Silne zmęczenie", true, restDaysToRemove: 2, blocksAllWork: true,
                    familyId: StatusIds.Fatigue, level: 2,
                    description: "Zmęczenie bez odpoczynku przeszło w wyczerpanie. Osoba nie da rady pracować."),
                new StatusDefinition(StatusIds.Rested, "Wypoczęty", false, durationDays: 1, negativeChancePercent: -50, rerolls: 1,
                    description: "Dzień odpoczynku i pełny posiłek. Nazajutrz mniej wypadków przy pracy."),
                new StatusDefinition(StatusIds.Skill, "Wprawa", false, durationDays: 1, pipBonus: 1,
                    description: "Dwa dni z rzędu przy tej samej pracy. Ręce wiedzą, co robić."),
                // Choroba (GDD 5.8; po Mroźnej nocy, Zatruciu, z Pragnienia): 3 dni, odpoczynek i opieka skracają o dzień.
                // Przeziębienie z GDD wchłonięte przez Chorobę (mniej statusów do nauczenia, ten sam skutek).
                new StatusDefinition("sickness", "Choroba", true, pipPenalty: 1, durationDays: 3, careShortensDays: 1,
                    restShortensDays: 1,
                    description: "Przeziębienie, zatrucie albo gorączka. Chory pracuje wolniej, dopóki nie wyzdrowieje."),
                // Konflikt: dwie zestresowane osoby (ConflictRules) nie pracują razem na jednym stanowisku przez 2 dni.
                new StatusDefinition(StatusIds.Conflict, "Konflikt", true, durationDays: 2, grantsProtection: false,
                    blocksWorkWithTarget: true,
                    description: "Kłótnia dwojga zestresowanych osadników. Nie staną razem do jednej pracy."),
                // Z wypraw (GDD 5.8): Ranny goi się sam, opieka skraca o dzień, ale 2 dni bez opieki w osadzie
                // (ROBOCZE) = Ciężko ranny; Ciężko ranny goi się tylko pod opieką, 3 dni bez opieki = śmierć.
                // Obaj nie mogą iść na wyprawę.
                new StatusDefinition(StatusIds.Wounded, "Rana", true, dicePenalty: 1, durationDays: 6,
                    blocksExpedition: true, careShortensDays: 1, leadsToStatusId: StatusIds.SevereWound, leadsAfterDays: 2,
                    description: "Uraz z labiryntu albo z wyniszczenia głodem. Bez opieki rana się pogarsza."),
                new StatusDefinition(StatusIds.SevereWound, "Ciężka rana", true, dicePenalty: 2, durationDays: 3,
                    blocksExpedition: true, requiresCare: true, familyId: StatusIds.Wounded, level: 2,
                    description: "Zaniedbana rana. Zagraża życiu: bez codziennej opieki osoba umrze.")
            };

            // GDD 4.3: Ognisko (1 kość, 4 drewna, jedna na osadę): obniża stres każdego w osadzie, a w Mroźną noc chroni przed chorobą.
            var actions = new ActionDefinition[]
            {
                new ActionDefinition("campfire", "Ognisko", 1, ResourceType.Wood, 4, stressRelief: 15),
                // GDD 4.9: odpowiedzi na wydarzenia, dostępne tylko w ich dniu.
                new ActionDefinition("ration_water", "Racjonowanie", 1, availableDuringEventId: "drought", minDieValue: 4),
                new ActionDefinition("catch_rats", "Łapanie", 1, availableDuringEventId: "rats"),
                new ActionDefinition("boil", "Przegotowanie", 1, ResourceType.Wood, 3, "poisoning"),
                // Rozmowa: kość 4+ innej osoby uspokaja najbardziej zestresowanego. Liczby ROBOCZE.
                new ActionDefinition("talk", "Rozmowa", 1, kind: ActionKind.Talk, minDieValue: 4, stressRelief: 20),
                // GDD 4.6: 1 kość opieki (4+) na rannego dziennie; dostępna, gdy ktoś w osadzie jest ranny.
                new ActionDefinition("care", "Opieka", 1, kind: ActionKind.Care, minDieValue: 4),
                // GDD 4.10: dowolna kość i cały dzień jednej osoby dają wybrany przedmiot; koszt ma przepis przedmiotu.
                new ActionDefinition("workshop", "Warsztat", 1, kind: ActionKind.Workshop),
                // GDD 4.2: dowolna kość popycha budowę ulepszenia osady; koszt płaci się przy rozpoczęciu.
                new ActionDefinition("build", "Budowa", 4, kind: ActionKind.Build)
            };

            // GDD 4.9, zestaw prototypu (bez Pożaru, Burzy, Epidemii i Wędrowca: wymagają budynków lub namiotów).
            // Wagi: niewarunkowe niezapowiedziane (Dobre zbiory) rzadsze.
            var events = new SettlementEventDefinition[]
            {
                new SettlementEventDefinition("frost", "Mroźna noc", true, EventTiming.Announced, 3,
                    nightStatusId: "sickness", nightStatusChancePercent: 50, counterActionId: "campfire", lateWeight: 6),
                new SettlementEventDefinition("drought", "Susza", true, EventTiming.Announced, 2,
                    durationDays: 2, durationMaxDays: 3, waterProductionPercent: -50, waterConsumptionPercent: 50, counterActionId: "ration_water"),
                new SettlementEventDefinition("rats", "Szczury", true, EventTiming.Announced, 3,
                    EventCondition.LargeFoodStock, foodLossPercent: 20, counterActionId: "catch_rats", counteredFoodLossPercent: 10),
                new SettlementEventDefinition("poisoning", "Zatrucie", true, EventTiming.Immediate, 3,
                    EventCondition.FoodSpoiledOrWaterMissing, eveningStatusId: "sickness", eveningStatusCount: 2,
                    counterActionId: "boil", counteredStatusCount: 1),
                new SettlementEventDefinition("harvest", "Dobre zbiory", false, EventTiming.Immediate, 1,
                    foodProductionPercent: 25)
            };

            return new GameContent(traits, positions, names, statuses, actions, events, CreatePrototypeExpeditionEvents(),
                CreatePrototypeEquipment(), CreatePrototypeParts(), CreatePrototypeSettlementUpgrades(),
                CreatePrototypeSituations(), CreatePrototypeWishes(), CreatePrototypePages());
        }

        // GDD 4.2: ulepszenia osady. Liczby ROBOCZE.
        public static StartingSituationDefinition[] CreatePrototypeSituations()
        {
            return new[]
            {
                new StartingSituationDefinition("barren_land", "Jałowa ziemia", "Ziemia ledwo rodzi, za to w korytarzach zostało sporo rzeczy.",
                    "premie z progów na Uprawie o połowę mniejsze", "w strefach z częściami o 1 część więcej",
                    positionId: "farm", thresholdBonusPercent: 50, extraPartsPerSector: 1),
                new StartingSituationDefinition("shallow_well", "Płytka studnia", "Woda jest blisko, ale szybko znika. Trzeba myśleć o zapasie od pierwszego dnia.",
                    "Susza wypada dwa razy częściej", "Cysterna kosztuje o połowę mniej",
                    frequentEventId: "drought", eventWeightPercent: 200, cheaperUpgradeId: "cistern", upgradeCostPercent: 50),
                new StartingSituationDefinition("old_workshop", "Stary warsztat", "Po poprzedniej osadzie został stół, narzędzia i rysunek. Magazyn jest mały.",
                    "magazyn żywności i wody mieści tylko po 120", "od początku znacie jeden schemat przedmiotu",
                    knownItemSchematics: 1, foodWaterCapacity: 120),
                new StartingSituationDefinition("full_pantry", "Pełna spiżarnia", "Jedzenia starczy na długo, ale koła już się obracają.",
                    "labirynt zamyka się o 2 dni wcześniej", "na start 120 żywności i 120 wody",
                    startingSupplies: 120, closingDaysChange: -2)
            };
        }

        public static WishDefinition[] CreatePrototypeWishes()
        {
            return new[]
            {
                new WishDefinition("see_landmark", "Zobaczyć {landmark}", "Dojść z ekipą do {landmark}.", WishKind.SeeLandmark),
                new WishDefinition("reach_edge", "Zajrzeć na skraj", "Dojść z ekipą do trzeciego kręgu.", WishKind.ReachEdge),
                new WishDefinition("safe_night", "Noc pod gołym niebem", "Wrócić bez Rany z wyprawy z noclegiem.", WishKind.SafeNight),
                new WishDefinition("feast", "Uczta", "Zjeść dwa razy obfitą porcję.", WishKind.Feast, 2),
                new WishDefinition("make_item", "Coś własnego", "Wytworzyć przedmiot w Warsztacie.", WishKind.MakeItem),
                new WishDefinition("finish_building", "Zostawić ślad", "Położyć kość na Budowie w dniu, w którym ulepszenie będzie gotowe.", WishKind.FinishBuilding),
                new WishDefinition("days_off", "Chwila spokoju", "Mieć trzy dni wolne.", WishKind.DayOff, 3),
                new WishDefinition("lead_talk", "Być potrzebnym", "Dwa razy poprowadzić Rozmowę.", WishKind.LeadTalk, 2)
            };
        }

        // Teksty ROBOCZE do akceptacji. Kartki można znaleźć w dowolnej kolejności, więc każda jest zrozumiała sama.
        public static DiaryPageDefinition[] CreatePrototypePages()
        {
            const string author = "Ola";
            return new[]
            {
                new DiaryPageDefinition(Landmark.Camp, 1,
                    "Weszliśmy wczoraj w siedem osób. Rano bramy już nie było, tylko ściana. Rozbiliśmy obóz tutaj, bo nikt nie chciał iść dalej po ciemku.\n"
                    + "Darek mówi, że to na parę dni. Jedzenia mamy też na parę dni.\n"
                    + "{clue}\n"
                    + "Zostawiamy tu namiot i idziemy szukać wody.", author),
                new DiaryPageDefinition(Landmark.Spring, 3,
                    "Jest woda. Leci prosto ze ściany, czysta i zimna, jakby ktoś ją tu doprowadził.\n"
                    + "Przenosimy się na plac w środku. Są tam stare grządki i studnia, więc ktoś mieszkał tu przed nami. Nie wiemy, co się z nim stało.\n"
                    + "{clue}\n"
                    + "Marta pierwszy raz od trzech dni się śmiała.", author),
                new DiaryPageDefinition(Landmark.Statue, 12,
                    "Marta twierdzi, że posąg patrzy na nas inaczej niż wczoraj. Zmierzyliśmy: cały krąg przesunął się o dwa kroki. To nie są ściany. To są koła.\n"
                    + "{clue}\n"
                    + "Darek chce wyjąć część z mechanizmu od razu. Prosiłam, żeby poczekał, aż znajdziemy drogę na zewnątrz.", author),
                new DiaryPageDefinition(Landmark.Obelisk, 19,
                    "Darek nie poczekał. Wyjął część w nocy i przyniósł ją do osady jak trofeum. Rano droga do Źródła była zamknięta.\n"
                    + "Na obelisku są nacięcia, jedno na każdy dzień. Naliczyłam ich ponad trzydzieści, potem kamień jest gładki.\n"
                    + "{clue}\n"
                    + "Od dziś też odliczamy.", author),
                new DiaryPageDefinition(Landmark.Collapse, 27,
                    "Zostało nas czworo. Znaleźliśmy bramę, ale koła zamknęły korytarz, a strop runął, zanim zdążyliśmy przejść.\n"
                    + "Kto to czyta, niech zrobi odwrotnie niż my: najpierw droga na zewnątrz, dopiero potem mechanizm.\n"
                    + "{clue}\n"
                    + "Próbujemy jeszcze raz, drugą stroną. Zeszyt zostawiam po kartce, żeby ktoś go znalazł.", author)
            };
        }

        public static SettlementUpgradeDefinition[] CreatePrototypeSettlementUpgrades()
        {
            return new[]
            {
                new SettlementUpgradeDefinition("better_farm", "Lepsza Uprawa",
                    "Nawożona ziemia i równe grządki. Opłaca się, gdy często dobijasz do progów.", 20, 10, "farm", 6),
                new SettlementUpgradeDefinition("deeper_well", "Głębsza Studnia",
                    "Studnia sięga niżej, więc woda szybciej napływa. Opłaca się, gdy często dobijasz do progów.", 10, 20, "well", 6),
                new SettlementUpgradeDefinition("rest_corner", "Kąt do odpoczynku",
                    "Zaciszne miejsce z daleka od pracy. Kto ma dzień wolny, szybciej dochodzi do siebie. Opłaca się, gdy na wyprawy chodzą wciąż te same osoby.", 10, 10, restStressRelief: 30, restedExtraDays: 1, restDaysReduction: 1),
                new SettlementUpgradeDefinition("granary", "Spichlerz",
                    "Suche, szczelne miejsce na zapasy. Opłaca się, gdy trzymasz dużo jedzenia.", 20, 10,
                    storageResource: ResourceType.Food, storageBonus: 50, spoilagePercent: 50, immuneEventIds: new[] { "rats", "poisoning" }),
                new SettlementUpgradeDefinition("cistern", "Cysterna",
                    "Kamienny zbiornik na deszczówkę. Opłaca się, gdy grozi susza.", 10, 20,
                    storageResource: ResourceType.Water, storageBonus: 50, softenedEventId: "drought", softenPercent: 50),
                new SettlementUpgradeDefinition("stove", "Piec",
                    "Trzyma ciepło całą noc, a popiół użyźnia ziemię na uprawie. Opłaca się w długiej grze, gdy noce są coraz zimniejsze.", 10, 20,
                    immuneEventIds: new[] { "frost" }, upkeepPositionId: "farm", upkeepReduction: 1)
            };
        }

        // GDD 4.10: części i ich działanie jako ulepszenie. Żarówka i Hak działają w zdarzeniach (Ciemny korytarz, Rozpadlina).
        public static PartDefinition[] CreatePrototypeParts()
        {
            return new[]
            {
                new PartDefinition("bulb", "Żarówka", "Mała, ale świeci mocno. Dołożona do przedmiotu oświetla drogę."),
                new PartDefinition("wire", "Drut", "Wiąże części tak, że da się je potem rozłączyć.", returnsRecipePart: true),
                new PartDefinition("glass", "Szkło", "Czysta soczewka. Widać przez nią, co jest dalej.", revealsSurprises: true),
                new PartDefinition("spring", "Sprężyna", "Napina się i oddaje siłę, więc praca idzie szybciej.", extraTime: 1),
                new PartDefinition("cloth", "Płótno", "Miękki, mocny materiał. Z nim wszystko leży wygodniej.", stressReliefPerDay: 5),
                new PartDefinition("hook", "Hak", "Trzyma się krawędzi i skał."),
                new PartDefinition("strap", "Pasek", "Przypina przedmiot do ubrania, więc nikt nie musi go nieść.", freesCrewSlot: true),
                new PartDefinition("plate", "Blacha", "Wzmacnia to, co się zużywa.", extraUses: 1)
            };
        }

        // GDD 4.10: przepis (dwie części i surowiec), dozwolone ulepszenia i działanie poza zdarzeniami. Liczby ROBOCZE.
        public static EquipmentDefinition[] CreatePrototypeEquipment()
        {
            const ResourceType Wood = ResourceType.Wood;
            const ResourceType Stone = ResourceType.Stone;
            return new[]
            {
                Item("lantern", "Latarka", "Oświetla drogę, więc ekipa idzie szybciej.",
                    "bulb", "wire", Wood, ("glass", "skupia światło"), ("plate", "obudowa"), ("strap", "czołówka"), extraTime: 4),
                Item("lamp", "Latarnia", "Świeci cała noc.",
                    "bulb", "glass", Stone, ("plate", "obudowa"), ("wire", "uchwyt"), ("cloth", "spokojne światło")),
                Item("rope", "Lina", "Pozwala przejść górą i nad przepaścią.",
                    "wire", "hook", Wood, ("cloth", "pewny chwyt"), ("strap", "uprząż"), ("spring", "napinacz")),
                Item("crowbar", "Łom", "Podważa ciężkie rzeczy.",
                    "plate", "hook", Stone, ("spring", "mocniejsza dźwignia"), ("cloth", "owinięty uchwyt"), ("strap", "przy pasie")),
                Item("brace", "Rozpórka", "Podpiera strop i trzyma ściany.",
                    "spring", "hook", Wood, ("plate", "mocne stopy"), ("wire", "rozbieralna rama"), ("cloth", "nic nie trzeszczy")),
                Item("lockpick", "Wytrych", "Otwiera zamki bez hałasu.",
                    "wire", "spring", Stone, ("bulb", "widać wnętrze zamka"), ("plate", "twardszy grot"), ("cloth", "cicha praca")),
                Item("compass", "Kompas", "Pokazuje kierunek w plataninie korytarzy.",
                    "glass", "wire", Stone, ("plate", "koperta"), ("strap", "na nadgarstku"), ("bulb", "podświetlana tarcza")),
                Item("decoy", "Wabik", "Hałasem odciąga stworzenia.",
                    "spring", "plate", Wood, ("wire", "rozbieralna obudowa"), ("bulb", "błyska"), ("strap", "przy pasie")),
                Item("crossbow", "Kusza", "Odstrasza stworzenia z daleka.",
                    "spring", "strap", Wood, ("hook", "belt z liną"), ("glass", "celownik"), ("plate", "okute łoże")),
                Item("pads", "Ochraniacze", "Osłaniają przed urazem.",
                    "plate", "strap", Stone, ("cloth", "miękka podszewka"), ("spring", "lżejszy krok"), ("hook", "raki"), stopsWound: true),
                Item("fieldkit", "Apteczka polowa", "Pozwala opatrzyć rannego na miejscu.",
                    "cloth", "glass", Wood, ("strap", "torba przy pasie"), ("plate", "pudełko"), ("wire", "szyny do odzyskania")),
                Item("hammock", "Hamak", "Daje się w nim spać nawet w labiryncie.",
                    "cloth", "hook", Wood, ("wire", "zdejmowane linki"), ("strap", "zwinięty na plecach"), ("spring", "szybkie rozwieszanie"), nightRest: true),
                Item("backpack", "Plecak", "Ekipa uniesie więcej.",
                    "cloth", "strap", Wood, ("hook", "sprzęt wspinaczkowy"), ("wire", "rozbieralny stelaż"), ("plate", "okute dno"), lootPercent: 50),
                Item("spyglass", "Luneta", "Widać przez nią sąsiednie strefy.",
                    "glass", "plate", Wood, ("wire", "rozbieralny statyw"), ("strap", "na szyi"), ("spring", "składana tuba"), scoutsNeighbours: true)
            };
        }

        private static EquipmentDefinition Item(string id, string name, string description, string partA, string partB, ResourceType material,
            (string part, string note) upgradeA, (string part, string note) upgradeB, (string part, string note) upgradeC, int extraTime = 0, int lootPercent = 0, bool scoutsNeighbours = false,
            bool stopsWound = false, bool nightRest = false)
        {
            const int MaterialCost = 6;
            return new EquipmentDefinition(id, name, description, new[] { partA, partB }, material, MaterialCost,
                new[] { upgradeA.part, upgradeB.part, upgradeC.part }, extraTime, lootPercent, scoutsNeighbours, stopsWound, nightRest,
                new[] { upgradeA.note, upgradeB.note, upgradeC.note });
        }

        // GDD 7.4, zestaw prototypu. Skutek każdej opcji jest pewny, a płaci się osobą (raz na wyprawę, stres), przedmiotem
        // albo czasem. Kości są tylko w kulminacjach: Komora mechanizmu i brama na końcu ucieczki. Liczby ROBOCZE.
        // Zdarzenia bez warunku misji to zagrożenia sektorów (HazardRules), po dwa na każdą cechę labiryntową: jedno wszędzie
        // (Pułapka, Rozpadlina, Zgubiona droga, Gniazdo), drugie dopiero od średniego zagrożenia (Zamknięte wrota,
        // Zawalony korytarz, Ciemny korytarz, Dzikie stworzenie). Reszta losowych to niespodzianki.
        public static ExpeditionEventDefinition[] CreatePrototypeExpeditionEvents()
        {
            return new[]
            {
                new ExpeditionEventDefinition("fork", "Rozwidlenie korytarza",
                    "Korytarz się rozgałęzia. Znane przejście jest dłuższe, nieznane może być skrótem.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("shortcut", "Zbadać skrót", "Ktoś idzie przodem w nieznane.",
                            new ExpeditionEffect("{name} znajduje skrót (-1 czasu).", timeCost: -1), 15, "tracker"),
                        WithItem("compass", "Sprawdzić Kompas", "Kompas pokaże, który korytarz prowadzi do celu.",
                            new ExpeditionEffect("{item} wskazuje skrót (-1 czasu).", timeCost: -1), null, "compass"),
                        new ExpeditionOptionDefinition("long", "Dłuższa droga", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa poszła dłuższą drogą (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("back", "Zawrócić", "Misja przerwana: strefa zostanie niezmapowana.",
                            new ExpeditionEffect("Ekipa zawróciła.", turnBack: true))
                    }, ExpeditionEventCondition.MappingMission, weight: 3),
                new ExpeditionEventDefinition("trap", "Pułapka",
                    "Na drodze naciągnięta linka i luźne kamienie nad głową.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("disarm", "Rozbroić", "Mechanizm da się rozebrać na części.",
                            new ExpeditionEffect("{name} rozbraja pułapkę. Znaleziona część: {part}.", findParts: 1), "sapper"),
                        ByMember("run", "Przebiec pierwszy", "Ktoś uruchamia pułapkę i ucieka spod kamieni.",
                            new ExpeditionEffect("{name} przebiega pod kamieniami. Droga wolna."), 20),
                        WithItem("rope", "Przejść po linie", "Lina omija pułapkę górą.",
                            new ExpeditionEffect("Ekipa przeszła nad pułapką po linie."), null, "rope"),
                        new ExpeditionOptionDefinition("around", "Obejść", "Kosztuje czas.",
                            new ExpeditionEffect("Obejście zajęło czas (+3).", timeCost: 3))
                    }, weight: 2, weightPerThreat: 1),
                new ExpeditionEventDefinition("chest", "Skrzynia",
                    "W bocznej niszy stoi zamknięta skrzynia.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("pick", "Otworzyć zamek", "Zamek może mieć zabezpieczenie.",
                            new ExpeditionEffect("{name} otwiera zamek (+25% łupu).", bonusLootPercent: 25), 15, "sapper"),
                        WithItem("lockpick", "Użyć Wytrycha", "Zamek otworzy się bez ryzyka.",
                            new ExpeditionEffect("{item} otwiera zamek (+25% łupu).", bonusLootPercent: 25), null, "lockpick"),
                        new ExpeditionOptionDefinition("together", "Podnieść razem", "Wieko jest ciężkie: potrzeba trzech osób.",
                            new ExpeditionEffect("Ekipa podniosła wieko (+25% łupu).", bonusLootPercent: 25), minCrew: 3),
                        new ExpeditionOptionDefinition("careful", "Otworzyć ostrożnie", "Kosztuje czas.",
                            new ExpeditionEffect("Skrzynia otwarta (+25% łupu, +2 czasu).", timeCost: 2, bonusLootPercent: 25)),
                        new ExpeditionOptionDefinition("skip", "Zostawić", "Bez straty czasu i bez łupu.",
                            new ExpeditionEffect("Ekipa zostawiła skrzynię."))
                    }, ExpeditionEventCondition.GatheringMission, weight: 3),
                // Znaleziska (GDD 6.3, 7.4): surowiec prosto do magazynu po powrocie, za osobę albo za czas.
                Find("woodpile", "Sterta drewna", "Pod ścianą leży sterta suchych desek i patyków.", ResourceType.Wood, 8, "drewna", 1),
                Find("spring", "Źródło wody", "Ze szczeliny w ścianie sączy się czysta woda.", ResourceType.Water, 15, "wody", 2),
                Find("stash", "Porzucony zapas", "W niszy ktoś zostawił worek z suszonym jedzeniem.", ResourceType.Food, 12, "żywności", 2),
                Find("medkit", "Apteczka", "Pod gruzem widać pogiętą apteczkę.", ResourceType.Medicine, 2, "leków", 1),
                // GDD 7.4 Ślad: wskazówka o Komorze albo Wyjściu (ClueSystem).
                new ExpeditionEventDefinition("trail", "Ślad",
                    "Na ścianie ktoś wyrył strzałki i znaki. Mogą prowadzić do mechanizmu albo do wyjścia.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("read", "Pójść za znakami", "Daje wskazówkę, gdzie leży Komora albo Wyjście.",
                            new ExpeditionEffect("{name} odczytuje znaki.", givesClue: true), 10, "tracker"),
                        new ExpeditionOptionDefinition("follow", "Zbadać ślad razem", "Daje wskazówkę, gdzie leży Komora albo Wyjście. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa zbadała znaki (+1 czasu).", timeCost: 1, givesClue: true)),
                        new ExpeditionOptionDefinition("ignore", "Iść dalej", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa minęła znaki."))
                    }, ExpeditionEventCondition.MappingMission, weight: 2),
                // GDD 7.4, 4.10: dwa schematy do wyboru (SchematicSystem), ekipa zabiera jeden.
                new ExpeditionEventDefinition("stash_schematic", "Skrytka rzemieślnika",
                    "W ścianie jest skrytka, a w niej dwa rysunki. Kruchy papier: ekipa zabierze jeden.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("quick1", "Szybko: {schematic}", "Ktoś sięga do środka, nie sprawdzając zabezpieczeń.",
                            new ExpeditionEffect("{name} wyciąga schemat: {schematic}.", schematicOffer: 1), 10, "sapper"),
                        ByMember("quick2", "Szybko: {schematic}", "Ktoś sięga do środka, nie sprawdzając zabezpieczeń.",
                            new ExpeditionEffect("{name} wyciąga schemat: {schematic}.", schematicOffer: 2), 10, "sapper"),
                        new ExpeditionOptionDefinition("calm1", "Bez pośpiechu: {schematic}", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa wyjmuje schemat: {schematic} (+1 czasu).", timeCost: 1, schematicOffer: 1)),
                        new ExpeditionOptionDefinition("calm2", "Bez pośpiechu: {schematic}", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa wyjmuje schemat: {schematic} (+1 czasu).", timeCost: 1, schematicOffer: 2)),
                        new ExpeditionOptionDefinition("skip", "Zostawić", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa zostawiła skrytkę."))
                    }, ExpeditionEventCondition.ReturningMission, weight: 1),
                // GDD 7.4: Zawalony korytarz i Dzikie stworzenie dopiero od średniego zagrożenia, Zgubiona droga wszędzie.
                new ExpeditionEventDefinition("collapse", "Zawalony korytarz",
                    "Strop się osunął i zasypał przejście.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("squeeze", "Przecisnąć się", "Ktoś przeciska się pod stropem i odrzuca gruz z drugiej strony.",
                            new ExpeditionEffect("{name} otwiera przejście od drugiej strony."), 25, "agile"),
                        WithItem("lever", "Podważyć gruz", "Wystarczy Łom albo Rozpórka.",
                            new ExpeditionEffect("{item} podnosi strop. Droga wolna."), null, "crowbar", "brace"),
                        new ExpeditionOptionDefinition("together", "Odgruzować razem", "Trzy osoby uporają się z tym szybciej.",
                            new ExpeditionEffect("Ekipa razem odgruzowała przejście (+1 czasu).", timeCost: 1), minCrew: 3),
                        new ExpeditionOptionDefinition("clear", "Oczyścić", "Kosztuje dużo czasu.",
                            new ExpeditionEffect("Ekipa odgruzowała przejście (+4 czasu).", timeCost: 4)),
                        new ExpeditionOptionDefinition("back", "Zawrócić", "Misja przerwana: bez mapy i łupu.",
                            new ExpeditionEffect("Ekipa zawróciła.", turnBack: true))
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("creature", "Dzikie stworzenie",
                    "Z ciemności dobiega warczenie. Coś idzie za ekipą.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("hunt", "Upolować", "Mięso trafi do magazynu.",
                            new ExpeditionEffect("{name} upolowuje stworzenie (+10 żywności).", findResource: ResourceType.Food, findAmount: 10), "tough"),
                        ByMember("lure", "Odciągnąć", "Ktoś hałasuje i odciąga stworzenie od ekipy.",
                            new ExpeditionEffect("{name} odciąga stworzenie i wraca."), 25),
                        WithItem("shoot", "Strzelić z Kuszy", "Mięso trafi do magazynu.",
                            new ExpeditionEffect("{item} trafia stworzenie (+10 żywności).", findResource: ResourceType.Food, findAmount: 10), null, "crossbow"),
                        WithItem("decoy", "Podłożyć Wabik", "Hałas odciągnie stworzenie.",
                            new ExpeditionEffect("{item} hałasuje w bocznym korytarzu. Droga wolna."), null, "decoy"),
                        new ExpeditionOptionDefinition("wait", "Przeczekać", "Kosztuje czas.",
                            new ExpeditionEffect("Stworzenie w końcu odeszło (+3 czasu).", timeCost: 3)),
                        new ExpeditionOptionDefinition("push", "Przedrzeć się", "Bez straty czasu, ale ktoś zostanie ranny.",
                            new ExpeditionEffect("Stworzenie zaatakowało: {name} z raną.", woundsMember: true))
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("lost", "Zgubiona droga",
                    "Korytarze wyglądają tak samo. Ekipa nie jest pewna, którędy dalej.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("search", "Poszukać drogi", "Ktoś sam sprawdza korytarze.",
                            new ExpeditionEffect("{name} odnajduje drogę."), 20, "tracker"),
                        WithItem("compass", "Sprawdzić Kompas", "Kompas pokaże kierunek.",
                            new ExpeditionEffect("{item} wskazuje drogę."), null, "compass"),
                        new ExpeditionOptionDefinition("mark", "Znaczyć drogę", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa szła powoli, znacząc ściany (+3 czasu).", timeCost: 3)),
                        new ExpeditionOptionDefinition("back", "Wracać po śladach", "Misja przerwana: bez mapy i łupu.",
                            new ExpeditionEffect("Ekipa wróciła po własnych śladach.", turnBack: true))
                    }, weight: 2, weightPerThreat: 1),
                new ExpeditionEventDefinition("chasm", "Rozpadlina",
                    "Podłoga pęka w poprzek korytarza. Na dnie słychać wodę.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("descend", "Zejść na dno", "Woda trafi do magazynu.",
                            new ExpeditionEffect("{name} schodzi na dno i nabiera wody (+10 wody).", findResource: ResourceType.Water, findAmount: 10), "agile"),
                        ByMember("jump", "Przeskoczyć pierwszy", "Ktoś skacze i pomaga reszcie przejść.",
                            new ExpeditionEffect("{name} przeskakuje i przeprowadza resztę."), 20),
                        WithItem("rope", "Przejść po linie", "Wystarczy Lina albo przedmiot z hakiem.",
                            new ExpeditionEffect("{item} utrzymuje ekipę nad rozpadliną."), "hook", "rope"),
                        new ExpeditionOptionDefinition("around", "Obejść", "Kosztuje czas.",
                            new ExpeditionEffect("Obejście zajęło czas (+3).", timeCost: 3))
                    }, weight: 2, weightPerThreat: 1),
                new ExpeditionEventDefinition("nest", "Gniazdo",
                    "Korytarz zagradza wielkie gniazdo z gałęzi. Coś w nim śpi.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("scare", "Przepędzić", "Gałęzie z gniazda trafią do magazynu.",
                            new ExpeditionEffect("{name} przepędza stado i rozbiera gniazdo (+8 drewna).", findResource: ResourceType.Wood, findAmount: 8), "tough"),
                        ByMember("guard", "Osłaniać przejście", "Ktoś stoi przy gnieździe, aż reszta przejdzie.",
                            new ExpeditionEffect("{name} osłania ekipę. Nic się nie obudziło."), 20),
                        WithItem("decoy", "Podłożyć Wabik", "Hałas odciągnie stado.",
                            new ExpeditionEffect("{item} hałasuje w bocznym korytarzu. Gniazdo puste."), null, "decoy"),
                        new ExpeditionOptionDefinition("sneak", "Przekraść się", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa przeszła na palcach (+3 czasu).", timeCost: 3)),
                        new ExpeditionOptionDefinition("push", "Przebiec obok", "Bez straty czasu, ale ktoś zostanie ranny.",
                            new ExpeditionEffect("Stado się obudziło: {name} z raną.", woundsMember: true))
                    }, weight: 2, weightPerThreat: 1),
                new ExpeditionEventDefinition("vault", "Zamknięte wrota",
                    "Przejście zamykają kute wrota z zardzewiałym zamkiem.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("unlock", "Otworzyć zamek", "Za wrotami jest schowek z lekami.",
                            new ExpeditionEffect("{name} otwiera wrota i schowek za nimi (+2 leków).", findResource: ResourceType.Medicine, findAmount: 2), "sapper"),
                        ByMember("force", "Wyważyć", "Ktoś podważa skrzydło z zawiasów.",
                            new ExpeditionEffect("{name} podważa skrzydło. Droga wolna."), 25),
                        WithItem("tool", "Użyć narzędzia", "Wystarczy Łom albo Wytrych.",
                            new ExpeditionEffect("{item} otwiera wrota. Droga wolna."), null, "crowbar", "lockpick"),
                        new ExpeditionOptionDefinition("together", "Wyważyć razem", "Trzy osoby uporają się z tym szybciej.",
                            new ExpeditionEffect("Ekipa razem wyważyła wrota (+1 czasu).", timeCost: 1), minCrew: 3),
                        new ExpeditionOptionDefinition("around", "Szukać obejścia", "Kosztuje dużo czasu.",
                            new ExpeditionEffect("Obejście zajęło czas (+4).", timeCost: 4))
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("dark", "Ciemny korytarz",
                    "Światło tu nie sięga. Słychać tylko echo kroków.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("sense", "Iść za echem", "Tropiciel znajdzie krótszą drogę.",
                            new ExpeditionEffect("{name} idzie za echem i znajduje skrót (-1 czasu).", timeCost: -1), "tracker"),
                        ByMember("lead", "Poprowadzić po omacku", "Ktoś idzie pierwszy z ręką na ścianie.",
                            new ExpeditionEffect("{name} przeprowadza ekipę po omacku."), 25),
                        WithItem("lantern", "Poświecić", "Wystarczy Latarka albo przedmiot z żarówką. Raz na wyprawę.",
                            new ExpeditionEffect("{item} oświetla korytarz. Droga wolna."), "bulb", "lantern"),
                        new ExpeditionOptionDefinition("slow", "Iść powoli", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa szła krok za krokiem (+3 czasu).", timeCost: 3))
                    }, weight: 0, weightPerThreat: 2),
                // Tylko droga całej osady do Wyjścia.
                new ExpeditionEventDefinition("walls", "Ruchome ściany",
                    "Ściany korytarza zaczynają się zsuwać. Nie wszyscy jeszcze przeszli.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("hold", "Zaprzeć ściany", "Ktoś trzyma ściany, aż wszyscy przejdą.",
                            new ExpeditionEffect("{name} trzyma ściany, aż wszyscy przechodzą."), 25, "tough"),
                        WithItem("brace", "Wstawić Rozpórkę", "Rozpórka utrzyma ściany.",
                            new ExpeditionEffect("{item} trzyma ściany. Wszyscy przeszli."), null, "brace"),
                        new ExpeditionOptionDefinition("around", "Szukać innego przejścia", "Kosztuje czas.",
                            new ExpeditionEffect("Osada obeszła zamknięty korytarz (+3 czasu).", timeCost: 3)),
                        new ExpeditionOptionDefinition("squeeze", "Przecisnąć się", "Bez straty czasu, ale ktoś zostanie ranny.",
                            new ExpeditionEffect("Ściana przygniotła jedną osobę: {name} z raną.", woundsMember: true))
                    }, ExpeditionEventCondition.EscapeMission, weight: 4),
                new ExpeditionEventDefinition("weary", "Osada opada z sił",
                    "Bagaże ciążą, a kolumna się rozciąga. Ktoś zostaje z tyłu.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("cheer", "Dodać otuchy", "Ktoś idzie na końcu i pilnuje, żeby nikt nie został.",
                            new ExpeditionEffect("{name} prowadzi maruderów. Kolumna idzie równo."), 20, "caretaker"),
                        new ExpeditionOptionDefinition("rest", "Odpocząć", "Kosztuje czas.",
                            new ExpeditionEffect("Osada złapała oddech (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("hurry", "Popędzać", "Bez straty czasu, ale ktoś zostanie ranny.",
                            new ExpeditionEffect("Zmęczona osoba upadła: {name} z raną.", woundsMember: true))
                    }, ExpeditionEventCondition.EscapeMission, weight: 4),
                // Kulminacja ucieczki: cała osada rzuca kośćmi (pięć osób: 15 kości, średnio 52 oczka). Stres 50%+ odbiera oczka.
                new ExpeditionEventDefinition("gate", "Zardzewiała brama",
                    "Drogę do Wyjścia zagradza ciężka brama z przeciwwagą.",
                    ExpeditionEventKind.FinalGate, new[]
                    {
                        new ExpeditionOptionDefinition("lever", "Uruchomić przeciwwagę", "Trzeba trafić we właściwy moment.",
                            new ExpeditionEffect("Przeciwwaga podniosła bramę."), DiceRequirement.Pair(6)),
                        new ExpeditionOptionDefinition("lift", "Podnieść bramę", "Twardziel w osadzie obniża wymaganie.",
                            new ExpeditionEffect("Osada razem podniosła bramę."), DiceRequirement.Sum(55), traitId: "tough", traitPips: 5),
                        new ExpeditionOptionDefinition("dismantle", "Rozebrać zawiasy", "Bez kości, ale kosztuje czas.",
                            new ExpeditionEffect("Brama rozebrana (+4 czasu).", timeCost: 4))
                    }),
                new ExpeditionEventDefinition("wounded", "Ranny członek ekipy",
                    "{name} ma ranę. Ciężka rana bez opieki w osadzie zabija po 3 dniach.",
                    ExpeditionEventKind.WoundedMember, new[]
                    {
                        ByMember("bandage", "Opatrzyć w marszu", "Ktoś z ekipy zajmuje się rannym.",
                            new ExpeditionEffect("Rana opatrzona w marszu."), 10, "caretaker"),
                        WithItem("fieldkit", "Użyć Apteczki polowej", "Opatrunek bez zwalniania marszu.",
                            new ExpeditionEffect("Rana opatrzona ({item})."), null, "fieldkit"),
                        new ExpeditionOptionDefinition("dress", "Opatrzyć spokojnie", "Kosztuje czas.",
                            new ExpeditionEffect("Rana opatrzona (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("continue", "Iść dalej mimo rany", "Bez straty czasu, ale rana się pogorszy.",
                            new ExpeditionEffect("Rana się pogorszyła: {name} ma ciężką ranę.", worsensWound: true)),
                        new ExpeditionOptionDefinition("back", "Zawrócić", "Misja przerwana: bez mapy i łupu.",
                            new ExpeditionEffect("Ekipa zawróciła z rannym.", turnBack: true))
                    }),
                new ExpeditionEventDefinition("nightfall", "Zapada noc",
                    "Czas misji się skończył, a ekipa jest jeszcze w labiryncie.",
                    ExpeditionEventKind.Nightfall, new[]
                    {
                        ByMember("dark", "Poprowadzić po ciemku", "Ekipa dojdzie jeszcze dziś.",
                            new ExpeditionEffect("{name} prowadzi ekipę po ciemku."), 30, "tracker"),
                        WithItem("lamp", "Zapalić Latarnię", "Ekipa dojdzie jeszcze dziś, bez stresu i ran.",
                            new ExpeditionEffect("{item} oświetla drogę. Ekipa idzie dalej."), null, "lamp"),
                        new ExpeditionOptionDefinition("camp", "Nocować", "Ekipa dojdzie jutro wieczorem. Noc daje Zmęczenie i stres, zjada zapasy.",
                            new ExpeditionEffect("Ekipa rozbiła obóz, ruszy dalej jutro.", staysNight: true)),
                        new ExpeditionOptionDefinition("blind", "Iść na oślep", "Ekipa dojdzie dziś, ale ktoś zostanie ranny.",
                            new ExpeditionEffect("Potknięcie w ciemności: {name} z raną.", woundsMember: true))
                    }),
                // GDD 8.1, druga kulminacja: element ucieczki. Trzy osoby rzucą średnio 31 oczek, dwie 21.
                new ExpeditionEventDefinition("chamber", "Komora mechanizmu",
                    "Ekipa dotarła do komory ze starym mechanizmem. W jego wnętrzu tkwi element potrzebny do ucieczki.",
                    ExpeditionEventKind.MechanismChamber, new[]
                    {
                        new ExpeditionOptionDefinition("skill", "Wyjąć sprawnie", "Element trafi do osady po powrocie ekipy. Saper w ekipie obniża wymaganie.",
                            new ExpeditionEffect("Ekipa sprawnie wyjęła element z mechanizmu.", takesElement: true), DiceRequirement.Sum(24), traitId: "sapper", traitPips: 6),
                        new ExpeditionOptionDefinition("take", "Rozebrać mechanizm", "Bez kości, ale kosztuje czas. Element trafi do osady po powrocie ekipy.",
                            new ExpeditionEffect("Ekipa rozebrała mechanizm i wyjęła element (+4 czasu).", timeCost: 4, takesElement: true)),
                        new ExpeditionOptionDefinition("later", "Wrócić po niego później", "Bez straty czasu. Komora zostaje na mapie.",
                            new ExpeditionEffect("Ekipa zostawiła mechanizm na później."))
                    })
            };
        }

        // Opcja, którą robi wskazana osoba: dostaje stres, a osoba z cechą traitId nie.
        private static ExpeditionOptionDefinition ByMember(string id, string label, string hint, ExpeditionEffect effect, int stress,
            string traitId = null)
        {
            return new ExpeditionOptionDefinition(id, label, hint, effect, traitId: traitId, needsMember: true, stress: stress);
        }

        // Opcja tylko dla osoby z cechą, bez stresu.
        private static ExpeditionOptionDefinition ByExpert(string id, string label, string hint, ExpeditionEffect effect, string traitId)
        {
            return new ExpeditionOptionDefinition(id, label, hint, effect, traitId: traitId, needsMember: true, expertOnly: true);
        }

        // Opcja, którą załatwia jeden z przedmiotów albo ulepszenie upgradePartId w dowolnym przedmiocie.
        private static ExpeditionOptionDefinition WithItem(string id, string label, string hint, ExpeditionEffect effect,
            string upgradePartId, params string[] equipmentIds)
        {
            return new ExpeditionOptionDefinition(id, label, hint, effect, equipmentIds: equipmentIds, upgradePartId: upgradePartId);
        }

        // Znalezisko: ktoś bierze je po drodze, ekipa bierze je razem za czas albo zostawia.
        private static ExpeditionEventDefinition Find(string id, string name, string description, ResourceType resource, int amount,
            string resourceWord, int weight)
        {
            return new ExpeditionEventDefinition(id, name, description, ExpeditionEventKind.Random, new[]
            {
                ByMember("quick", "Zabrać po drodze", "Znalezisko trafi do magazynu po powrocie.",
                    new ExpeditionEffect($"{{name}} zabiera znalezisko (+{amount} {resourceWord}).", findResource: resource, findAmount: amount), 10, "agile"),
                new ExpeditionOptionDefinition("take", "Zabrać bez pośpiechu", "Znalezisko trafi do magazynu po powrocie. Kosztuje czas.",
                    new ExpeditionEffect($"Ekipa zabrała znalezisko (+{amount} {resourceWord}, +1 czasu).", timeCost: 1, findResource: resource, findAmount: amount)),
                new ExpeditionOptionDefinition("leave", "Zostawić", "Bez straty czasu.", new ExpeditionEffect("Ekipa zostawiła znalezisko."))
            }, ExpeditionEventCondition.ReturningMission, weight: weight);
        }
    }
}
