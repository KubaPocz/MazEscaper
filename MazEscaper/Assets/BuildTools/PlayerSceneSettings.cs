using UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BuildTools
{
    /// <summary>
    /// Rola: w zbudowanej grze każda partia jest losowa i zapisuje się sama, niezależnie od ustawień do pracy w edytorze
    /// (stały seed, wyłączony zapis). Zmienia tylko kopię sceny trafiającą do builda, nie plik sceny.
    /// Używane przez: Unity przy każdym budowaniu gry.
    /// </summary>
    public class PlayerSceneSettings : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            // Bez raportu to wejście w Play Mode: tam obowiązują ustawienia ze sceny.
            if (report == null)
                return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (GameController controller in root.GetComponentsInChildren<GameController>(true))
                    Apply(controller);
            }
        }

        public static void Apply(GameController controller)
        {
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("fixedSeed").intValue = 0;
            serialized.FindProperty("useSave").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
