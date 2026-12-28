using NUnit.Framework;
using Core;
using UI;

namespace Tests
{
    // Wyróżnianie statusów i zasobów w tekstach UI (ten sam styl w wierszach, raporcie i dzienniku).
    public class UiHighlightTests
    {
        private static GameContent Content() => GameContent.CreatePrototype();

        [Test]
        public void Status_IsBoldAndColoredByKind()
        {
            var content = Content();

            string negative = UiText.Status(content.FindStatus(StatusIds.Fatigue));
            string positive = UiText.Status(content.FindStatus(StatusIds.Rested));

            StringAssert.Contains("<b>Zmęczenie</b>", negative, "nazwa pogrubiona, po ikonce");
            Assert.IsFalse(negative.Contains("<color"), "zły status bez koloru (czerwień = zagrożenie)");
            StringAssert.Contains(UiColors.PositiveStatusHex, positive);
        }

        [Test]
        public void Resource_FoodAndWaterGetIcon_OthersPlainWord()
        {
            StringAssert.Contains("name=\"food\"", UiText.Resource(ResourceType.Food, "żywności"));
            StringAssert.Contains("name=\"water\"", UiText.Resource(ResourceType.Water, "wody"));
            Assert.AreEqual("drewna", UiText.Resource(ResourceType.Wood, "drewna"));
        }

        [Test]
        public void LogHighlighter_MarksStatusesAndResourceWords()
        {
            var content = Content();
            var highlighter = new LogHighlighter(content);

            string text = highlighter.Highlight("Wyprodukowano 30 żywności i 24 wody. Bartek: Zmęczenie.");

            StringAssert.Contains(UiText.Resource(ResourceType.Food, "żywności"), text);
            StringAssert.Contains(UiText.Resource(ResourceType.Water, "wody"), text);
            StringAssert.Contains(UiText.Status(content.FindStatus(StatusIds.Fatigue)), text);
            StringAssert.StartsWith("Wyprodukowano 30 ", text);
        }

        // Tylko całe słowa: "wodypoj" ani imię zawierające nazwę statusu nie są ruszane.
        [Test]
        public void LogHighlighter_OnlyWholeWords()
        {
            var highlighter = new LogHighlighter(Content());

            Assert.AreEqual("Wodnosz wodypoj Głodny", highlighter.Highlight("Wodnosz wodypoj Głodny"));
        }
    }
}
