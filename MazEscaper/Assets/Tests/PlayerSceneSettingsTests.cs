using BuildTools;
using NUnit.Framework;
using UI;
using UnityEditor;
using UnityEngine;

namespace Tests
{
    public class PlayerSceneSettingsTests
    {
        // Testerzy dostają losowe partie z zapisem, nawet gdy scena ma ustawienia do pracy w edytorze.
        [Test]
        public void Apply_EditorSettings_RandomSeedAndSave()
        {
            var holder = new GameObject("test");
            try
            {
                var controller = holder.AddComponent<GameController>();
                var before = new SerializedObject(controller);
                before.FindProperty("fixedSeed").intValue = 42;
                before.FindProperty("useSave").boolValue = false;
                before.ApplyModifiedPropertiesWithoutUndo();

                PlayerSceneSettings.Apply(controller);

                var after = new SerializedObject(controller);
                Assert.AreEqual(0, after.FindProperty("fixedSeed").intValue);
                Assert.IsTrue(after.FindProperty("useSave").boolValue);
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }
    }
}
