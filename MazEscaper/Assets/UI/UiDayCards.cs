using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: wybiera wydarzenia i czynności do pokazania w widoku osady i pisze ich treść. Pokazuje tylko to, co dziś coś daje: trwające wydarzenia z odpowiedzią,
    /// opiekę, gdy ktoś jest ranny, Ognisko i Rozmowę, gdy ktoś ma stres, budowę w toku i zapowiedzi na jutro.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: PlaceBadges.
    /// </summary>
    public static class UiDayCards
    {
        public static List<DayCard> Build(GameState state)
        {
            List<DayCard> cards = Events(state);
            cards.AddRange(Actions(state));
            return cards;
        }

        // Dzisiejsze wydarzenia, zapowiedzi na jutro i to, co może przyjść.
        public static List<DayCard> Events(GameState state)
        {
            var cards = new List<DayCard>();
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveToday(state))
                cards.Add(EventCard(state, settlementEvent));
            foreach (SettlementEvent settlementEvent in SettlementEventRules.Announced(state))
                cards.Add(AnnouncedCard(state, settlementEvent.Definition));
            foreach (SettlementEventDefinition risk in PossibleSoon(state))
                cards.Add(RiskCard(state, risk));
            return cards;
        }

        // To, o czym gracz jeszcze nie wie: wydarzenia, które zaczęły się dzisiaj, i zapowiedzi na jutro.
        public static List<DayCard> New(GameState state)
        {
            var cards = new List<DayCard>();
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveToday(state))
            {
                if (settlementEvent.StartDay == state.CurrentDay)
                    cards.Add(EventCard(state, settlementEvent));
            }
            foreach (SettlementEvent settlementEvent in SettlementEventRules.Announced(state))
                cards.Add(AnnouncedCard(state, settlementEvent.Definition));
            return cards;
        }

        public static List<DayCard> Actions(GameState state)
        {
            return OrderedActions(state).ConvertAll(action => ActionCard(state, action));
        }

        // Wydarzenia, których warunek jest dziś spełniony, a które jeszcze nie trwają ani nie są zapowiedziane.
        private static List<SettlementEventDefinition> PossibleSoon(GameState state)
        {
            return SettlementEventRules.Risks(state).FindAll(risk => !state.SettlementEvents.Exists(current =>
                current.Definition.Id == risk.Id && current.LastDay >= state.CurrentDay));
        }

        private static DayCard RiskCard(GameState state, SettlementEventDefinition definition)
        {
            return new DayCard
            {
                IconId = definition.Id,
                IsEvent = true,
                Short = UiText.Colored(UiColors.MutedHex, "?"),
                Title = $"Może przyjść: {definition.Name}",
                Detail = $"powód: {UiTooltips.RiskReason(definition)}",
                Tooltip = $"{UiTooltips.EventName(definition)}: {UiTooltips.EventEffects(state, definition)}."
            };
        }

        // Czynności, które mają dziś sens. Warsztat ma stałą tabliczkę, a odpowiedź na wydarzenie leży przy wydarzeniu.
        private static List<ActionDefinition> OrderedActions(GameState state)
        {
            var result = new List<ActionDefinition>();
            foreach (ActionKind kind in new[] { ActionKind.Care, ActionKind.EventResponse, ActionKind.Talk, ActionKind.Build })
            {
                foreach (ActionDefinition action in state.Content.Actions)
                {
                    if (action.Kind == kind && action.AvailableDuringEventId == null && IsUseful(state, action))
                        result.Add(action);
                }
            }
            return result;
        }

        private static bool IsUseful(GameState state, ActionDefinition action)
        {
            if (state.Assignments.DiceOn(action.Id) > 0)
                return true;
            if (!ActionRules.IsAvailable(state, action))
                return false;
            if (action.Kind != ActionKind.EventResponse)
                return true;
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveToday(state))
            {
                if (settlementEvent.Definition.CounterActionId == action.Id && !SettlementUpgradeRules.IsImmune(state, settlementEvent.Definition.Id))
                    return true;
            }
            return action.StressRelief > 0 && ExpeditionRules.AtHome(state).Exists(resident => resident.Stress > 0);
        }

        // ---------- wydarzenia ----------

        private static DayCard EventCard(GameState state, SettlementEvent settlementEvent)
        {
            SettlementEventDefinition definition = settlementEvent.Definition;
            var card = new DayCard
            {
                IconId = definition.Id,
                IsEvent = true,
                Short = ShortText(state, settlementEvent),
                Title = definition.Name + WhenText(state, settlementEvent),
                Tone = definition.IsNegative ? CardTone.Warning : CardTone.Good,
                Tooltip = $"{UiTooltips.EventName(definition)}: {UiTooltips.EventEffects(state, definition)}."
            };
            if (!definition.IsNegative)
            {
                card.Detail = UiTooltips.EventEffects(state, definition);
                return card;
            }
            if (SettlementUpgradeRules.IsImmune(state, definition.Id))
            {
                card.Tone = CardTone.Good;
                card.Detail = $"{SettlementUpgradeRules.ProtectionFrom(state, definition.Id)?.Name}: bez szkód";
                return card;
            }
            ActionDefinition response = state.Content.FindAction(definition.CounterActionId);
            if (response == null)
            {
                card.Detail = UiTooltips.EventEffects(state, definition);
                return card;
            }
            if (response.AvailableDuringEventId == null)
            {
                // Odpowiedzią jest zwykła czynność (Ognisko), która ma własną kartę.
                card.Detail = UiTooltips.EventHarm(state, definition);
                card.Effect = SettlementEventRules.IsCountered(state, definition)
                    ? UiText.Colored(UiColors.PositiveStatusHex, $"<b>{response.Name} chroni wszystkich</b>")
                    : $"<b>{response.Name} chroni wszystkich</b>";
                return card;
            }
            card.Detail = $"{response.Name}: {Requirement(response)}";
            card.Effect = $"<b>{ResponseText(state, definition)}</b>";
            FillSlot(state, response, card);
            return card;
        }

        private static string WhenText(GameState state, SettlementEvent settlementEvent)
        {
            int days = settlementEvent.DaysLeftOn(state.CurrentDay);
            if (days > 1)
                return $", {(days < 5 ? "zostały" : "zostało")} {days} dni";
            return settlementEvent.Definition.IsNegative ? " dziś" : "";
        }

        // Szczury: ile jedzenia zabiorą przy dzisiejszym planie. Reszta: ile jeszcze potrwa.
        private static string ShortText(GameState state, SettlementEvent settlementEvent)
        {
            SettlementEventDefinition definition = settlementEvent.Definition;
            if (SettlementUpgradeRules.IsImmune(state, definition.Id))
                return "bez szkód";
            if (definition.FoodLossPercent != 0)
            {
                bool countered = SettlementEventRules.IsCountered(state, definition);
                int percent = countered ? definition.CounteredFoodLossPercent : definition.FoodLossPercent;
                return $"-{FoodBeforeLoss(state) * percent / 100} żywności";
            }
            int days = settlementEvent.DaysLeftOn(state.CurrentDay);
            return days > 1 ? $"{days} dni" : "dziś";
        }

        // Zapas jedzenia na wieczór przed stratą z wydarzenia.
        private static int FoodBeforeLoss(GameState state)
        {
            EveningReport report = EveningPhaseSystem.CalculateReport(state);
            return state.Storehouse.Food.CurrentAmount + report.ProducedFood - report.LostFood - report.UsedFood;
        }

        // Odpowiedź w liczbach z dzisiejszego planu, np. "strata 9 zamiast 18 zywnosci".
        private static string ResponseText(GameState state, SettlementEventDefinition definition)
        {
            if (definition.FoodLossPercent == 0)
                return UiTooltips.ResponseEffect(state, definition);
            int stock = FoodBeforeLoss(state);
            return $"strata {stock * definition.CounteredFoodLossPercent / 100} zamiast {stock * definition.FoodLossPercent / 100} żywności";
        }

        private static DayCard AnnouncedCard(GameState state, SettlementEventDefinition definition)
        {
            bool immune = SettlementUpgradeRules.IsImmune(state, definition.Id);
            return new DayCard
            {
                IconId = definition.Id,
                IsEvent = true,
                Short = "jutro",
                Title = $"Jutro: {definition.Name}",
                Tone = !definition.IsNegative || immune ? CardTone.Good : CardTone.Warning,
                Detail = immune ? $"{SettlementUpgradeRules.ProtectionFrom(state, definition.Id)?.Name}: bez szkód" : UiTooltips.EventHarm(state, definition),
                Effect = immune ? "" : UiTooltips.Preparation(state, definition),
                Tooltip = $"{UiTooltips.EventName(definition)}: {UiTooltips.EventEffects(state, definition)}."
            };
        }

        // ---------- czynności ----------

        private static DayCard ActionCard(GameState state, ActionDefinition action)
        {
            var card = new DayCard
            {
                IconId = action.Id,
                Title = action.Name,
                Detail = UiText.Capitalized(Requirement(action)),
                Tooltip = UiTooltips.ActionHeader(state, action)
            };
            switch (action.Kind)
            {
                case ActionKind.Care:
                    DescribeCare(state, card);
                    break;
                case ActionKind.Talk:
                    Resident listener = Listener(state, action);
                    card.Effect = listener != null ? UiText.Bonus($"<b>{listener.Name}: -{action.StressRelief}% stresu</b>") : "";
                    break;
                case ActionKind.Build:
                    DescribeBuild(state, card);
                    break;
                default:
                    card.Effect = UiText.Bonus($"<b>-{action.StressRelief}% stresu każdemu</b>");
                    break;
            }
            FillSlot(state, action, card);
            return card;
        }

        // Kto usłyszy Rozmowę: przy położonej kości wiadomo dokładnie, wcześniej najbardziej zestresowana osoba.
        private static Resident Listener(GameState state, ActionDefinition talk)
        {
            foreach (Resident talker in state.Residents)
            {
                if (state.Assignments.DiceCount(talker.Id, talk.Id) > 0)
                    return TalkRules.Partner(state, talker.Id);
            }
            return TalkRules.MostStressed(state);
        }

        private static void DescribeCare(GameState state, DayCard card)
        {
            List<Resident> patients = CareRules.Patients(state);
            if (patients.Count == 0)
                return;
            card.Title = patients.Count == 1 ? $"Opieka: {patients[0].Name}" : $"Opieka: {patients.Count} rannych";
            ResidentStatus worst = CareRules.CareableStatus(patients[0]);
            card.Effect = worst.Definition.RequiresCare
                ? UiText.Colored(UiColors.WarningHex, $"<b>{patients[0].Name}: {worst.Definition.Name}, bez opieki umrze</b>")
                : UiText.Bonus("<b>rana: -1 dzień</b>");
        }

        private static void DescribeBuild(GameState state, DayCard card)
        {
            SettlementUpgradeDefinition upgrade = SettlementUpgradeRules.InProgress(state);
            if (upgrade == null)
                return;
            int done = SettlementUpgradeRules.DiceWithToday(state);
            int left = state.Config.ConstructionDice - done;
            card.Short = $"<b>{done}/{state.Config.ConstructionDice}</b>";
            card.Title = $"Budowa: {upgrade.Name}";
            card.Detail = $"Dowolne kości, {done} z {state.Config.ConstructionDice} gotowe";
            card.Effect = left > 0 ? UiText.Bonus($"<b>jeszcze {left} {UiTooltips.DiceWord(left)}</b>")
                : UiText.Colored(UiColors.PositiveStatusHex, "<b>gotowe dziś wieczorem</b>");
        }

        private static string Requirement(ActionDefinition action)
        {
            string die = action.MinDieValue > 1 ? $"kość {action.MinDieValue} lub więcej" : "dowolna kość";
            return action.CostPerDie > 0 ? $"{die} i {action.CostPerDie} {ResourceWords.Genitive(action.CostResource)}" : die;
        }

        private static void FillSlot(GameState state, ActionDefinition action, DayCard card)
        {
            card.TargetId = action.Id;
            card.SlotLabel = action.MinDieValue > 1 ? $"{action.MinDieValue}+" : DayCard.AnyDie;
            card.HasRoom = state.Phase == Phase.Day && state.Assignments.DiceOn(action.Id) < ActionRules.DiceLimit(state, action);
            if (!card.HasRoom || ActionRules.CanAffordOneMore(state, action))
                return;
            int available = state.Storehouse.Get(action.CostResource).CurrentAmount - ActionRules.CostToday(state, action.CostResource);
            card.Blocked = true;
            card.Detail = UiText.Colored(UiColors.WarningHex,
                $"Potrzeba {action.CostPerDie} {ResourceWords.Genitive(action.CostResource)}, wolne {System.Math.Max(0, available)}");
        }
    }
}
