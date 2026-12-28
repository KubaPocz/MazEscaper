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

        [TestCase(Phase.Day, false, CenterTab.Assignment)]
        [TestCase(Phase.Evening, false, CenterTab.Labyrinth)]
        [TestCase(Phase.Evening, true, CenterTab.Assignment)]
        public void ForPhase_InPanels_ShowsWhatPhaseNeeds(Phase phase, bool expeditionActive, CenterTab expected)
        {
            Assert.AreEqual(expected, CenterTabsView.ForPhase(CenterTab.Assignment, phase, expeditionActive));
            Assert.AreEqual(expected, CenterTabsView.ForPhase(CenterTab.Labyrinth, phase, expeditionActive));
        }
    }
}
