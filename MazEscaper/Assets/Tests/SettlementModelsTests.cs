using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using World;

namespace Tests
{
    public class SettlementModelsTests
    {
        // Literówka w id ulepszenia w prefabie ukryłaby budynek na zawsze.
        [Test]
        public void SettlementPrefab_UpgradeModels_MatchContentAndHaveModels()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Prefabs/Settlement.prefab");
            var view = new SerializedObject(prefab.GetComponent<SettlementUpgradesModelsView>());
            List<string> known = GameContent.CreatePrototype().SettlementUpgrades.Select(upgrade => upgrade.Id).ToList();

            SerializedProperty models = view.FindProperty("models");
            Assert.That(models.arraySize, Is.GreaterThan(0));
            for (int i = 0; i < models.arraySize; i++)
            {
                SerializedProperty model = models.GetArrayElementAtIndex(i);
                string id = model.FindPropertyRelative("UpgradeId").stringValue;
                CollectionAssert.Contains(known, id);
                Assert.IsNotNull(model.FindPropertyRelative("Built").objectReferenceValue, id);
            }
        }
    }
}
