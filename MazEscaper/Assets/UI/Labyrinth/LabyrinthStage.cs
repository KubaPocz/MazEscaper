using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: makieta labiryntu widziana od strony interfejsu: gdzie na ekranie są strefy przy osadzie.
    /// Klasa pochodna: World.LabyrinthPinsView. Używane przez: TutorialView.
    /// </summary>
    public abstract class LabyrinthStage : GameView
    {
        /// <summary>Prostokąt ekranu, w którym mieści się pierwszy krąg stref.</summary>
        public abstract Rect FirstRing { get; }
    }
}
