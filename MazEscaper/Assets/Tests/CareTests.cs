using Core;
using NUnit.Framework;

namespace Tests
{
    // Rany, opieka i śmierć (GDD 4.6, 5.8, 5.9). Stan startuje rano dnia 1, treść z opieką bez wydarzeń w osadzie.
    public class CareTests
    {
        private const string Care = "care";

        private static GameState MakeState(int medicine = 0)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: TestHelpers.WoundContent());
            state.Storehouse.Get(ResourceType.Medicine).AddResource(medicine);
            return state;
        }

        private static ResidentStatus Wound(GameState state, int residentId, string statusId)
        {
            Resident resident = state.Residents[residentId];
            StatusSystem.Grant(state, resident, state.Content.FindStatus(statusId), false);
            return StatusRules.Find(resident, statusId);
        }

        // Poranek -> Dzień (opcjonalnie opieka) -> Wieczór -> Poranek następnego dnia.
        private static void LiveDay(GameState state, params int[] caregivers)
        {
            PhaseSystem.NextPhase(state);
            TestHelpers.SetDice(state, TestHelpers.DefaultDieValue); // opieka wymaga kości 4+, bez losowania
            foreach (int id in caregivers)
                TestHelpers.Assign(state, id, Care);
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
        }

        [Test]
        public void CareAvailableOnlyWithPatientsAtHome_LimitPerPatient()
        {
            GameState state = MakeState();
            ActionDefinition care = state.Content.FindAction(Care);
            Assert.IsFalse(ActionRules.IsAvailable(state, care));

            Wound(state, 0, StatusIds.Wounded);
            Wound(state, 1, StatusIds.SevereWound);

            Assert.IsTrue(ActionRules.IsAvailable(state, care));
            Assert.AreEqual(2, ActionRules.DiceLimit(state, care));
            Assert.AreEqual(state.Residents[1], CareRules.Patients(state)[0], "najpierw ciezko ranny");
        }

        [Test]
        public void Wounded_WithCare_HealsInHalfTheTime()
        {
            GameState cared = MakeState();
            int days = Wound(cared, 0, StatusIds.Wounded).DaysLeft.Value;
            for (int i = 0; i < days / 2; i++)
            {
                Assert.IsTrue(StatusRules.Has(cared.Residents[0], StatusIds.Wounded));
                LiveDay(cared, 1);
            }
            Assert.IsFalse(StatusRules.Has(cared.Residents[0], StatusIds.Wounded));
            Assert.IsFalse(StatusRules.Has(cared.Residents[0], StatusIds.SevereWound));
        }

        // GDD 5.8: nieleczony Ranny przechodzi w Ciężko rannego (2 dni bez opieki z rzędu).
        [Test]
        public void Wounded_TwoDaysWithoutCare_BecomesSevere()
        {
            GameState state = MakeState();
            Wound(state, 0, StatusIds.Wounded);
            LiveDay(state);
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Wounded));
            LiveDay(state);

            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.Wounded));
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.SevereWound));
        }

        [Test]
        public void Wounded_CareInBetween_ResetsNeglect()
        {
            GameState state = MakeState();
            ResidentStatus wound = Wound(state, 0, StatusIds.Wounded);
            LiveDay(state);
            Assert.AreEqual(1, wound.UntreatedDays);

            PhaseSystem.NextPhase(state);
            TestHelpers.SetDice(state, TestHelpers.DefaultDieValue);
            TestHelpers.Assign(state, 1, Care);
            PhaseSystem.NextPhase(state);

            Assert.AreEqual(0, wound.UntreatedDays);
            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.SevereWound));
        }

        // GDD 5.8: po 2 dniach głodu status Ranny (obok Głodu, ponad limit statusów negatywnych).
        [Test]
        public void Hunger_TwoDays_AddsWounded()
        {
            GameState state = MakeState();
            Resident resident = state.Residents[0];
            StatusSystem.Grant(state, resident, state.Content.FindStatus(StatusIds.Hunger), false);
            StatusSystem.Grant(state, resident, state.Content.FindStatus(StatusIds.Thirst), false);

            StatusSystem.EndOfDay(state);
            Assert.IsFalse(StatusRules.Has(resident, StatusIds.Wounded));
            StatusSystem.EndOfDay(state);

            Assert.IsTrue(StatusRules.Has(resident, StatusIds.Hunger));
            Assert.IsTrue(StatusRules.Has(resident, StatusIds.Wounded));
        }

        [Test]
        public void SevereWound_WithoutCare_DiesAfterThreeDays_SurvivorsStressed()
        {
            GameState state = MakeState();
            Resident patient = state.Residents[0];
            ResidentStatus wound = Wound(state, 0, StatusIds.SevereWound);

            LiveDay(state);
            LiveDay(state);
            Assert.AreEqual(2, wound.UntreatedDays);
            Assert.AreEqual(3, wound.DaysLeft, "bez opieki rana sie nie goi");
            Assert.AreEqual(5, state.Residents.Count);

            LiveDay(state);

            Assert.AreEqual(4, state.Residents.Count);
            Assert.IsFalse(state.Residents.Contains(patient));
            Assert.AreEqual(1, state.Fallen.Count);
            Assert.AreEqual(patient.Name, state.Fallen[0].Name);
            foreach (Resident survivor in state.Residents)
                Assert.AreEqual(state.Config.StressFromCompanionDeath - state.Config.StressReliefQuietNight, survivor.Stress, survivor.Name);
        }

        [Test]
        public void SevereWound_CareResetsCountdown_AndHeals()
        {
            GameState state = MakeState();
            ResidentStatus wound = Wound(state, 0, StatusIds.SevereWound);

            LiveDay(state);
            LiveDay(state);
            LiveDay(state, 1);
            Assert.AreEqual(0, wound.UntreatedDays, "dzien z opieka zeruje licznik");
            Assert.AreEqual(5, state.Residents.Count);

            LiveDay(state, 1);
            LiveDay(state, 1);
            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.SevereWound));
        }

        [Test]
        public void SevereWound_MedicineUsedWithCare_HealsFaster()
        {
            GameState state = MakeState(medicine: 5);
            Wound(state, 0, StatusIds.SevereWound);

            LiveDay(state, 1);
            LiveDay(state, 1);

            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.SevereWound));
            Assert.AreEqual(3, state.Storehouse.Get(ResourceType.Medicine).CurrentAmount);
        }

        [Test]
        public void OnePointOfCare_GoesToTheMostEndangered()
        {
            GameState state = MakeState();
            ResidentStatus light = Wound(state, 0, StatusIds.Wounded);
            int lightDays = light.DaysLeft.Value;
            ResidentStatus severe = Wound(state, 1, StatusIds.SevereWound);

            LiveDay(state, 2);

            Assert.AreEqual(0, severe.UntreatedDays);
            Assert.AreEqual(2, severe.DaysLeft);
            Assert.AreEqual(lightDays - 1, light.DaysLeft, "bez opieki tylko zwykly uplyw");
        }

        [Test]
        public void Wounded_CannotJoinExpedition()
        {
            GameState state = MakeState();
            Wound(state, 0, StatusIds.Wounded);
            state.Phase = Phase.Evening;

            Assert.IsFalse(ExpeditionRules.CanJoin(state, state.Residents[0].Id, 2, 2));
            Assert.IsTrue(ExpeditionRules.CanJoin(state, state.Residents[1].Id, 2, 2));
        }
    }
}
