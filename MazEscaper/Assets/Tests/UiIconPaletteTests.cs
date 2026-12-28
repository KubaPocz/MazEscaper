using System.Collections.Generic;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;

namespace Tests
{
    // Jednolitość elementów: każdy status i zasób ma ikonkę w swoim, nikomu innemu nieprzypisanym kolorze.
    public class UiIconPaletteTests
    {
        [Test]
        public void EveryPrototypeStatus_HasIcon()
        {
            foreach (StatusDefinition status in GameContent.CreatePrototype().Statuses)
                Assert.IsTrue(UiIconPalette.Statuses.ContainsKey(status.FamilyId), status.Id);
        }

        [Test]
        public void Colors_AreUniqueAcrossStatusesAndResources()
        {
            var seen = new Dictionary<Color32, string>();
            foreach (var palette in new[] { UiIconPalette.Statuses, UiIconPalette.Resources })
            {
                foreach (KeyValuePair<string, Color32> entry in palette)
                {
                    Assert.IsFalse(seen.ContainsKey(entry.Value), $"{entry.Key} ma kolor {seen.GetValueOrDefault(entry.Value)}");
                    seen[entry.Value] = entry.Key;
                }
            }
        }

        [Test]
        public void StatusText_IsLinkWithItsIcon()
        {
            StatusDefinition hunger = GameContent.CreatePrototype().FindStatus(StatusIds.Hunger);

            StringAssert.StartsWith("<link=\"status:hunger\"><sprite=\"StatusIcons\" name=\"hunger\">", UiText.Status(hunger));
        }

        // Stopnie jednego stanu: ta sama ikonka, wyższy z cyfrą; zagrożenie życia na czerwono.
        [Test]
        public void HigherLevel_SharesFamilyIcon_WithDigit()
        {
            GameContent content = GameContent.CreatePrototype();
            string severe = UiText.Status(content.FindStatus(StatusIds.SevereWound));

            StringAssert.Contains("name=\"wounded\"><sup>2</sup>", severe);
            StringAssert.Contains(UiColors.DangerHex, severe);
            Assert.IsFalse(UiText.Status(content.FindStatus(StatusIds.Exhaustion)).Contains("<color"));
        }
    }
}
