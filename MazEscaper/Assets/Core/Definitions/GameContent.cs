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
                RequireReference(statusIds, status.LeadsToStatusId, status.Id, "status (przejscie)");
                RequireReference(statusIds, status.CausesStatusId, status.Id, "status (wywolany)");
                RequireReference(statusIds, status.FamilyId, status.Id, "rodzine statusu");
                StatusDefinition head = FindStatus(status.FamilyId);
                if (head != null && (head.FamilyId != head.Id || head.IsNegative != status.IsNegative))
                    throw new ArgumentException($"Status '{status.Id}': rodzina '{status.FamilyId}' musi byc statusem stopnia 1 tego samego rodzaju.");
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
                    throw new ArgumentException("Puste ulepszenie osady w tresci gry.", nameof(settlementUpgrades));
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
                    throw new ArgumentException("Pusta czynnosc w tresci gry.", nameof(actions));
                RequireUniqueId(actionIds, action.Id, "czynnosci");
                RequireName(action.Id, action.Name);
                if (action.Id == AssignmentPlan.RestId || positionIds.Contains(action.Id))
                    throw new ArgumentException($"Id czynnosci '{action.Id}' jest juz zajete przez odpoczynek albo stanowisko.");
            }

            var eventIds = new HashSet<string>();
            foreach (SettlementEventDefinition settlementEvent in Events)
            {
                if (settlementEvent == null)
                    throw new ArgumentException("Puste wydarzenie w tresci gry.", nameof(events));
                RequireUniqueId(eventIds, settlementEvent.Id, "wydarzenia");
                RequireName(settlementEvent.Id, settlementEvent.Name);
                RequireReference(statusIds, settlementEvent.EveningStatusId, settlementEvent.Id, "status wieczorny");
                RequireReference(statusIds, settlementEvent.NightStatusId, settlementEvent.Id, "status nocny");
                RequireReference(actionIds, settlementEvent.CounterActionId, settlementEvent.Id, "czynnosc przeciwdzialajaca");
            }
            var situationIds = new HashSet<string>();
            foreach (StartingSituationDefinition situation in Situations)
            {
                if (situation == null)
                    throw new ArgumentException("Pusta sytuacja startowa w tresci gry.", nameof(situations));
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
                    throw new ArgumentException("Puste pragnienie w tresci gry.", nameof(wishes));
                RequireUniqueId(wishIds, wish.Id, "pragnienia");
                RequireName(wish.Id, wish.Name);
            }
            var pageLandmarks = new HashSet<Landmark>();
            foreach (DiaryPageDefinition page in Pages)
            {
                if (page == null)
                    throw new ArgumentException("Pusta kartka w tresci gry.", nameof(pages));
                if (page.Landmark == Landmark.None || !pageLandmarks.Add(page.Landmark))
                    throw new ArgumentException($"Kartka: punkt orientacyjny '{page.Landmark}' musi byc podany i miec jedna kartke.");
                if (string.IsNullOrEmpty(page.Text) || !page.Text.Contains(DiaryPageDefinition.CluePlaceholder))
                    throw new ArgumentException($"Kartka '{page.Landmark}': brak miejsca na wskazowke.");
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
                    throw new ArgumentException("Puste zdarzenie wyprawy w tresci gry.", nameof(expeditionEvents));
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
                    throw new ArgumentException("Pusta czesc w tresci gry.", nameof(parts));
                RequireUniqueId(partIds, part.Id, "czesci");
                RequireName(part.Id, part.Name);
            }

            var equipmentIds = new HashSet<string>();
            foreach (EquipmentDefinition item in Equipment)
            {
                if (item == null)
                    throw new ArgumentException("Puste wyposazenie w tresci gry.", nameof(equipment));
                RequireUniqueId(equipmentIds, item.Id, "wyposazenia");
                RequireName(item.Id, item.Name);
                foreach (string partId in item.RecipePartIds)
                    RequireReference(partIds, partId, item.Id, "skladnik przepisu");
                foreach (string partId in item.UpgradePartIds)
                {
                    RequireReference(partIds, partId, item.Id, "ulepszenie");
                    if (item.NeedsPart(partId))
                        throw new ArgumentException($"'{item.Id}': czesc '{partId}' jest w przepisie, wiec nie moze byc ulepszeniem.");
                }
            }
            foreach (ExpeditionEventDefinition expeditionEvent in ExpeditionEvents)
            {
                foreach (ExpeditionOptionDefinition option in expeditionEvent.Options)
                {
                    foreach (string equipmentId in option.EquipmentIds)
                        RequireReference(equipmentIds, equipmentId, $"{expeditionEvent.Id}/{option.Id}", "przedmiot");
                    RequireReference(partIds, option.UpgradePartId, $"{expeditionEvent.Id}/{option.Id}", "czesc");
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
                new PositionDefinition("lumber", "Wyrab", ResourceType.Wood, 6, pairBonus: 4, hasDeposit: true),
                new PositionDefinition("quarry", "Kamieniolom", ResourceType.Stone, 6, highDieMin: 5, highDieBonus: 2, hasDeposit: true)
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
                new StatusDefinition(StatusIds.Hunger, "Glod", true, dicePenalty: 1, durationDays: null, grantsProtection: false,
                    leadsToStatusId: StatusIds.Wounded, leadsAfterDays: 2,
                    description: "Za malo jedzenia wieczorem. Oslabia, a przeciagniety wyniszcza organizm."),
                // GDD 5.8: Pragnienie, większa szansa na chorobę (25% za wieczór, ROBOCZE).
                new StatusDefinition(StatusIds.Thirst, "Pragnienie", true, dicePenalty: 1, durationDays: null, grantsProtection: false,
                    causesStatusId: "sickness", causesChancePercent: 25,
                    description: "Za malo wody wieczorem. Brudna i skapa woda sprzyja chorobom."),
                // Ryzyko uprawy (praca przy ogniu): 1-2 dni bez uprawy.
                new StatusDefinition("burn", "Oparzenie", true, durationDays: 1, durationMaxDays: 2, blockedPositionIds: new[] { "farm" },
                    description: "Wypadek przy ogniu na uprawie. Poparzone dlonie musza odpoczac od pola."),
                // GDD 5.8: Zmęczenie: -1 kość, także w puli ekipy na wyprawie.
                new StatusDefinition(StatusIds.Fatigue, "Zmeczenie", true, dicePenalty: 1, restDaysToRemove: 1,
                    description: "Kilka dni pelnej pracy bez przerwy. Zmeczony popelnia bledy, takze w labiryncie."),
                new StatusDefinition(StatusIds.Exhaustion, "Silne zmeczenie", true, restDaysToRemove: 2, blocksAllWork: true,
                    familyId: StatusIds.Fatigue, level: 2,
                    description: "Zmeczenie bez odpoczynku przeszlo w wyczerpanie. Osoba nie da rady pracowac."),
                new StatusDefinition(StatusIds.Rested, "Wypoczety", false, durationDays: 1, negativeChancePercent: -50, rerolls: 1,
                    description: "Dzien odpoczynku i pelny posilek. Nazajutrz mniej wypadkow przy pracy."),
                new StatusDefinition(StatusIds.Skill, "Wprawa", false, durationDays: 1, pipBonus: 1,
                    description: "Dwa dni z rzedu przy tej samej pracy. Rece wiedza, co robic."),
                // Choroba (GDD 5.8; po Mroźnej nocy, Zatruciu, z Pragnienia): 3 dni, odpoczynek i opieka skracają o dzień.
                // Przeziębienie z GDD wchłonięte przez Chorobę (mniej statusów do nauczenia, ten sam skutek).
                new StatusDefinition("sickness", "Choroba", true, pipPenalty: 1, durationDays: 3, careShortensDays: 1,
                    restShortensDays: 1,
                    description: "Przeziebienie, zatrucie albo goraczka. Chory pracuje wolniej, dopoki nie wyzdrowieje."),
                // Konflikt: dwie zestresowane osoby (ConflictRules) nie pracują razem na jednym stanowisku przez 2 dni.
                new StatusDefinition(StatusIds.Conflict, "Konflikt", true, durationDays: 2, grantsProtection: false,
                    blocksWorkWithTarget: true,
                    description: "Klotnia dwojga zestresowanych osadnikow. Nie stana razem do jednej pracy."),
                // Z wypraw (GDD 5.8): Ranny goi się sam, opieka skraca o dzień, ale 2 dni bez opieki w osadzie
                // (ROBOCZE) = Ciężko ranny; Ciężko ranny goi się tylko pod opieką, 3 dni bez opieki = śmierć.
                // Obaj nie mogą iść na wyprawę.
                new StatusDefinition(StatusIds.Wounded, "Rana", true, dicePenalty: 1, durationDays: 6,
                    blocksExpedition: true, careShortensDays: 1, leadsToStatusId: StatusIds.SevereWound, leadsAfterDays: 2,
                    description: "Uraz z labiryntu albo z wyniszczenia glodem. Bez opieki rana sie pogarsza."),
                new StatusDefinition(StatusIds.SevereWound, "Ciezka rana", true, dicePenalty: 2, durationDays: 3,
                    blocksExpedition: true, requiresCare: true, familyId: StatusIds.Wounded, level: 2,
                    description: "Zaniedbana rana. Zagraza zyciu: bez codziennej opieki osoba umrze.")
            };

            // GDD 4.3: Ognisko (1 kość, 4 drewna, jedna na osadę): obniża stres każdego w osadzie, a w Mroźną noc chroni przed chorobą.
            var actions = new ActionDefinition[]
            {
                new ActionDefinition("campfire", "Ognisko", 1, ResourceType.Wood, 4, stressRelief: 15),
                // GDD 4.9: odpowiedzi na wydarzenia, dostępne tylko w ich dniu.
                new ActionDefinition("ration_water", "Racjonowanie", 1, availableDuringEventId: "drought", minDieValue: 4),
                new ActionDefinition("catch_rats", "Lapanie", 1, availableDuringEventId: "rats"),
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
                new SettlementEventDefinition("frost", "Mrozna noc", true, EventTiming.Announced, 3,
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
                new StartingSituationDefinition("barren_land", "Jalowa ziemia", "Ziemia ledwo rodzi, za to w korytarzach zostalo sporo rzeczy.",
                    "premie z progow na Uprawie o polowe mniejsze", "w strefach z czesciami o 1 czesc wiecej",
                    positionId: "farm", thresholdBonusPercent: 50, extraPartsPerSector: 1),
                new StartingSituationDefinition("shallow_well", "Plytka studnia", "Woda jest blisko, ale szybko znika. Trzeba myslec o zapasie od pierwszego dnia.",
                    "Susza wypada dwa razy czesciej", "Cysterna kosztuje o polowe mniej",
                    frequentEventId: "drought", eventWeightPercent: 200, cheaperUpgradeId: "cistern", upgradeCostPercent: 50),
                new StartingSituationDefinition("old_workshop", "Stary warsztat", "Po poprzedniej osadzie zostal stol, narzedzia i rysunek. Magazyn jest maly.",
                    "magazyn zywnosci i wody miesci tylko po 120", "od poczatku znacie jeden schemat przedmiotu",
                    knownItemSchematics: 1, foodWaterCapacity: 120),
                new StartingSituationDefinition("full_pantry", "Pelna spizarnia", "Jedzenia starczy na dlugo, ale kola juz sie obracaja.",
                    "labirynt zamyka sie o 2 dni wczesniej", "na start 120 zywnosci i 120 wody",
                    startingSupplies: 120, closingDaysChange: -2)
            };
        }

        public static WishDefinition[] CreatePrototypeWishes()
        {
            return new[]
            {
                new WishDefinition("see_landmark", "Zobaczyc {landmark}", "Dojsc z ekipa do {landmark}.", WishKind.SeeLandmark),
                new WishDefinition("reach_edge", "Zajrzec na skraj", "Dojsc z ekipa do trzeciego kregu.", WishKind.ReachEdge),
                new WishDefinition("safe_night", "Noc pod golym niebem", "Wrocic bez Rany z wyprawy z noclegiem.", WishKind.SafeNight),
                new WishDefinition("feast", "Uczta", "Zjesc dwa razy obfita porcje.", WishKind.Feast, 2),
                new WishDefinition("make_item", "Cos wlasnego", "Wytworzyc przedmiot w Warsztacie.", WishKind.MakeItem),
                new WishDefinition("finish_building", "Zostawic slad", "Polozyc kosc na Budowie w dniu, w ktorym ulepszenie bedzie gotowe.", WishKind.FinishBuilding),
                new WishDefinition("days_off", "Chwila spokoju", "Miec trzy dni wolne.", WishKind.DayOff, 3),
                new WishDefinition("lead_talk", "Byc potrzebnym", "Dwa razy poprowadzic Rozmowe.", WishKind.LeadTalk, 2)
            };
        }

        // Teksty ROBOCZE do akceptacji. Kartki można znaleźć w dowolnej kolejności, więc każda jest zrozumiała sama.
        public static DiaryPageDefinition[] CreatePrototypePages()
        {
            const string author = "Ola";
            return new[]
            {
                new DiaryPageDefinition(Landmark.Camp, 1,
                    "Weszlismy wczoraj w siedem osob. Rano bramy juz nie bylo, tylko sciana. Rozbilismy oboz tutaj, bo nikt nie chcial isc dalej po ciemku.\n"
                    + "Darek mowi, ze to na pare dni. Jedzenia mamy tez na pare dni.\n"
                    + "{clue}\n"
                    + "Zostawiamy tu namiot i idziemy szukac wody.", author),
                new DiaryPageDefinition(Landmark.Spring, 3,
                    "Jest woda. Leci prosto ze sciany, czysta i zimna, jakby ktos ja tu doprowadzil.\n"
                    + "Przenosimy sie na plac w srodku. Sa tam stare grzadki i studnia, wiec ktos mieszkal tu przed nami. Nie wiemy, co sie z nim stalo.\n"
                    + "{clue}\n"
                    + "Marta pierwszy raz od trzech dni sie smiala.", author),
                new DiaryPageDefinition(Landmark.Statue, 12,
                    "Marta twierdzi, ze posag patrzy na nas inaczej niz wczoraj. Zmierzylismy: caly krag przesunal sie o dwa kroki. To nie sa sciany. To sa kola.\n"
                    + "{clue}\n"
                    + "Darek chce wyjac czesc z mechanizmu od razu. Prosilam, zeby poczekal, az znajdziemy droge na zewnatrz.", author),
                new DiaryPageDefinition(Landmark.Obelisk, 19,
                    "Darek nie poczekal. Wyjal czesc w nocy i przyniosl ja do osady jak trofeum. Rano droga do Zrodla byla zamknieta.\n"
                    + "Na obelisku sa naciecia, jedno na kazdy dzien. Naliczylam ich ponad trzydziesci, potem kamien jest gladki.\n"
                    + "{clue}\n"
                    + "Od dzis tez odliczamy.", author),
                new DiaryPageDefinition(Landmark.Collapse, 27,
                    "Zostalo nas czworo. Znalezlismy brame, ale kola zamknely korytarz, a strop runal, zanim zdazylismy przejsc.\n"
                    + "Kto to czyta, niech zrobi odwrotnie niz my: najpierw droga na zewnatrz, dopiero potem mechanizm.\n"
                    + "{clue}\n"
                    + "Probujemy jeszcze raz, druga strona. Zeszyt zostawiam po kartce, zeby ktos go znalazl.", author)
            };
        }

        public static SettlementUpgradeDefinition[] CreatePrototypeSettlementUpgrades()
        {
            return new[]
            {
                new SettlementUpgradeDefinition("better_farm", "Lepsza Uprawa",
                    "Nawozona ziemia i rowne grzadki. Oplaca sie, gdy czesto dobijasz do progow.", 20, 10, "farm", 6),
                new SettlementUpgradeDefinition("deeper_well", "Glebsza Studnia",
                    "Studnia siega nizej, wiec woda szybciej naplywa. Oplaca sie, gdy czesto dobijasz do progow.", 10, 20, "well", 6),
                new SettlementUpgradeDefinition("rest_corner", "Kat do odpoczynku",
                    "Zaciszne miejsce z daleka od pracy. Kto ma dzien wolny, szybciej dochodzi do siebie. Oplaca sie, gdy na wyprawy chodza wciaz te same osoby.", 10, 10, restStressRelief: 30, restedExtraDays: 1, restDaysReduction: 1),
                new SettlementUpgradeDefinition("granary", "Spichlerz",
                    "Suche, szczelne miejsce na zapasy. Oplaca sie, gdy trzymasz duzo jedzenia.", 20, 10,
                    storageResource: ResourceType.Food, storageBonus: 50, spoilagePercent: 50, immuneEventIds: new[] { "rats", "poisoning" }),
                new SettlementUpgradeDefinition("cistern", "Cysterna",
                    "Kamienny zbiornik na deszczowke. Oplaca sie, gdy grozi susza.", 10, 20,
                    storageResource: ResourceType.Water, storageBonus: 50, softenedEventId: "drought", softenPercent: 50),
                new SettlementUpgradeDefinition("stove", "Piec",
                    "Trzyma cieplo cala noc, a popiol uzyznia ziemie na uprawie. Oplaca sie w dlugiej grze, gdy noce sa coraz zimniejsze.", 10, 20,
                    immuneEventIds: new[] { "frost" }, upkeepPositionId: "farm", upkeepReduction: 1)
            };
        }

        // GDD 4.10: części i ich działanie jako ulepszenie. Żarówka i Hak działają w zdarzeniach (Ciemny korytarz, Rozpadlina).
        public static PartDefinition[] CreatePrototypeParts()
        {
            return new[]
            {
                new PartDefinition("bulb", "Zarowka", "Mala, ale swieci mocno. Dolozona do przedmiotu oswietla droge."),
                new PartDefinition("wire", "Drut", "Wiaze czesci tak, ze da sie je potem rozlaczyc.", returnsRecipePart: true),
                new PartDefinition("glass", "Szklo", "Czysta soczewka. Widac przez nia, co jest dalej.", revealsSurprises: true),
                new PartDefinition("spring", "Sprezyna", "Napina sie i oddaje sile, wiec praca idzie szybciej.", extraTime: 1),
                new PartDefinition("cloth", "Plotno", "Miekki, mocny material. Z nim wszystko lezy wygodniej.", stressReliefPerDay: 5),
                new PartDefinition("hook", "Hak", "Trzyma sie krawedzi i skal."),
                new PartDefinition("strap", "Pasek", "Przypina przedmiot do ubrania, wiec nikt nie musi go niesc.", freesCrewSlot: true),
                new PartDefinition("plate", "Blacha", "Wzmacnia to, co sie zuzywa.", extraUses: 1)
            };
        }

        // GDD 4.10: przepis (dwie części i surowiec), dozwolone ulepszenia i działanie poza zdarzeniami. Liczby ROBOCZE.
        public static EquipmentDefinition[] CreatePrototypeEquipment()
        {
            const ResourceType Wood = ResourceType.Wood;
            const ResourceType Stone = ResourceType.Stone;
            return new[]
            {
                Item("lantern", "Latarka", "Oswietla droge, wiec ekipa idzie szybciej.",
                    "bulb", "wire", Wood, ("glass", "skupia swiatlo"), ("plate", "obudowa"), ("strap", "czolowka"), extraTime: 4),
                Item("lamp", "Latarnia", "Swieci cala noc.",
                    "bulb", "glass", Stone, ("plate", "obudowa"), ("wire", "uchwyt"), ("cloth", "spokojne swiatlo")),
                Item("rope", "Lina", "Pozwala przejsc gora i nad przepascia.",
                    "wire", "hook", Wood, ("cloth", "pewny chwyt"), ("strap", "uprzaz"), ("spring", "napinacz")),
                Item("crowbar", "Lom", "Podwaza ciezkie rzeczy.",
                    "plate", "hook", Stone, ("spring", "mocniejsza dzwignia"), ("cloth", "owiniety uchwyt"), ("strap", "przy pasie")),
                Item("brace", "Rozporka", "Podpiera strop i trzyma sciany.",
                    "spring", "hook", Wood, ("plate", "mocne stopy"), ("wire", "rozbieralna rama"), ("cloth", "nic nie trzeszczy")),
                Item("lockpick", "Wytrych", "Otwiera zamki bez halasu.",
                    "wire", "spring", Stone, ("bulb", "widac wnetrze zamka"), ("plate", "twardszy grot"), ("cloth", "cicha praca")),
                Item("compass", "Kompas", "Pokazuje kierunek w plataninie korytarzy.",
                    "glass", "wire", Stone, ("plate", "koperta"), ("strap", "na nadgarstku"), ("bulb", "podswietlana tarcza")),
                Item("decoy", "Wabik", "Halasem odciaga stworzenia.",
                    "spring", "plate", Wood, ("wire", "rozbieralna obudowa"), ("bulb", "blyska"), ("strap", "przy pasie")),
                Item("crossbow", "Kusza", "Odstrasza stworzenia z daleka.",
                    "spring", "strap", Wood, ("hook", "belt z lina"), ("glass", "celownik"), ("plate", "okute loze")),
                Item("pads", "Ochraniacze", "Oslaniaja przed urazem.",
                    "plate", "strap", Stone, ("cloth", "miekka podszewka"), ("spring", "lzejszy krok"), ("hook", "raki"), stopsWound: true),
                Item("fieldkit", "Apteczka polowa", "Pozwala opatrzyc rannego na miejscu.",
                    "cloth", "glass", Wood, ("strap", "torba przy pasie"), ("plate", "pudelko"), ("wire", "szyny do odzyskania")),
                Item("hammock", "Hamak", "Daje sie w nim spac nawet w labiryncie.",
                    "cloth", "hook", Wood, ("wire", "zdejmowane linki"), ("strap", "zwiniety na plecach"), ("spring", "szybkie rozwieszanie"), nightRest: true),
                Item("backpack", "Plecak", "Ekipa uniesie wiecej.",
                    "cloth", "strap", Wood, ("hook", "sprzet wspinaczkowy"), ("wire", "rozbieralny stelaz"), ("plate", "okute dno"), lootPercent: 50),
                Item("spyglass", "Luneta", "Widac przez nia sasiednie strefy.",
                    "glass", "plate", Wood, ("wire", "rozbieralny statyw"), ("strap", "na szyi"), ("spring", "skladana tuba"), scoutsNeighbours: true)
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
                    "Korytarz sie rozgalezia. Znane przejscie jest dluzsze, nieznane moze byc skrotem.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("shortcut", "Zbadac skrot", "Ktos idzie przodem w nieznane.",
                            new ExpeditionEffect("{name} znajduje skrot (-1 czasu).", timeCost: -1), 15, "tracker"),
                        WithItem("compass", "Sprawdzic Kompas", "Kompas pokaze, ktory korytarz prowadzi do celu.",
                            new ExpeditionEffect("{item} wskazuje skrot (-1 czasu).", timeCost: -1), null, "compass"),
                        new ExpeditionOptionDefinition("long", "Dluzsza droga", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa poszla dluzsza droga (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("back", "Zawrocic", "Misja przerwana: strefa zostanie niezmapowana.",
                            new ExpeditionEffect("Ekipa zawrocila.", turnBack: true))
                    }, ExpeditionEventCondition.MappingMission, weight: 3),
                new ExpeditionEventDefinition("trap", "Pulapka",
                    "Na drodze naciagnieta linka i luzne kamienie nad glowa.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("disarm", "Rozbroic", "Mechanizm da sie rozebrac na czesci.",
                            new ExpeditionEffect("{name} rozbraja pulapke. Znaleziona czesc: {part}.", findParts: 1), "sapper"),
                        ByMember("run", "Przebiec pierwszy", "Ktos uruchamia pulapke i ucieka spod kamieni.",
                            new ExpeditionEffect("{name} przebiega pod kamieniami. Droga wolna."), 20),
                        WithItem("rope", "Przejsc po linie", "Lina omija pulapke gora.",
                            new ExpeditionEffect("Ekipa przeszla nad pulapka po linie."), null, "rope"),
                        new ExpeditionOptionDefinition("around", "Obejsc", "Kosztuje czas.",
                            new ExpeditionEffect("Obejscie zajelo czas (+3).", timeCost: 3))
                    }, weight: 2, weightPerThreat: 1),
                new ExpeditionEventDefinition("chest", "Skrzynia",
                    "W bocznej niszy stoi zamknieta skrzynia.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("pick", "Otworzyc zamek", "Zamek moze miec zabezpieczenie.",
                            new ExpeditionEffect("{name} otwiera zamek (+25% lupu).", bonusLootPercent: 25), 15, "sapper"),
                        WithItem("lockpick", "Uzyc Wytrycha", "Zamek otworzy sie bez ryzyka.",
                            new ExpeditionEffect("{item} otwiera zamek (+25% lupu).", bonusLootPercent: 25), null, "lockpick"),
                        new ExpeditionOptionDefinition("together", "Podniesc razem", "Wieko jest ciezkie: potrzeba trzech osob.",
                            new ExpeditionEffect("Ekipa podniosla wieko (+25% lupu).", bonusLootPercent: 25), minCrew: 3),
                        new ExpeditionOptionDefinition("careful", "Otworzyc ostroznie", "Kosztuje czas.",
                            new ExpeditionEffect("Skrzynia otwarta (+25% lupu, +2 czasu).", timeCost: 2, bonusLootPercent: 25)),
                        new ExpeditionOptionDefinition("skip", "Zostawic", "Bez straty czasu i bez lupu.",
                            new ExpeditionEffect("Ekipa zostawila skrzynie."))
                    }, ExpeditionEventCondition.GatheringMission, weight: 3),
                // Znaleziska (GDD 6.3, 7.4): surowiec prosto do magazynu po powrocie, za osobę albo za czas.
                Find("woodpile", "Sterta drewna", "Pod sciana lezy sterta suchych desek i patykow.", ResourceType.Wood, 8, "drewna", 1),
                Find("spring", "Zrodlo wody", "Ze szczeliny w scianie saczy sie czysta woda.", ResourceType.Water, 15, "wody", 2),
                Find("stash", "Porzucony zapas", "W niszy ktos zostawil worek z suszonym jedzeniem.", ResourceType.Food, 12, "zywnosci", 2),
                Find("medkit", "Apteczka", "Pod gruzem widac pogieta apteczke.", ResourceType.Medicine, 2, "lekow", 1),
                // GDD 7.4 Ślad: wskazówka o Komorze albo Wyjściu (ClueSystem).
                new ExpeditionEventDefinition("trail", "Slad",
                    "Na scianie ktos wyryl strzalki i znaki. Moga prowadzic do mechanizmu albo do wyjscia.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("read", "Pojsc za znakami", "Daje wskazowke, gdzie lezy Komora albo Wyjscie.",
                            new ExpeditionEffect("{name} odczytuje znaki.", givesClue: true), 10, "tracker"),
                        new ExpeditionOptionDefinition("follow", "Zbadac slad razem", "Daje wskazowke, gdzie lezy Komora albo Wyjscie. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa zbadala znaki (+1 czasu).", timeCost: 1, givesClue: true)),
                        new ExpeditionOptionDefinition("ignore", "Isc dalej", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa minela znaki."))
                    }, ExpeditionEventCondition.MappingMission, weight: 2),
                // GDD 7.4, 4.10: dwa schematy do wyboru (SchematicSystem), ekipa zabiera jeden.
                new ExpeditionEventDefinition("stash_schematic", "Skrytka rzemieslnika",
                    "W scianie jest skrytka, a w niej dwa rysunki. Kruchy papier: ekipa zabierze jeden.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("quick1", "Szybko: {schematic}", "Ktos siega do srodka, nie sprawdzajac zabezpieczen.",
                            new ExpeditionEffect("{name} wyciaga schemat: {schematic}.", schematicOffer: 1), 10, "sapper"),
                        ByMember("quick2", "Szybko: {schematic}", "Ktos siega do srodka, nie sprawdzajac zabezpieczen.",
                            new ExpeditionEffect("{name} wyciaga schemat: {schematic}.", schematicOffer: 2), 10, "sapper"),
                        new ExpeditionOptionDefinition("calm1", "Bez pospiechu: {schematic}", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa wyjmuje schemat: {schematic} (+1 czasu).", timeCost: 1, schematicOffer: 1)),
                        new ExpeditionOptionDefinition("calm2", "Bez pospiechu: {schematic}", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa wyjmuje schemat: {schematic} (+1 czasu).", timeCost: 1, schematicOffer: 2)),
                        new ExpeditionOptionDefinition("skip", "Zostawic", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa zostawila skrytke."))
                    }, ExpeditionEventCondition.ReturningMission, weight: 1),
                // GDD 7.4: Zawalony korytarz i Dzikie stworzenie dopiero od średniego zagrożenia, Zgubiona droga wszędzie.
                new ExpeditionEventDefinition("collapse", "Zawalony korytarz",
                    "Strop sie osunal i zasypal przejscie.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("squeeze", "Przecisnac sie", "Ktos przeciska sie pod stropem i odrzuca gruz z drugiej strony.",
                            new ExpeditionEffect("{name} otwiera przejscie od drugiej strony."), 25, "agile"),
                        WithItem("lever", "Podwazyc gruz", "Wystarczy Lom albo Rozporka.",
                            new ExpeditionEffect("{item} podnosi strop. Droga wolna."), null, "crowbar", "brace"),
                        new ExpeditionOptionDefinition("together", "Odgruzowac razem", "Trzy osoby uporaja sie z tym szybciej.",
                            new ExpeditionEffect("Ekipa razem odgruzowala przejscie (+1 czasu).", timeCost: 1), minCrew: 3),
                        new ExpeditionOptionDefinition("clear", "Oczyscic", "Kosztuje duzo czasu.",
                            new ExpeditionEffect("Ekipa odgruzowala przejscie (+4 czasu).", timeCost: 4)),
                        new ExpeditionOptionDefinition("back", "Zawrocic", "Misja przerwana: bez mapy i lupu.",
                            new ExpeditionEffect("Ekipa zawrocila.", turnBack: true))
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("creature", "Dzikie stworzenie",
                    "Z ciemnosci dobiega warczenie. Cos idzie za ekipa.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("hunt", "Upolowac", "Mieso trafi do magazynu.",
                            new ExpeditionEffect("{name} upolowuje stworzenie (+10 zywnosci).", findResource: ResourceType.Food, findAmount: 10), "tough"),
                        ByMember("lure", "Odciagnac", "Ktos halasuje i odciaga stworzenie od ekipy.",
                            new ExpeditionEffect("{name} odciaga stworzenie i wraca."), 25),
                        WithItem("shoot", "Strzelic z Kuszy", "Mieso trafi do magazynu.",
                            new ExpeditionEffect("{item} trafia stworzenie (+10 zywnosci).", findResource: ResourceType.Food, findAmount: 10), null, "crossbow"),
                        WithItem("decoy", "Podlozyc Wabik", "Halas odciagnie stworzenie.",
                            new ExpeditionEffect("{item} halasuje w bocznym korytarzu. Droga wolna."), null, "decoy"),
                        new ExpeditionOptionDefinition("wait", "Przeczekac", "Kosztuje czas.",
                            new ExpeditionEffect("Stworzenie w koncu odeszlo (+3 czasu).", timeCost: 3)),
                        new ExpeditionOptionDefinition("push", "Przedrzec sie", "Bez straty czasu, ale ktos zostanie ranny.",
                            new ExpeditionEffect("Stworzenie zaatakowalo: {name} z rana.", woundsMember: true))
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("lost", "Zgubiona droga",
                    "Korytarze wygladaja tak samo. Ekipa nie jest pewna, ktoredy dalej.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("search", "Poszukac drogi", "Ktos sam sprawdza korytarze.",
                            new ExpeditionEffect("{name} odnajduje droge."), 20, "tracker"),
                        WithItem("compass", "Sprawdzic Kompas", "Kompas pokaze kierunek.",
                            new ExpeditionEffect("{item} wskazuje droge."), null, "compass"),
                        new ExpeditionOptionDefinition("mark", "Znaczyc droge", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa szla powoli, znaczac sciany (+3 czasu).", timeCost: 3)),
                        new ExpeditionOptionDefinition("back", "Wracac po sladach", "Misja przerwana: bez mapy i lupu.",
                            new ExpeditionEffect("Ekipa wrocila po wlasnych sladach.", turnBack: true))
                    }, weight: 2, weightPerThreat: 1),
                new ExpeditionEventDefinition("chasm", "Rozpadlina",
                    "Podloga peka w poprzek korytarza. Na dnie slychac wode.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("descend", "Zejsc na dno", "Woda trafi do magazynu.",
                            new ExpeditionEffect("{name} schodzi na dno i nabiera wody (+10 wody).", findResource: ResourceType.Water, findAmount: 10), "agile"),
                        ByMember("jump", "Przeskoczyc pierwszy", "Ktos skacze i pomaga reszcie przejsc.",
                            new ExpeditionEffect("{name} przeskakuje i przeprowadza reszte."), 20),
                        WithItem("rope", "Przejsc po linie", "Wystarczy Lina albo przedmiot z hakiem.",
                            new ExpeditionEffect("{item} utrzymuje ekipe nad rozpadlina."), "hook", "rope"),
                        new ExpeditionOptionDefinition("around", "Obejsc", "Kosztuje czas.",
                            new ExpeditionEffect("Obejscie zajelo czas (+3).", timeCost: 3))
                    }, weight: 2, weightPerThreat: 1),
                new ExpeditionEventDefinition("nest", "Gniazdo",
                    "Korytarz zagradza wielkie gniazdo z galezi. Cos w nim spi.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("scare", "Przepedzic", "Galezie z gniazda trafia do magazynu.",
                            new ExpeditionEffect("{name} przepedza stado i rozbiera gniazdo (+8 drewna).", findResource: ResourceType.Wood, findAmount: 8), "tough"),
                        ByMember("guard", "Oslaniac przejscie", "Ktos stoi przy gniezdzie, az reszta przejdzie.",
                            new ExpeditionEffect("{name} oslania ekipe. Nic sie nie obudzilo."), 20),
                        WithItem("decoy", "Podlozyc Wabik", "Halas odciagnie stado.",
                            new ExpeditionEffect("{item} halasuje w bocznym korytarzu. Gniazdo puste."), null, "decoy"),
                        new ExpeditionOptionDefinition("sneak", "Przekrasc sie", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa przeszla na palcach (+3 czasu).", timeCost: 3)),
                        new ExpeditionOptionDefinition("push", "Przebiec obok", "Bez straty czasu, ale ktos zostanie ranny.",
                            new ExpeditionEffect("Stado sie obudzilo: {name} z rana.", woundsMember: true))
                    }, weight: 2, weightPerThreat: 1),
                new ExpeditionEventDefinition("vault", "Zamkniete wrota",
                    "Przejscie zamykaja kute wrota z zardzewialym zamkiem.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("unlock", "Otworzyc zamek", "Za wrotami jest schowek z lekami.",
                            new ExpeditionEffect("{name} otwiera wrota i schowek za nimi (+2 lekow).", findResource: ResourceType.Medicine, findAmount: 2), "sapper"),
                        ByMember("force", "Wywazyc", "Ktos podwaza skrzydlo z zawiasow.",
                            new ExpeditionEffect("{name} podwaza skrzydlo. Droga wolna."), 25),
                        WithItem("tool", "Uzyc narzedzia", "Wystarczy Lom albo Wytrych.",
                            new ExpeditionEffect("{item} otwiera wrota. Droga wolna."), null, "crowbar", "lockpick"),
                        new ExpeditionOptionDefinition("together", "Wywazyc razem", "Trzy osoby uporaja sie z tym szybciej.",
                            new ExpeditionEffect("Ekipa razem wywazyla wrota (+1 czasu).", timeCost: 1), minCrew: 3),
                        new ExpeditionOptionDefinition("around", "Szukac obejscia", "Kosztuje duzo czasu.",
                            new ExpeditionEffect("Obejscie zajelo czas (+4).", timeCost: 4))
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("dark", "Ciemny korytarz",
                    "Swiatlo tu nie siega. Slychac tylko echo krokow.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByExpert("sense", "Isc za echem", "Tropiciel znajdzie krotsza droge.",
                            new ExpeditionEffect("{name} idzie za echem i znajduje skrot (-1 czasu).", timeCost: -1), "tracker"),
                        ByMember("lead", "Poprowadzic po omacku", "Ktos idzie pierwszy z reka na scianie.",
                            new ExpeditionEffect("{name} przeprowadza ekipe po omacku."), 25),
                        WithItem("lantern", "Poswiecic", "Wystarczy Latarka albo przedmiot z zarowka. Raz na wyprawe.",
                            new ExpeditionEffect("{item} oswietla korytarz. Droga wolna."), "bulb", "lantern"),
                        new ExpeditionOptionDefinition("slow", "Isc powoli", "Kosztuje czas.",
                            new ExpeditionEffect("Ekipa szla krok za krokiem (+3 czasu).", timeCost: 3))
                    }, weight: 0, weightPerThreat: 2),
                // Tylko droga całej osady do Wyjścia.
                new ExpeditionEventDefinition("walls", "Ruchome sciany",
                    "Sciany korytarza zaczynaja sie zsuwac. Nie wszyscy jeszcze przeszli.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("hold", "Zaprzec sciany", "Ktos trzyma sciany, az wszyscy przejda.",
                            new ExpeditionEffect("{name} trzyma sciany, az wszyscy przechodza."), 25, "tough"),
                        WithItem("brace", "Wstawic Rozporke", "Rozporka utrzyma sciany.",
                            new ExpeditionEffect("{item} trzyma sciany. Wszyscy przeszli."), null, "brace"),
                        new ExpeditionOptionDefinition("around", "Szukac innego przejscia", "Kosztuje czas.",
                            new ExpeditionEffect("Osada obeszla zamkniety korytarz (+3 czasu).", timeCost: 3)),
                        new ExpeditionOptionDefinition("squeeze", "Przecisnac sie", "Bez straty czasu, ale ktos zostanie ranny.",
                            new ExpeditionEffect("Sciana przygniotla jedna osobe: {name} z rana.", woundsMember: true))
                    }, ExpeditionEventCondition.EscapeMission, weight: 4),
                new ExpeditionEventDefinition("weary", "Osada opada z sil",
                    "Bagaze ciaza, a kolumna sie rozciaga. Ktos zostaje z tylu.",
                    ExpeditionEventKind.Random, new[]
                    {
                        ByMember("cheer", "Dodac otuchy", "Ktos idzie na koncu i pilnuje, zeby nikt nie zostal.",
                            new ExpeditionEffect("{name} prowadzi maruderow. Kolumna idzie rowno."), 20, "caretaker"),
                        new ExpeditionOptionDefinition("rest", "Odpoczac", "Kosztuje czas.",
                            new ExpeditionEffect("Osada zlapala oddech (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("hurry", "Popedzac", "Bez straty czasu, ale ktos zostanie ranny.",
                            new ExpeditionEffect("Zmeczona osoba upadla: {name} z rana.", woundsMember: true))
                    }, ExpeditionEventCondition.EscapeMission, weight: 4),
                // Kulminacja ucieczki: cała osada rzuca kośćmi (pięć osób: 15 kości, średnio 52 oczka). Stres 50%+ odbiera oczka.
                new ExpeditionEventDefinition("gate", "Zardzewiala brama",
                    "Droge do Wyjscia zagradza ciezka brama z przeciwwaga.",
                    ExpeditionEventKind.FinalGate, new[]
                    {
                        new ExpeditionOptionDefinition("lever", "Uruchomic przeciwwage", "Trzeba trafic we wlasciwy moment.",
                            new ExpeditionEffect("Przeciwwaga podniosla brame."), DiceRequirement.Pair(6)),
                        new ExpeditionOptionDefinition("lift", "Podniesc brame", "Twardziel w osadzie obniza wymaganie.",
                            new ExpeditionEffect("Osada razem podniosla brame."), DiceRequirement.Sum(55), traitId: "tough", traitPips: 5),
                        new ExpeditionOptionDefinition("dismantle", "Rozebrac zawiasy", "Bez kosci, ale kosztuje czas.",
                            new ExpeditionEffect("Brama rozebrana (+4 czasu).", timeCost: 4))
                    }),
                new ExpeditionEventDefinition("wounded", "Ranny czlonek ekipy",
                    "{name} ma rane. Ciezka rana bez opieki w osadzie zabija po 3 dniach.",
                    ExpeditionEventKind.WoundedMember, new[]
                    {
                        ByMember("bandage", "Opatrzyc w marszu", "Ktos z ekipy zajmuje sie rannym.",
                            new ExpeditionEffect("Rana opatrzona w marszu."), 10, "caretaker"),
                        WithItem("fieldkit", "Uzyc Apteczki polowej", "Opatrunek bez zwalniania marszu.",
                            new ExpeditionEffect("Rana opatrzona ({item})."), null, "fieldkit"),
                        new ExpeditionOptionDefinition("dress", "Opatrzyc spokojnie", "Kosztuje czas.",
                            new ExpeditionEffect("Rana opatrzona (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("continue", "Isc dalej mimo rany", "Bez straty czasu, ale rana sie pogorszy.",
                            new ExpeditionEffect("Rana sie pogorszyla: {name} ma ciezka rane.", worsensWound: true)),
                        new ExpeditionOptionDefinition("back", "Zawrocic", "Misja przerwana: bez mapy i lupu.",
                            new ExpeditionEffect("Ekipa zawrocila z rannym.", turnBack: true))
                    }),
                new ExpeditionEventDefinition("nightfall", "Zapada noc",
                    "Czas misji sie skonczyl, a ekipa jest jeszcze w labiryncie.",
                    ExpeditionEventKind.Nightfall, new[]
                    {
                        ByMember("dark", "Poprowadzic po ciemku", "Ekipa dojdzie jeszcze dzis.",
                            new ExpeditionEffect("{name} prowadzi ekipe po ciemku."), 30, "tracker"),
                        WithItem("lamp", "Zapalic Latarnie", "Ekipa dojdzie jeszcze dzis, bez stresu i ran.",
                            new ExpeditionEffect("{item} oswietla droge. Ekipa idzie dalej."), null, "lamp"),
                        new ExpeditionOptionDefinition("camp", "Nocowac", "Ekipa dojdzie jutro wieczorem. Noc daje Zmeczenie i stres, zjada zapasy.",
                            new ExpeditionEffect("Ekipa rozbila oboz, ruszy dalej jutro.", staysNight: true)),
                        new ExpeditionOptionDefinition("blind", "Isc na oslep", "Ekipa dojdzie dzis, ale ktos zostanie ranny.",
                            new ExpeditionEffect("Potkniecie w ciemnosci: {name} z rana.", woundsMember: true))
                    }),
                // GDD 8.1, druga kulminacja: element ucieczki. Trzy osoby rzucą średnio 31 oczek, dwie 21.
                new ExpeditionEventDefinition("chamber", "Komora mechanizmu",
                    "Ekipa dotarla do komory ze starym mechanizmem. W jego wnetrzu tkwi element potrzebny do ucieczki.",
                    ExpeditionEventKind.MechanismChamber, new[]
                    {
                        new ExpeditionOptionDefinition("skill", "Wyjac sprawnie", "Element trafi do osady po powrocie ekipy. Saper w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Ekipa sprawnie wyjela element z mechanizmu.", takesElement: true), DiceRequirement.Sum(24), traitId: "sapper", traitPips: 6),
                        new ExpeditionOptionDefinition("take", "Rozebrac mechanizm", "Bez kosci, ale kosztuje czas. Element trafi do osady po powrocie ekipy.",
                            new ExpeditionEffect("Ekipa rozebrala mechanizm i wyjela element (+4 czasu).", timeCost: 4, takesElement: true)),
                        new ExpeditionOptionDefinition("later", "Wrocic po niego pozniej", "Bez straty czasu. Komora zostaje na mapie.",
                            new ExpeditionEffect("Ekipa zostawila mechanizm na pozniej."))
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
                ByMember("quick", "Zabrac po drodze", "Znalezisko trafi do magazynu po powrocie.",
                    new ExpeditionEffect($"{{name}} zabiera znalezisko (+{amount} {resourceWord}).", findResource: resource, findAmount: amount), 10, "agile"),
                new ExpeditionOptionDefinition("take", "Zabrac bez pospiechu", "Znalezisko trafi do magazynu po powrocie. Kosztuje czas.",
                    new ExpeditionEffect($"Ekipa zabrala znalezisko (+{amount} {resourceWord}, +1 czasu).", timeCost: 1, findResource: resource, findAmount: amount)),
                new ExpeditionOptionDefinition("leave", "Zostawic", "Bez straty czasu.", new ExpeditionEffect("Ekipa zostawila znalezisko."))
            }, ExpeditionEventCondition.ReturningMission, weight: weight);
        }
    }
}
