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

        // Sprawdza treść od razu przy tworzeniu: błąd w assecie (puste pole, powtórzone id)
        // ma wyjść na starcie gry, a nie jako dziwne zachowanie w środku rozgrywki.
        public GameContent(IReadOnlyList<TraitDefinition> traits,
            IReadOnlyList<PositionDefinition> positions,
            IReadOnlyList<string> residentNames,
            IReadOnlyList<StatusDefinition> statuses = null,
            IReadOnlyList<ActionDefinition> actions = null,
            IReadOnlyList<SettlementEventDefinition> events = null,
            IReadOnlyList<ExpeditionEventDefinition> expeditionEvents = null,
            IReadOnlyList<EquipmentDefinition> equipment = null)
        {
            Traits = traits ?? throw new ArgumentNullException(nameof(traits));
            Positions = positions ?? throw new ArgumentNullException(nameof(positions));
            ResidentNames = residentNames ?? throw new ArgumentNullException(nameof(residentNames));
            Statuses = statuses ?? new StatusDefinition[0];
            Actions = actions ?? new ActionDefinition[0];
            Events = events ?? new SettlementEventDefinition[0];
            ExpeditionEvents = expeditionEvents ?? new ExpeditionEventDefinition[0];
            Equipment = equipment ?? new EquipmentDefinition[0];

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
                RequireReference(statusIds, settlementEvent.StartStatusId, settlementEvent.Id, "status startowy");
                RequireReference(statusIds, settlementEvent.NightStatusId, settlementEvent.Id, "status nocny");
                RequireReference(actionIds, settlementEvent.CounterActionId, settlementEvent.Id, "czynnosc przeciwdzialajaca");
            }
            foreach (ActionDefinition action in Actions)
                RequireReference(eventIds, action.AvailableDuringEventId, action.Id, "wydarzenie");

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

            var equipmentIds = new HashSet<string>();
            foreach (EquipmentDefinition item in Equipment)
            {
                if (item == null)
                    throw new ArgumentException("Puste wyposazenie w tresci gry.", nameof(equipment));
                RequireUniqueId(equipmentIds, item.Id, "wyposazenia");
                RequireName(item.Id, item.Name);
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
                new TraitDefinition("farmer", "Rolnik", TraitDomain.Production, foodPipBonus: 1),
                new TraitDefinition("waterbearer", "Wodonosz", TraitDomain.Production, waterPipBonus: 1),
                new TraitDefinition("handyman", "Majsterkowicz", TraitDomain.Construction, workshopPipBonus: 1),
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
                    description: "Dzien odpoczynku i pelny posilek. Jutro mniej wypadkow przy pracy."),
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
                new StatusDefinition(StatusIds.Wounded, "Rana", true, dicePenalty: 1, durationDays: 3,
                    blocksExpedition: true, careShortensDays: 1, leadsToStatusId: StatusIds.SevereWound, leadsAfterDays: 2,
                    description: "Uraz z labiryntu albo z wyniszczenia glodem. Bez opieki rana sie pogarsza."),
                new StatusDefinition(StatusIds.SevereWound, "Ciezka rana", true, dicePenalty: 2, durationDays: 3,
                    blocksExpedition: true, requiresCare: true, familyId: StatusIds.Wounded, level: 2,
                    description: "Zaniedbana rana. Zagraza zyciu: bez codziennej opieki osoba umrze.")
            };

            // GDD 4.3: Ognisko to czynność dostępna przy Mroźnej nocy (1 kość, 4 drewna), jedna na osadę; obniża też stres każdego w osadzie.
            var actions = new ActionDefinition[]
            {
                new ActionDefinition("campfire", "Ognisko", 1, ResourceType.Wood, 4, availableDuringEventId: "frost", stressRelief: 1),
                // GDD 4.6: 1 kość opieki (4+) na rannego dziennie; dostępna, gdy ktoś w osadzie jest ranny.
                new ActionDefinition("care", "Opieka", 1, kind: ActionKind.Care, minDieValue: 4),
                // Prototyp 2.0, Etap 4: części i dobra kość dają jeden przedmiot na wyprawę dziennie. Koszt ROBOCZY.
                new ActionDefinition("workshop", "Warsztat", 1, ResourceType.Parts, 4, kind: ActionKind.Workshop, minDieValue: 4)
            };

            // GDD 4.9, zestaw prototypu (bez Pożaru, Burzy, Epidemii i Wędrowca: wymagają budynków lub namiotów).
            // Wagi: niewarunkowe niezapowiedziane (Dobre zbiory) rzadsze.
            var events = new SettlementEventDefinition[]
            {
                new SettlementEventDefinition("frost", "Mrozna noc", true, EventTiming.Announced, 3,
                    nightStatusId: "sickness", nightStatusChancePercent: 50, counterActionId: "campfire"),
                new SettlementEventDefinition("drought", "Susza", true, EventTiming.Announced, 2,
                    durationDays: 2, durationMaxDays: 3, waterProductionPercent: -50, waterConsumptionPercent: 50),
                new SettlementEventDefinition("rats", "Szczury", true, EventTiming.Immediate, 3,
                    EventCondition.FoodStorageNearlyFull, foodLossPercent: 20),
                new SettlementEventDefinition("poisoning", "Zatrucie", true, EventTiming.Immediate, 3,
                    EventCondition.FoodSpoiledOrWaterMissing, startStatusId: "sickness", startStatusCount: 2),
                new SettlementEventDefinition("harvest", "Dobre zbiory", false, EventTiming.Immediate, 1,
                    foodProductionPercent: 25)
            };

            // Prototyp 2.0, Etap 4: przedmioty z warsztatu, zużywane po jednej wyprawie. Liczby ROBOCZE.
            var equipment = new EquipmentDefinition[]
            {
                new EquipmentDefinition("lantern", "Latarka", extraTime: 4),
                new EquipmentDefinition("rope", "Lina", extraDice: 3),
                new EquipmentDefinition("backpack", "Plecak", lootPercent: 50)
            };

            return new GameContent(traits, positions, names, statuses, actions, events, CreatePrototypeExpeditionEvents(), equipment);
        }

        // GDD 7.4, zestaw prototypu: losowe (Rozwidlenie, Pułapka, Skrzynia, znaleziska, Ślad, Zawalony korytarz,
        // Dzikie stworzenie, Zgubiona droga) i dwa systemowe.
        // Skutek opcji jest pewny; niepewne są kości. Wymagania ROBOCZE: dwie osoby mają 6 kości (średnio 21 oczek) na 2-4 zdarzenia.
        public static ExpeditionEventDefinition[] CreatePrototypeExpeditionEvents()
        {
            return new[]
            {
                new ExpeditionEventDefinition("fork", "Rozwidlenie korytarza",
                    "Korytarz sie rozgalezia. Znane przejscie jest dluzsze, nieznane moze byc skrotem.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("shortcut", "Znalezc skrot", "Tropiciel w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Skrot sie oplacil (-1 czasu).", timeCost: -1), DiceRequirement.Single(5), traitId: "tracker", traitPips: 2),
                        new ExpeditionOptionDefinition("long", "Dluzsza droga", "Bez kosci, ale kosztuje czas.",
                            new ExpeditionEffect("Ekipa poszla dluzsza droga (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("back", "Zawrocic", "Misja przerwana: sektor zostanie niezmapowany.",
                            new ExpeditionEffect("Ekipa zawrocila.", turnBack: true))
                    }, ExpeditionEventCondition.MappingMission, weight: 3),
                new ExpeditionEventDefinition("trap", "Pulapka",
                    "Na drodze naciagnieta linka i luzne kamienie nad glowa.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("disarm", "Rozbroic", "Mechanizm da sie rozebrac na czesci. Majsterkowicz w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Pulapka rozbrojona (+3 czesci).", findResource: ResourceType.Parts, findAmount: 3), DiceRequirement.Single(6), traitId: "handyman", traitPips: 2),
                        new ExpeditionOptionDefinition("run", "Przebiec", "Szybko. Twardziel w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Ekipa przebiegla bez szwanku."), DiceRequirement.Sum(11), traitId: "tough", traitPips: 3),
                        new ExpeditionOptionDefinition("around", "Obejsc", "Bez kosci, ale kosztuje czas.",
                            new ExpeditionEffect("Obejscie zajelo czas (+3).", timeCost: 3))
                    }, weight: 2, weightPerThreat: 2),
                new ExpeditionEventDefinition("chest", "Skrzynia",
                    "W bocznej niszy stoi zamknieta skrzynia.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("force", "Wywazyc", "Szybko. Twardziel w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Zamek puscil (+25% lupu).", bonusLootPercent: 25), DiceRequirement.Sum(12), traitId: "tough", traitPips: 3),
                        new ExpeditionOptionDefinition("together", "Podniesc razem", "Wieko jest ciezkie: potrzeba trzech osob.",
                            new ExpeditionEffect("Ekipa podniosla wieko (+25% lupu).", bonusLootPercent: 25), minCrew: 3),
                        new ExpeditionOptionDefinition("careful", "Otworzyc ostroznie", "Bez kosci, ale kosztuje czas.",
                            new ExpeditionEffect("Skrzynia otwarta (+25% lupu, +2 czasu).", timeCost: 2, bonusLootPercent: 25)),
                        new ExpeditionOptionDefinition("skip", "Zostawic", "Bez straty czasu i bez lupu.",
                            new ExpeditionEffect("Ekipa zostawila skrzynie."))
                    }, ExpeditionEventCondition.GatheringMission, weight: 3),
                // Znaleziska (GDD 6.3, 7.4): surowiec prosto do magazynu po powrocie, za kość albo za czas. Ilości ROBOCZE.
                new ExpeditionEventDefinition("woodpile", "Sterta drewna",
                    "Pod sciana lezy sterta suchych desek i patykow.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("quick", "Zabrac po drodze", "Drewno trafi do magazynu po powrocie.",
                            new ExpeditionEffect("Ekipa zabrala drewno (+8 drewna).", findResource: ResourceType.Wood, findAmount: 8), DiceRequirement.Single(4)),
                        new ExpeditionOptionDefinition("take", "Zabrac bez pospiechu", "Drewno trafi do magazynu po powrocie. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa zabrala drewno (+8 drewna, +1 czasu).", timeCost: 1, findResource: ResourceType.Wood, findAmount: 8)),
                        new ExpeditionOptionDefinition("leave", "Zostawic", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa zostawila drewno."))
                    }, weight: 1),
                new ExpeditionEventDefinition("spring", "Zrodlo wody",
                    "Ze szczeliny w scianie saczy sie czysta woda.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("quick", "Napelnic po drodze", "Woda trafi do magazynu po powrocie.",
                            new ExpeditionEffect("Ekipa nabrala wody (+15 wody).", findResource: ResourceType.Water, findAmount: 15), DiceRequirement.Single(4)),
                        new ExpeditionOptionDefinition("fill", "Napelnic buklaki", "Woda trafi do magazynu po powrocie. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa nabrala wody (+15 wody, +1 czasu).", timeCost: 1, findResource: ResourceType.Water, findAmount: 15)),
                        new ExpeditionOptionDefinition("go", "Isc dalej", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa poszla dalej."))
                    }, weight: 2),
                new ExpeditionEventDefinition("stash", "Porzucony zapas",
                    "W niszy ktos zostawil worek z suszonym jedzeniem.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("quick", "Zabrac po drodze", "Jedzenie trafi do magazynu po powrocie.",
                            new ExpeditionEffect("Ekipa zabrala zapas (+12 zywnosci).", findResource: ResourceType.Food, findAmount: 12), DiceRequirement.Single(4)),
                        new ExpeditionOptionDefinition("take", "Zabrac bez pospiechu", "Jedzenie trafi do magazynu po powrocie. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa zabrala zapas (+12 zywnosci, +1 czasu).", timeCost: 1, findResource: ResourceType.Food, findAmount: 12)),
                        new ExpeditionOptionDefinition("leave", "Zostawic", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa zostawila worek."))
                    }, weight: 2),
                new ExpeditionEventDefinition("medkit", "Apteczka",
                    "Pod gruzem widac pogieta apteczke.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("pull", "Wyciagnac", "Leki trafia do magazynu po powrocie.",
                            new ExpeditionEffect("Ekipa wyciagnela leki (+2 lekow).", findResource: ResourceType.Medicine, findAmount: 2), DiceRequirement.Single(5)),
                        new ExpeditionOptionDefinition("take", "Odkopac", "Leki trafia do magazynu po powrocie. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa odkopala leki (+2 lekow, +1 czasu).", timeCost: 1, findResource: ResourceType.Medicine, findAmount: 2)),
                        new ExpeditionOptionDefinition("leave", "Zostawic", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa zostawila apteczke."))
                    }, weight: 1),
                // GDD 7.4 Notatka lub ślad: kierunek do celu etapu i rozpoznanie fragmentu drogi.
                new ExpeditionEventDefinition("trail", "Slad",
                    "Na scianie ktos wyryl strzalki i znaki. Moga prowadzic do mechanizmu albo do wyjscia.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("read", "Odczytac od razu", "Pokazuje kierunek celu i rozpoznaje kawalek drogi.",
                            new ExpeditionEffect("Ekipa odczytala znaki.", revealsTrail: true), DiceRequirement.Pair()),
                        new ExpeditionOptionDefinition("follow", "Zbadac slad", "Pokazuje kierunek celu i rozpoznaje kawalek drogi. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa zbadala znaki (+1 czasu).", timeCost: 1, revealsTrail: true)),
                        new ExpeditionOptionDefinition("ignore", "Isc dalej", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa minela znaki."))
                    }, ExpeditionEventCondition.MappingMission, weight: 3),
                // GDD 7.4 Zawalony korytarz (od średniego zagrożenia), Dzikie stworzenie, Zgubiona droga (częstsze w groźnych sektorach).
                new ExpeditionEventDefinition("collapse", "Zawalony korytarz",
                    "Strop sie osunal i zasypal przejscie.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("around", "Znalezc obejscie", "Tropiciel w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Obejscie sie udalo."), DiceRequirement.Sum(12), traitId: "tracker", traitPips: 3),
                        new ExpeditionOptionDefinition("together", "Odgruzowac razem", "Trzy osoby uporaja sie z tym szybciej.",
                            new ExpeditionEffect("Ekipa razem odgruzowala przejscie (+1 czasu).", timeCost: 1), minCrew: 3),
                        new ExpeditionOptionDefinition("clear", "Oczyscic", "Bez kosci, ale kosztuje duzo czasu.",
                            new ExpeditionEffect("Ekipa odgruzowala przejscie (+4 czasu).", timeCost: 4)),
                        new ExpeditionOptionDefinition("back", "Zawrocic", "Misja przerwana: bez mapy i lupu.",
                            new ExpeditionEffect("Ekipa zawrocila.", turnBack: true))
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("creature", "Dzikie stworzenie",
                    "Z ciemnosci dobiega warczenie. Cos idzie za ekipa.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("hunt", "Upolowac", "Mieso trafi do magazynu. Twardziel w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Stworzenie upolowane (+10 zywnosci).", findResource: ResourceType.Food, findAmount: 10), DiceRequirement.Sum(16), traitId: "tough", traitPips: 4),
                        new ExpeditionOptionDefinition("flee", "Zgubic poscig", "Tropiciel w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Ekipa zgubila poscig."), DiceRequirement.Sum(12), traitId: "tracker", traitPips: 3),
                        new ExpeditionOptionDefinition("wait", "Przeczekac", "Kosztuje czas i nerwy: losowa osoba dostaje stres.",
                            new ExpeditionEffect("Stworzenie odeszlo (+2 czasu). Najgorzej zniosl to {name} (+1 stresu).", timeCost: 2, frightensMember: true), DiceRequirement.Single(4)),
                        new ExpeditionOptionDefinition("push", "Przedrzec sie", "Bez kosci, ale ktos zostanie ranny.",
                            new ExpeditionEffect("Stworzenie zaatakowalo: {name} z rana.", woundsMember: true))
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("lost", "Zgubiona droga",
                    "Korytarze wygladaja tak samo. Ekipa nie jest pewna, ktoredy dalej.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("search", "Odnalezc droge", "Tropiciel w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Ekipa odnalazla droge."), DiceRequirement.Sum(10), traitId: "tracker", traitPips: 3),
                        new ExpeditionOptionDefinition("mark", "Znaczyc droge", "Bez kosci, ale kosztuje czas.",
                            new ExpeditionEffect("Ekipa szla powoli, znaczac sciany (+3 czasu).", timeCost: 3)),
                        new ExpeditionOptionDefinition("back", "Wracac po sladach", "Misja przerwana: bez mapy i lupu.",
                            new ExpeditionEffect("Ekipa wrocila po wlasnych sladach.", turnBack: true))
                    }, weight: 1, weightPerThreat: 1),
                new ExpeditionEventDefinition("wounded", "Ranny czlonek ekipy",
                    "{name} ma rane. Ciezka rana bez opieki w osadzie zabija po 3 dniach.",
                    ExpeditionEventKind.WoundedMember, new[]
                    {
                        new ExpeditionOptionDefinition("bandage", "Opatrzyc szybko", "Misja trwa bez straty czasu.",
                            new ExpeditionEffect("Rana opatrzona w marszu."), DiceRequirement.Single(5)),
                        new ExpeditionOptionDefinition("dress", "Opatrzyc spokojnie", "Bez kosci, ale kosztuje czas.",
                            new ExpeditionEffect("Rana opatrzona (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("continue", "Isc dalej mimo rany", "Bez kosci i czasu, ale rana sie pogorszy.",
                            new ExpeditionEffect("Rana sie pogorszyla: {name} ma ciezka rane.", worsensWound: true)),
                        new ExpeditionOptionDefinition("back", "Zawrocic", "Misja przerwana: bez mapy i lupu.",
                            new ExpeditionEffect("Ekipa zawrocila z rannym.", turnBack: true))
                    }),
                new ExpeditionEventDefinition("nightfall", "Zapada noc",
                    "Czas misji sie skonczyl, a ekipa jest jeszcze w labiryncie.",
                    ExpeditionEventKind.Nightfall, new[]
                    {
                        new ExpeditionOptionDefinition("dark", "Wrocic po ciemku", "Powrot dzis. Tropiciel w ekipie obniza wymaganie.",
                            new ExpeditionEffect("Ekipa wrocila po ciemku."), DiceRequirement.Sum(14), traitId: "tracker", traitPips: 4),
                        new ExpeditionOptionDefinition("camp", "Nocowac", "Powrot jutro wieczorem. Noc daje Zmeczenie i zjada zapasy.",
                            new ExpeditionEffect("Ekipa rozbila oboz, wroci jutro.", staysNight: true)),
                        new ExpeditionOptionDefinition("blind", "Isc na oslep", "Powrot dzis, ale ktos zostanie ranny.",
                            new ExpeditionEffect("Potkniecie w ciemnosci: {name} z rana.", woundsMember: true))
                    }),
                // GDD 8.1 (prototyp 2.0): element ucieczki bez drugiej wyprawy. Każda ekipa, która dotrze do Komory
                // z elementem, wybiera: wyjąć go teraz za parę kości albo czas misji, albo wrócić po niego później.
                new ExpeditionEventDefinition("chamber", "Komora mechanizmu",
                    "Ekipa dotarla do komory ze starym mechanizmem. W jego wnetrzu tkwi element potrzebny do ucieczki.",
                    ExpeditionEventKind.MechanismChamber, new[]
                    {
                        new ExpeditionOptionDefinition("skill", "Wyjac sprawnie", "Element trafi do osady po powrocie ekipy.",
                            new ExpeditionEffect("Ekipa sprawnie wyjela element z mechanizmu.", takesElement: true), DiceRequirement.Pair(3)),
                        new ExpeditionOptionDefinition("take", "Wyjac element", "Kosztuje czas. Element trafi do osady po powrocie ekipy.",
                            new ExpeditionEffect("Ekipa wyjela element z mechanizmu (+2 czasu).", timeCost: 2, takesElement: true)),
                        new ExpeditionOptionDefinition("later", "Wrocic po niego pozniej", "Bez straty czasu. Komora zostaje na mapie.",
                            new ExpeditionEffect("Ekipa zostawila mechanizm na pozniej."))
                    })
            };
        }
    }
}
