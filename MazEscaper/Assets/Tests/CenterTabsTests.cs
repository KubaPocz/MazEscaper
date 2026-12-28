using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    public class CenterTabsTests
    {
        [TestCase(Phase.Morning)]
        [TestCase(Phase.Day)]
        [TestCase(Phase.Evening)]
        public void ForPhase_WatchingSettlement_Stays(Phase phase)
        {
            Assert.AreEqual(CenterTab.Settlement, CenterTabsView.ForPhase(CenterTab.Settlement, phase, false));
        }

        [TestCase(Phase.Morning, false, CenterTab.Settlement)]
        [TestCase(Phase.Day, false, CenterTab.Settlement)]
        [TestCase(Phase.Evening, false, CenterTab.Labyrinth)]
        [TestCase(Phase.Evening, true, CenterTab.Settlement)]
        public void ForPhase_OnMap_StaysOnlyToPlan(Phase phase, bool expeditionActive, CenterTab expected)
        {
            Assert.AreEqual(expected, CenterTabsView.ForPhase(CenterTab.Labyrinth, phase, expeditionActive));
        }
    }
}
