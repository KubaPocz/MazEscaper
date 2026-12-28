using System.Linq;
using Core;
using NUnit.Framework;
using TMPro;

namespace Tests
{
    // Atlas czcionki jest statyczny: znak, którego w nim nie ma, gracz zobaczyłby jako kwadrat.
    public class FontTests
    {
        [Test]
        public void DefaultFont_HasPolishLettersAndSymbols()
        {
            const string needed = "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ·→×%+-–„”";
            Assert.AreEqual("", Missing(needed));
        }

        [Test]
        public void DefaultFont_CoversPrototypeDiaryAndEvents()
        {
            GameContent content = GameContent.CreatePrototype();
            string texts = string.Concat(content.Pages.Select(page => page.Text))
                + string.Concat(content.ExpeditionEvents.Select(e => e.Name + e.Description))
                + string.Concat(content.Statuses.Select(status => status.Name + status.Description));
            Assert.AreEqual("", Missing(texts));
        }

        private static string Missing(string text)
        {
            return new string(text.Distinct().Where(c => !char.IsControl(c) && !TMP_Settings.defaultFontAsset.HasCharacter(c)).ToArray());
        }
    }
}
