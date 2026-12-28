using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: pragnienia osadników (GDD 5.10): rozdaje je na początku gry bez powtórzeń i liczy postęp.
    /// Spełnione raz obniża stres i na stałe daje przerzut (WishRules.ExtraRerolls).
    /// Zmienia: Resident.Wish, przez StressSystem stres, Chronicle, EventLog.
    /// Używane przez: GameState, EveningPhaseSystem, ExpeditionSystem, WorkshopSystem, ConstructionSystem.
    /// </summary>
    public static class WishSystem
    {
        public static void Deal(GameState state, IRandom random)
        {
            if (!state.Config.HasWishes)
                return;
            var landmarks = new List<Landmark>();
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (sector.Landmark != Landmark.None)
                    landmarks.Add(sector.Landmark);
            }
            var deck = new List<WishDefinition>(state.Content.Wishes);
            if (landmarks.Count == 0)
                deck.RemoveAll(wish => wish.Kind == WishKind.SeeLandmark);
            foreach (Resident resident in state.Residents)
            {
                if (deck.Count == 0)
                    return;
                int index = random.NextInt(0, deck.Count);
                WishDefinition wish = deck[index];
                deck.RemoveAt(index);
                resident.Wish = new ResidentWish(wish,
                    wish.Kind == WishKind.SeeLandmark ? landmarks[random.NextInt(0, landmarks.Count)] : Landmark.None);
            }
        }

        public static void Evening(GameState state, EveningReport report)
        {
            foreach (Resident resident in state.Residents)
            {
                if (WishRules.AdvancesThisEvening(state, resident, report))
                    Advance(state, resident);
            }
        }

        public static void ItemMade(GameState state, Resident crafter)
        {
            AdvanceIf(state, crafter, WishKind.MakeItem);
        }

        public static void UpgradeBuilt(GameState state)
        {
            foreach (Resident resident in state.Residents)
            {
                if (WishRules.HasDieOn(state, resident, ActionKind.Build))
                    AdvanceIf(state, resident, WishKind.FinishBuilding);
            }
        }

        // Ekipa wróciła. Ucieczka się nie liczy: po niej nagroda nic już nie daje.
        public static void CrewReturned(GameState state, Expedition expedition, IReadOnlyList<Resident> crew)
        {
            if (expedition.Mission == MissionType.Escape)
                return;
            Sector target = state.Labyrinth.Get(expedition.Target);
            foreach (Resident member in crew)
            {
                if (expedition.ReturnDay > expedition.DepartureDay && !StatusRules.IsWounded(member))
                    AdvanceIf(state, member, WishKind.SafeNight);
                if (expedition.TurnedBack)
                    continue;
                if (target.Shape.OuterRing == RingGeometry.RingCount)
                    AdvanceIf(state, member, WishKind.ReachEdge);
                if (member.Wish != null && member.Wish.Landmark != Landmark.None && member.Wish.Landmark == target.Landmark)
                    AdvanceIf(state, member, WishKind.SeeLandmark);
            }
        }

        private static void AdvanceIf(GameState state, Resident resident, WishKind kind)
        {
            if (resident.Wish != null && !resident.Wish.IsFulfilled && resident.Wish.Definition.Kind == kind)
                Advance(state, resident);
        }

        private static void Advance(GameState state, Resident resident)
        {
            resident.Wish.Progress++;
            if (!resident.Wish.IsFulfilled)
                return;
            ChronicleSystem.Add(state, ChronicleKind.WishFulfilled, resident, resident.Wish.Definition.Id);
            state.EventLog.Add(state.CurrentDay, state.Phase, $"{resident.Name}: spelnione pragnienie ({WishWords.Name(resident.Wish)}).");
            StressSystem.Apply(state, resident, StressReason.WishFulfilled, -state.Config.StressReliefWish);
        }
    }
}
